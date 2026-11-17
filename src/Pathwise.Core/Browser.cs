namespace Pathwise.Core;

public sealed record BrowserEntry(string Name, string FullPath, bool IsDirectory, long? Length, DateTime? Modified, DateTime? Created = null, bool IsParent = false, bool IsOffline = false)
{
    public string SearchLocation => (System.IO.Path.GetDirectoryName(FullPath) ?? FullPath) + (IsOffline ? " (ungeprüft / offline)" : "");
    public string Symbol => IsDirectory ? "\uE8B7" : "\uE8A5";
    public string Kind => IsDirectory ? "Ordner" : string.IsNullOrEmpty(System.IO.Path.GetExtension(Name)) ? "Datei" : System.IO.Path.GetExtension(Name).TrimStart('.').ToUpperInvariant() + "-Datei";
    public string Size => Length is not long length ? "" : length < 1024 ? $"{length} B" : length < 1024 * 1024 ? $"{length / 1024d:N1} KB" : length < 1024L * 1024 * 1024 ? $"{length / (1024d * 1024):N1} MB" : $"{length / (1024d * 1024 * 1024):N1} GB";
    public string Changed => Modified?.ToString("dd.MM.yyyy HH:mm") ?? "";
    public string CreatedText => Created?.ToString("dd.MM.yyyy HH:mm") ?? "";
}

public sealed record DirectorySnapshot(IReadOnlyList<BrowserEntry> Entries, int Skipped);

public static class DirectoryReader
{
    public static DirectorySnapshot Read(string path, CancellationToken cancellationToken = default, bool showHidden = false, bool showSystem = false)
    {
        // Enumerate only this level. Reading metadata must not read cloud-file contents.
        var entries = new List<BrowserEntry>();
        int skipped = 0;
        var options = new EnumerationOptions { RecurseSubdirectories = false, IgnoreInaccessible = false, AttributesToSkip = 0 };
        foreach (var info in new DirectoryInfo(path).EnumerateFileSystemInfos("*", options))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var attributes = info.Attributes;
                if (!FileVisibility.Includes(attributes, showHidden, showSystem)) continue;
                bool directory = (attributes & FileAttributes.Directory) != 0;
                entries.Add(new(info.Name, info.FullName, directory, directory ? null : ((FileInfo)info).Length, info.LastWriteTime, info.CreationTime));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { skipped++; }
        }
        cancellationToken.ThrowIfCancellationRequested();
        return new(entries.OrderByDescending(e => e.IsDirectory).ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToArray(), skipped);
    }
}

public sealed class NavigationHistory
{
    private readonly List<string?> entries = [null];
    private int position;
    public string? Current => entries[position];
    public bool CanBack => position > 0;
    public bool CanForward => position < entries.Count - 1;
    public string? BackTarget => CanBack ? entries[position - 1] : Current;
    public string? ForwardTarget => CanForward ? entries[position + 1] : Current;

    public void Visit(string? path)
    {
        if (string.Equals(Current, path, StringComparison.OrdinalIgnoreCase)) return;
        entries.RemoveRange(position + 1, entries.Count - position - 1);
        entries.Add(path);
        position++;
    }
    public void Back() { if (CanBack) position--; }
    public void Forward() { if (CanForward) position++; }
}
