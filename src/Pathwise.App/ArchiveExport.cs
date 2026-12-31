using System.IO;

namespace Pathwise.App;

internal enum ArchiveConflict { Replace, Skip, Cancel }

internal static class ArchiveExport
{
    private static string ScratchRoot => Path.Combine(Path.GetTempPath(), "PathWise-Archives");
    private static readonly object ScratchLock = new();
    private static readonly Dictionary<string, int> ActiveScratch = new(StringComparer.OrdinalIgnoreCase);

    internal static string NewScratchDirectory()
    {
        string root = ScratchRoot;
        Directory.CreateDirectory(root);
        RejectReparse(root);
        string path = Path.Combine(root, Guid.NewGuid().ToString("N"));
        KeepScratch(path);
        try { Directory.CreateDirectory(path); return path; }
        catch { ReleaseScratch(path); throw; }
    }

    private static void KeepScratch(string path)
    {
        lock (ScratchLock) ActiveScratch[path] = ActiveScratch.GetValueOrDefault(path) + 1;
    }

    internal static void ReleaseScratch(string path)
    {
        lock (ScratchLock)
        {
            int count = ActiveScratch.GetValueOrDefault(path);
            if (count <= 1) ActiveScratch.Remove(path);
            else ActiveScratch[path] = count - 1;
        }
    }

    internal static bool IsScratchPath(string path) => ScratchDirectoryFor(path) != null;

    private static string? ScratchDirectoryFor(string path)
    {
        if (!Path.IsPathFullyQualified(path)) return null;
        string relative = Path.GetRelativePath(ScratchRoot, path);
        string first = relative.Split(Path.DirectorySeparatorChar, 2)[0];
        return Guid.TryParseExact(first, "N", out _) ? Path.Combine(ScratchRoot, first) : null;
    }

