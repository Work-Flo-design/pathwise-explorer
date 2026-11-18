using System.Diagnostics;

namespace Pathwise.Core;

public sealed record SelectionMeasurement(EntryTotals Totals, int Skipped, bool Provisional, bool Finished);

public static class SelectionProperties
{
    // Collapse overlapping selections; a child selected with its parent contributes only once.
    public static BrowserEntry[] Roots(IEnumerable<BrowserEntry> selection)
    {
        var items = selection.Where(e => !e.IsParent).DistinctBy(e => Path.TrimEndingDirectorySeparator(e.FullPath), StringComparer.OrdinalIgnoreCase).ToArray();
        return items.Where(e => !items.Any(parent => parent.IsDirectory && !InteractionRules.SamePath(parent.FullPath, e.FullPath)
            && InteractionRules.IsInsideOrSame(e.FullPath, parent.FullPath))).ToArray();
    }

    public static SelectionMeasurement Measure(IEnumerable<BrowserEntry> selection, Func<string, IndexedDirectory?>? cache,
        Action<SelectionMeasurement>? progress, CancellationToken token)
    {
        bool provisional = cache != null;
        EntryTotals totals = default;
        int skipped = 0;
        var roots = Roots(selection);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>();
        var timer = Stopwatch.StartNew();
        void Report(bool finished)
        {
            token.ThrowIfCancellationRequested();
            progress?.Invoke(new(totals, skipped, provisional, finished));
            timer.Restart();
        }
        bool CanTraverse(string path, FileAttributes attributes) =>
            (attributes & FileAttributes.ReparsePoint) == 0 || FolderFilePresence.IsCloudDirectory(path);
        foreach (var root in roots)
        {
            token.ThrowIfCancellationRequested();
            if (provisional)
            {
                totals = totals.Add(root);
                seen.Add(root.FullPath);
                if (root.IsDirectory) pending.Push(root.FullPath);
                continue;
            }
            try
            {
                var attributes = File.GetAttributes(root.FullPath);
                bool directory = (attributes & FileAttributes.Directory) != 0;
                long? length = directory ? null : new FileInfo(root.FullPath).Length;
                totals = totals.Add(root with { IsDirectory = directory, Length = length });
                seen.Add(root.FullPath);
                if (directory)
                {
                    if (CanTraverse(root.FullPath, attributes)) pending.Push(root.FullPath);
                    else skipped++;
                }
            }
            catch (Exception ex) when (ReadError(ex)) { skipped++; }
        }
        while (pending.TryPop(out var path))
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (provisional)
                {
                    var snapshot = cache!(path);
                    if (snapshot == null) { skipped++; continue; }
                    skipped += snapshot.Skipped;
                    foreach (var item in snapshot.Entries)
                    {
                        token.ThrowIfCancellationRequested();
                        if (!seen.Add(item.Entry.FullPath)) continue;
                        totals = totals.Add(item.Entry);
                        if (item.Entry.IsDirectory)
                        {
                            if (item.Traverse) pending.Push(item.Entry.FullPath);
                            else skipped++;
                        }
                    }
                }
                else
                {
                    var options = new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false, RecurseSubdirectories = false };
                    foreach (var info in new DirectoryInfo(path).EnumerateFileSystemInfos("*", options))
                    {
                        token.ThrowIfCancellationRequested();
                        if (!seen.Add(info.FullName)) continue;
                        try
                        {
                            var attributes = info.Attributes;
                            bool directory = (attributes & FileAttributes.Directory) != 0;
                            totals = totals.Add(new(info.Name, info.FullName, directory, directory ? null : ((FileInfo)info).Length, null));
                            if (directory)
                            {
                                if (CanTraverse(info.FullName, attributes)) pending.Push(info.FullName);
                                else skipped++;
                            }
                        }
                        catch (Exception ex) when (ReadError(ex)) { skipped++; }
                        if (timer.ElapsedMilliseconds >= 150) Report(false);
                    }
                }
            }
            catch (Exception ex) when (ReadError(ex)) { skipped++; }
            if (timer.ElapsedMilliseconds >= 150) Report(false);
        }
        Report(true);
        return new(totals, skipped, provisional, true);
    }

    private static bool ReadError(Exception ex) => ex is IOException or UnauthorizedAccessException or System.Security.SecurityException;
}
