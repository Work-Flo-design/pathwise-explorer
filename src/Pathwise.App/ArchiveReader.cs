using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Pathwise.App;

internal sealed record ArchiveItem(string Path, string StoredPath, bool IsDirectory, long? Length, DateTime? Modified, bool Encrypted = false)
{
    public string Name => Path[(Path.LastIndexOf('/') + 1)..];
    public string Parent => Path.LastIndexOf('/') is int end && end >= 0 ? Path[..end] : "";
    public Pathwise.Core.BrowserEntry DisplayEntry => new(Name, Name, IsDirectory, IsDirectory ? null : Length, Modified);
}

internal sealed class ArchivePasswordRequiredException() : IOException("Für dieses Archiv ist ein gültiges Passwort erforderlich.");

internal sealed partial class ArchiveReader
{
    private static readonly HashSet<string> ArchiveExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".zip", ".zipx", ".rar", ".7z", ".tar", ".gz", ".tgz", ".bz2", ".tbz", ".tbz2", ".xz", ".txz", ".zst", ".tzst", ".lzma", ".tlz", ".cab" };
    private static readonly HashSet<string> ContainerExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".docx", ".xlsx", ".pptx", ".docm", ".xlsm", ".pptm", ".odt", ".ods", ".odp", ".apk", ".aab", ".jar", ".war", ".ear", ".epub", ".nupkg", ".whl" };
    private readonly string engine;
    private readonly string? password;
    internal string FilePath { get; }
    internal IReadOnlyList<ArchiveItem> Entries { get; }
    internal bool NeedsPassword => password == null && Entries.Any(entry => entry.Encrypted);
    internal ArchiveReader WithPassword(string value) => new(FilePath, engine, value, Entries);

    private ArchiveReader(string filePath, string engine, string? password, IReadOnlyList<ArchiveItem> entries)
    {
        FilePath = filePath;
        this.engine = engine;
        this.password = password;
        Entries = entries;
    }

    internal static bool IsArchive(string name) => ArchiveExtensions.Contains(Path.GetExtension(name))
        || SplitPart().IsMatch(name) || OldRarPart().IsMatch(name) || SpannedZipPart().IsMatch(name);
    internal static bool IsContainer(string name) => ContainerExtensions.Contains(Path.GetExtension(name));
    private static string? StreamType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".gz" or ".tgz" => "gzip",
        ".bz2" or ".tbz" or ".tbz2" => "bzip2",
        ".xz" or ".txz" => "xz",
        ".zst" or ".tzst" => "zstd",
        ".lzma" or ".tlz" => "lzma",
        _ => null
    };
    internal static bool IsTarWrapper(string name) => Regex.IsMatch(name, @"\.(?:tar\.(?:gz|bz2|xz|zst|lzma)|tgz|tbz2?|txz|tzst|tlz)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    internal static string DefaultFolderName(string name)
    {
        string first = FirstVolume(name);
        first = RarPart().Replace(first, ".rar");
        if (first.EndsWith(".001", StringComparison.OrdinalIgnoreCase)) first = first[..^4];
        if (IsTarWrapper(first) && Path.GetFileNameWithoutExtension(first).EndsWith(".tar", StringComparison.OrdinalIgnoreCase))
            return Path.GetFileNameWithoutExtension(first)[..^4];
        return Path.GetFileNameWithoutExtension(first);
    }

    [GeneratedRegex(@"\.(?:7z|zip)\.\d{3,}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SplitPart();
    [GeneratedRegex(@"\.r(\d{2})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OldRarPart();
    [GeneratedRegex(@"\.z\d{2,}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SpannedZipPart();
    [GeneratedRegex(@"(\.part)(\d+)(\.rar)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RarPart();
    [GeneratedRegex(@"^(?:CON|PRN|AUX|NUL|COM[0-9¹²³]|LPT[0-9¹²³])(?:\.|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReservedName();

    internal static string FirstVolume(string path)
    {
        if (SplitPart().IsMatch(path))
            return path[..(path.LastIndexOf('.') + 1)] + "1".PadLeft(path.Length - path.LastIndexOf('.') - 1, '0');
        if (OldRarPart().IsMatch(path)) return Path.ChangeExtension(path, ".rar");
        if (SpannedZipPart().IsMatch(path)) return Path.ChangeExtension(path, ".zip");
        return RarPart().Replace(path, match => match.Groups[1].Value + "1".PadLeft(match.Groups[2].Length, '0') + match.Groups[3].Value);
    }

    internal static string? FindEngine()
    {
        var roots = new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) };
        return roots.Where(root => root.Length > 0).Select(root => Path.Combine(root, "7-Zip", "7z.exe"))
            .FirstOrDefault(IsProtectedEngine);
    }

    private static bool IsProtectedEngine(string path)
    {
        try
        {
            if (!File.Exists(path) || !File.Exists(Path.ChangeExtension(path, ".dll"))) return false;
            PortableUpdate.VerifyProtectedInstallation(Path.GetDirectoryName(path)!, "7z.exe", "7z.dll");
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }

    internal static async Task<ArchiveReader> OpenAsync(string path, string? password, CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(ArchiveLimits.Duration);
        return await OpenCoreAsync(path, password, deadline.Token);
    }

    private static async Task<ArchiveReader> OpenCoreAsync(string path, string? password, CancellationToken token)
    {
        string engine = FindEngine() ?? throw new IOException("Installiere 7-Zip von 7-zip.org in einem geschützten 7-Zip-Ordner unter Program Files.");
        string volume = FirstVolume(path);
        if (!File.Exists(volume)) throw new FileNotFoundException("Die erste Datei des mehrteiligen Archivs fehlt.", volume);
        string? streamType = StreamType(volume);
        string[] type = streamType == null ? [] : ["-t" + streamType];
        using var process = Start(engine, ["l", "-ba", "-slt", "-sccUTF-8", "-bsp0", .. type, "--", volume]);
        using var cancel = token.Register(() => Stop(process));
        var errors = ReadErrorsAsync(process.StandardError, token);
        var output = ReadListingAsync(process.StandardOutput, token);
        try
        {
            await SendPasswordAsync(process, password);
            string listing = await output;
            await process.WaitForExitAsync(token);
            string error = await errors;
            token.ThrowIfCancellationRequested();
            CheckResult(process.ExitCode, error + (process.ExitCode == 0 ? "" : "\n" + listing));
            var entries = Parse(listing);
            if (streamType != null && entries.Count == 0)
            {
                string size = listing.Split('\n').FirstOrDefault(line => line.StartsWith("Size = ", StringComparison.Ordinal))?[7..].Trim() ?? "";
                long? length = long.TryParse(size, NumberStyles.None, CultureInfo.InvariantCulture, out long value) ? value : null;
                string name = IsTarWrapper(volume) ? DefaultFolderName(Path.GetFileName(volume)) + ".tar" :
                    Path.GetFileNameWithoutExtension(volume);
                entries = [new ArchiveItem(NormalizeEntry(name), "", false, length, null)];
            }
            return new(volume, engine, password, entries);
        }
        finally { Stop(process); }
    }

    private static async Task<string> ReadListingAsync(StreamReader reader, CancellationToken token)
    {
        const int limit = 32 * 1024 * 1024;
        var content = new StringBuilder();
        var buffer = new char[8192];
        int read;
        while ((read = await reader.ReadAsync(buffer, token)) != 0)
        {
            if (read > limit - content.Length) throw new IOException("Das Archiv enthält zu viele Einträge für die Ordneransicht.");
            content.Append(buffer, 0, read);
        }
        return content.ToString();
    }

    private static async Task<string> ReadErrorsAsync(StreamReader reader, CancellationToken token)
    {
        const int limit = 64 * 1024;
        var message = new StringBuilder();
        var buffer = new char[4096];
        int read;
        while ((read = await reader.ReadAsync(buffer, token)) != 0)
            message.Append(buffer, 0, Math.Min(read, limit - message.Length));
        return message.ToString();
    }

    internal async Task ExtractAsync(ArchiveItem entry, Stream target, ArchiveLimits limits, CancellationToken token)
    {
        if (entry.IsDirectory) throw new ArgumentException("Für die Extraktion ist eine Datei erforderlich.", nameof(entry));
        string? streamType = StreamType(FilePath);
        string[] selection = streamType == null ? ["-i!" + entry.StoredPath] : ["-t" + streamType];
        string[] flags = ["x", "-so", "-bso0", "-bsp0", "-sccUTF-8", "-spd", "-ssc", .. selection, "--", FilePath];
        using var process = Start(engine, flags);
        using var cancel = token.Register(() => Stop(process));
        var errors = ReadErrorsAsync(process.StandardError, token);
        await SendPasswordAsync(process, password);
        try
        {
            var buffer = new byte[65536];
            long? remaining = entry.Length;
            limits.CheckFileSize(remaining);
            int read;
            while ((read = await process.StandardOutput.BaseStream.ReadAsync(buffer, token)) != 0)
            {
                if (read > remaining) throw new IOException("Die entpackte Datei ist grösser als in der Archivtabelle angegeben.");
                limits.Consume(read);
                await target.WriteAsync(buffer.AsMemory(0, read), token);
                remaining -= read;
            }
            await process.WaitForExitAsync(token);
            CheckResult(process.ExitCode, await errors);
            if (remaining is not (null or 0)) throw new IOException("Die entpackte Datei ist unvollständig.");
        }
        finally { Stop(process); }
    }

    private static Process Start(string engine, string[] args)
    {
        var options = new ProcessStartInfo(engine)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(engine)!,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (string arg in args) options.ArgumentList.Add(arg);
        return Process.Start(options) ?? throw new IOException("7-Zip konnte nicht gestartet werden.");
    }

    private static async Task SendPasswordAsync(Process process, string? password)
    {
        try { if (password != null) await process.StandardInput.WriteLineAsync(password); }
        catch (IOException) { /* The reader may have already rejected the archive. */ }
        finally { process.StandardInput.Close(); }
    }

    private static void Stop(Process process)
    {
        try { if (!process.HasExited) process.Kill(); }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
    }

    private static void CheckResult(int exitCode, string message)
    {
        if (exitCode == 0) return;
        if (message.Contains("password", StringComparison.OrdinalIgnoreCase)) throw new ArchivePasswordRequiredException();
        if (message.Contains("Missing volume", StringComparison.OrdinalIgnoreCase) || message.Contains("Unexpected end", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Das Archiv ist unvollständig oder ein Archivteil fehlt.");
        throw new IOException("Das Archiv ist beschädigt oder diese Variante kann nicht gelesen werden.");
    }

    private static IReadOnlyList<ArchiveItem> Parse(string output)
    {
        var entries = new Dictionary<string, ArchiveItem>(StringComparer.OrdinalIgnoreCase);
        var record = new Dictionary<string, string>(StringComparer.Ordinal);
        using var lines = new StringReader(output);
        while (lines.ReadLine() is { } line)
        {
            if (line.Length == 0) { ReadRecord(); continue; }
            int split = line.IndexOf(" = ", StringComparison.Ordinal);
            if (split < 0) continue;
            string field = line[..split];
            if (field == "Path" && record.ContainsKey("Path"))
                throw new IOException("Das Archiv enthält einen nicht eindeutig lesbaren Dateinamen.");
            record.TryAdd(field, line[(split + 3)..]);
        }
        ReadRecord();
        foreach (var entry in entries.Values.ToArray())
        {
            for (string parent = entry.Parent; parent.Length != 0;)
            {
                if (entries.TryGetValue(parent, out var existing) && !existing.IsDirectory)
                    throw new IOException("Eine Datei und ein Ordner im Archiv verwenden denselben Pfad.");
                entries.TryAdd(parent, new ArchiveItem(parent, parent, true, 0, null));
                int separator = parent.LastIndexOf('/');
                parent = separator < 0 ? "" : parent[..separator];
            }
        }
        return entries.Values.OrderByDescending(item => item.IsDirectory).ThenBy(item => item.Path, StringComparer.CurrentCultureIgnoreCase).ToArray();

        void ReadRecord()
        {
            if (record.TryGetValue("Path", out var stored))
            {
                string attributes = record.GetValueOrDefault("Attributes", "");
                string mode = record.GetValueOrDefault("Mode", attributes.Split(' ').LastOrDefault() ?? "");
                if (!string.IsNullOrEmpty(record.GetValueOrDefault("Symbolic Link")) || !string.IsNullOrEmpty(record.GetValueOrDefault("Hard Link"))
                    || (mode.Length >= 10 && mode[0] is 'l' or 'p' or 'c' or 'b' or 's'))
                {
                    record.Clear();
                    return;
                }
                bool folder = record.GetValueOrDefault("Folder") == "+" || attributes.StartsWith('D') || mode.StartsWith('d') || stored.EndsWith('/');
                string name = NormalizeEntry(stored);
                if (name.Length != 0)
                {
                    long? length = long.TryParse(record.GetValueOrDefault("Size"), NumberStyles.None, CultureInfo.InvariantCulture, out var bytes) ? bytes : null;
                    DateTime? date = DateTime.TryParse(record.GetValueOrDefault("Modified"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var modified) ? modified : null;
                    bool encrypted = record.GetValueOrDefault("Encrypted") == "+";
                    if (!entries.TryAdd(name, new ArchiveItem(name, stored, folder, length, date, encrypted)))
                        throw new IOException("Das Archiv enthält mehrere Einträge mit demselben Windows-Pfad.");
                }
            }
            record.Clear();
        }
    }

    private static string NormalizeEntry(string path)
    {
        path = path.Replace('\\', '/');
        while (path.StartsWith("./", StringComparison.Ordinal)) path = path[2..];
        path = path.TrimEnd('/');
        if (path == ".") return "";
        foreach (string part in path.Split('/'))
            if (part.Length == 0 || part is "." or ".." || part.EndsWith('.') || part.EndsWith(' ') ||
                part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || ReservedName().IsMatch(part))
                throw new IOException("Das Archiv enthält einen Dateipfad, der unter Windows nicht sicher verwendet werden kann.");
        return path;
    }
}
