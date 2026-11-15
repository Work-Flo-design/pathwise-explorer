using System.Diagnostics;

namespace Pathwise.Core;

public sealed record FolderCount(long Folders, long Files, int Skipped, bool TimedOut)
{
    public bool IsPartial => Skipped > 0 || TimedOut;
    public string Text => (IsPartial ? "Mindestens " : "") + $"{Folders:N0} Unterordner · {Files:N0} Dateien" + (IsPartial ? "\nNicht vollständig: geschützte, umgeleitete oder noch nicht erfasste Bereiche." : "");
}

public static class FolderCounter
{
    public static FolderCount Count(string path, CancellationToken cancellationToken = default, TimeSpan? budget = null)
    {
        var elapsed = Stopwatch.StartNew();
        var limit = budget ?? TimeSpan.FromSeconds(15);
        var pending = new Stack<string>();
        pending.Push(path);
        long folders = 0, files = 0;
        int skipped = 0;
        var options = new EnumerationOptions { RecurseSubdirectories = false, IgnoreInaccessible = false, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };
        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (elapsed.Elapsed >= limit) return new(folders, files, skipped, true);
            var current = pending.Pop();
            try
            {
                // Do not follow junctions, symlinks or cloud reparse directories.
                // Counting never opens file contents or requests file hydration.
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) { skipped++; continue; }
                foreach (var item in new DirectoryInfo(current).EnumerateFileSystemInfos("*", options))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (elapsed.Elapsed >= limit) return new(folders, files, skipped, true);
                    try
                    {
                        var attributes = item.Attributes;
                        if ((attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                        if ((attributes & FileAttributes.Directory) != 0)
                        {
                            folders++;
                            if ((attributes & FileAttributes.ReparsePoint) != 0) skipped++;
                            else pending.Push(item.FullName);
                        }
                        else files++;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { skipped++; }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { skipped++; }
        }
        return new(folders, files, skipped, false);
    }
}

public static class StatusSummary
{
    public static string Size(decimal bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB", "PB", "EB"];
        int index = 0;
        while (bytes >= 1024 && index < units.Length - 1) { bytes /= 1024; index++; }
        return index == 0 ? $"{bytes:N0} B" : $"{bytes:N1} {units[index]}";
    }

    public static string Text(IEnumerable<BrowserEntry> contents, IEnumerable<BrowserEntry> selection, int skipped = 0)
    {
        var all = contents.ToArray();
        var selected = selection.ToArray();
        var files = all.Where(e => !e.IsDirectory).ToArray();
        var chosen = selected.Where(e => !e.IsDirectory).ToArray();
        string result = $"{all.Length - files.Length:N0} Ordner · {files.Length:N0} Dateien · {Size(files.Sum(e => (decimal)(e.Length ?? 0)))} gesamt";
        if (chosen.Length > 0) result += $"  |  {chosen.Length:N0} {(chosen.Length == 1 ? "Datei" : "Dateien")} ausgewählt · {Size(chosen.Sum(e => (decimal)(e.Length ?? 0)))}";
        int selectedFolders = selected.Count(e => e.IsDirectory);
        if (selectedFolders > 0) result += $"  |  {selectedFolders:N0} Ordner ausgewählt";
        if (skipped > 0) result += $" · {skipped:N0} nicht lesbar";
        return result;
    }
}