    internal static async Task CleanScratchAsync()
    {
        try
        {
            if (!Directory.Exists(ScratchRoot)) return;
            string[] paths = await ShellActions.StaAsync(() => System.Windows.Clipboard.GetFileDropList().Cast<string>().ToArray()).ConfigureAwait(false);
            RejectReparse(ScratchRoot);
            foreach (var folder in new DirectoryInfo(ScratchRoot).EnumerateDirectories())
            {
                string id = folder.Name.StartsWith(".cleanup-", StringComparison.Ordinal) ? folder.Name[9..] : folder.Name;
                if (!Guid.TryParseExact(id, "N", out _) || folder.LastWriteTimeUtc >= DateTime.UtcNow.AddDays(-1) ||
                    (folder.Attributes & FileAttributes.ReparsePoint) != 0 ||
                    paths.Any(path => Pathwise.Core.InteractionRules.IsInsideOrSame(path, folder.FullName))) continue;
                string retired = Path.Combine(ScratchRoot, ".cleanup-" + Guid.NewGuid().ToString("N"));
                try
                {
                    lock (ScratchLock)
                    {
                        if (ActiveScratch.ContainsKey(folder.FullName)) continue;
                        Directory.Move(folder.FullName, retired);
                    }
                    Directory.Delete(retired, recursive: true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException) { }
    }

    internal static ArchiveItem[] ExpandSelection(ArchiveReader archive, IReadOnlyCollection<ArchiveItem> selected) =>
        archive.Entries.Where(item => selected.Any(root => item.Path == root.Path
            || (root.IsDirectory && item.Path.StartsWith(root.Path + "/", StringComparison.Ordinal)))).ToArray();

    internal static async Task StoreAsync(ArchiveReader archive, IReadOnlyCollection<ArchiveItem> all, string destination,
        string relativeTo, Func<string, Task<ArchiveConflict>> conflict, CancellationToken token, string? origin = null,
        ArchiveLimits? limits = null, IProgress<int>? progress = null)
    {
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        EnsureDirectory(root);
        limits ??= new ArchiveLimits(root, IsScratchPath(root));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(ArchiveLimits.Duration);
        token = deadline.Token;
        byte[]? zone = ArchiveOrigin.Read(origin ?? archive.FilePath) ??
            ArchiveOrigin.Read(ArchiveReader.FirstVolume(origin ?? archive.FilePath)) ?? ArchiveOrigin.Read(archive.FilePath);
        int completed = 0;
        foreach (var entry in all)
        {
            token.ThrowIfCancellationRequested();
            if (progress != null && (completed % 16 == 0 || completed + 1 == all.Count)) progress.Report(completed);
            completed++;
            string relative = relativeTo.Length == 0 ? entry.Path : entry.Path[(relativeTo.Length + 1)..];
            string output = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
            if (!string.Equals(output, root, StringComparison.OrdinalIgnoreCase) &&
                !output.StartsWith(Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Ein Archiv-Eintrag liegt ausserhalb des gewählten Zielordners.");
            if (entry.IsDirectory) { EnsureDirectory(output); continue; }
            string outputVolume = ArchiveReader.FirstVolume(output);
            if (Pathwise.Core.InteractionRules.SamePath(outputVolume, archive.FilePath)
                || (origin != null && Pathwise.Core.InteractionRules.SamePath(outputVolume, ArchiveReader.FirstVolume(origin))))
                throw new IOException("Das Quellarchiv kann beim Extrahieren nicht ersetzt werden.");
            EnsureDirectory(Path.GetDirectoryName(output)!);

            bool replace = File.Exists(output);
            if (replace)
            {
                RejectReparse(output);
                switch (await conflict(output))
                {
                    case ArchiveConflict.Skip: continue;
                    case ArchiveConflict.Cancel: throw new OperationCanceledException();
                }
            }
            else if (Directory.Exists(output))
                throw new IOException($"Im Ziel gibt es bereits einen Ordner namens «{Path.GetFileName(output)}».");

            string temporary = Path.Combine(Path.GetDirectoryName(output)!, ".pathwise-archive-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    65536, FileOptions.Asynchronous | FileOptions.SequentialScan))
                    await archive.ExtractAsync(entry, stream, limits, token);
                ArchiveOrigin.Write(temporary, zone);
                token.ThrowIfCancellationRequested();
                EnsureDirectory(Path.GetDirectoryName(output)!);
                if (replace) RejectReparse(output);
                File.Move(temporary, output, overwrite: replace);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }

    internal static async Task<bool> CopyStagedAsync(string[] sources, string destination,
        Func<string, Task<ArchiveConflict>> conflict, IProgress<int> progress, CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(ArchiveLimits.Duration);
        token = deadline.Token;
        EnsureDirectory(destination);
        var limits = new ArchiveLimits(destination, temporary: false);
        int copied = 0;
        var lastReport = System.Diagnostics.Stopwatch.StartNew();
        bool complete = true;
        async Task CopyEntry(string source, string parent)
        {
            token.ThrowIfCancellationRequested();
            RejectReparse(source);
            string output = Path.Combine(parent, Path.GetFileName(source));
            if (Directory.Exists(source))
            {
                EnsureDirectory(output);
                foreach (var child in Directory.EnumerateFileSystemEntries(source))
                    await CopyEntry(child, output).ConfigureAwait(false);
                return;
            }

            bool replace = File.Exists(output);
            if (replace)
            {
                RejectReparse(output);
                switch (await conflict(output).ConfigureAwait(false))
                {
                    case ArchiveConflict.Skip: complete = false; return;
                    case ArchiveConflict.Cancel: throw new OperationCanceledException();
                }
            }

            string temporary = Path.Combine(parent, ".pathwise-archive-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                byte[]? zone = ArchiveOrigin.Read(source);
                await using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.Asynchronous))
                await using (var target = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, FileOptions.Asynchronous))
                {
                    limits.CheckFileSize(input.Length);
                    var buffer = new byte[65536];
                    int count;
                    while ((count = await input.ReadAsync(buffer, token).ConfigureAwait(false)) != 0)
                    {
                        limits.Consume(count);
                        await target.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
                    }
                }
                token.ThrowIfCancellationRequested();
                File.SetLastWriteTimeUtc(temporary, File.GetLastWriteTimeUtc(source));
                ArchiveOrigin.Write(temporary, zone);
                EnsureDirectory(parent);
                if (replace) RejectReparse(output);
                File.Move(temporary, output, overwrite: replace);
                copied++;
                if (lastReport.ElapsedMilliseconds >= 100)
                {
                    progress.Report(copied);
                    lastReport.Restart();
                }
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        string[] leases = sources.Select(path => ScratchDirectoryFor(path) ??
            throw new IOException("Ungültiger Pfad für eine Archivkopie.")).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        foreach (string lease in leases) KeepScratch(lease);
        try
        {
            RejectReparse(ScratchRoot);
            foreach (var source in sources)
            {
                if (Pathwise.Core.InteractionRules.IsInsideOrSame(destination, source))
                    throw new IOException("Ein Ordner kann nicht in sich selbst oder einen eigenen Unterordner kopiert werden.");
                for (string? parent = Path.GetDirectoryName(source); parent != null &&
                    Pathwise.Core.InteractionRules.IsInsideOrSame(parent, ScratchRoot); parent = Path.GetDirectoryName(parent))
                    RejectReparse(parent);
                await CopyEntry(source, destination).ConfigureAwait(false);
            }
            return complete;
        }
        catch (OperationCanceledException) { return false; }
        finally { foreach (string lease in leases) ReleaseScratch(lease); }
    }

    private static void EnsureDirectory(string path)
    {
        var directory = new DirectoryInfo(path);
        if (directory.Parent is { } parent) EnsureDirectory(parent.FullName);
        if (!directory.Exists) directory.Create();
        RejectReparse(directory.FullName);
    }

    private static void RejectReparse(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Der Zielpfad enthält einen verknüpften oder umgeleiteten Eintrag.");
    }
}
