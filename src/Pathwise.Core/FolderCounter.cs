using System.Diagnostics;

namespace Pathwise.Core;

public sealed record FolderCount(long Folders, long Files, int Skipped, bool TimedOut)
{
    public bool IsPartial => Skipped > 0 || TimedOut;
    public string Text => (IsPartial ? "Mindestens " : "") + $"{Folders:N0} Unterordner · {Files:N0} Dateien" + (IsPartial ? "\nNicht vollständig: geschützte, umgeleitete oder noch nicht erfasste Bereiche." : "");
}

public static class FolderCounter
{
    public static FolderCount Count(string path, CancellationToken cancellationToken = default, TimeSpan? budget = null, bool showHidden = false, bool showSystem = false)
    {
        var elapsed = Stopwatch.StartNew();
        var limit = budget ?? TimeSpan.FromSeconds(15);
        var pending = new Stack<string>();
        pending.Push(path);
        long folders = 0, files = 0;
        int skipped = 0;
        var options = new EnumerationOptions { RecurseSubdirectories = false, IgnoreInaccessible = false, AttributesToSkip = 0 };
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
                        if (!FileVisibility.Includes(attributes, showHidden, showSystem)) continue;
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

public readonly record struct EntryTotals(long Folders, long Files, decimal Bytes)
{
    public EntryTotals Add(BrowserEntry entry, int direction = 1) => entry.IsDirectory
        ? this with { Folders = Folders + direction }
        : this with { Files = Files + direction, Bytes = Bytes + direction * (decimal)(entry.Length ?? 0) };

    public static EntryTotals From(IEnumerable<BrowserEntry> entries)
    {
        var totals = new EntryTotals();
        foreach (var entry in entries) totals = totals.Add(entry);
        return totals;
    }
}

public static class StatusSummary
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB", "PB", "EB"];
    public static string Size(decimal bytes)
    {
        int index = 0;
        while (bytes >= 1024 && index < Units.Length - 1) { bytes /= 1024; index++; }
        return index == 0 ? $"{bytes:N0} B" : $"{bytes:N1} {Units[index]}";
    }

    public static string Text(IEnumerable<BrowserEntry> contents, IEnumerable<BrowserEntry> selection, int skipped = 0) =>
        Text(EntryTotals.From(contents), EntryTotals.From(selection), skipped);

    public static string Text(EntryTotals all, EntryTotals selected, int skipped = 0)
    {
        string result = $"{all.Folders:N0} Ordner · {all.Files:N0} Dateien · {Size(all.Bytes)} gesamt";
        if (selected.Folders > 0 || selected.Files > 0)
        {
            var parts = new List<string>();
            if (selected.Folders > 0) parts.Add($"{selected.Folders:N0} Ordner");
            if (selected.Files > 0) parts.Add($"{selected.Files:N0} {(selected.Files == 1 ? "Datei" : "Dateien")}");
            parts.Add($"{Size(selected.Bytes)} ausgewählt");
            result += " | " + string.Join(" · ", parts);
        }
        if (skipped > 0) result += $" · {skipped:N0} nicht lesbar";
        return result;
    }
}
