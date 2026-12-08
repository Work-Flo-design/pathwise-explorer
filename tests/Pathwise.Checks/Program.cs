using Pathwise.Core;

int checks = 0;
void Check(bool success, string label) { if (!success) throw new Exception("FAILED: " + label); checks++; Console.WriteLine("PASS: " + label); }
var history = new NavigationHistory();
Check(history.Current == null && !history.CanBack && !history.CanForward, "Start at Favorites");
history.Visit(@"C:\Alpha"); history.Visit(@"C:\Alpha\Child"); history.Back();
Check(history.Current == @"C:\Alpha" && history.CanForward, "Back preserves forward history");
history.Forward();
Check(history.Current == @"C:\Alpha\Child", "Forward restores location");
history.Back(); history.Visit(@"C:\Beta");
Check(!history.CanForward && history.BackTarget == @"C:\Alpha", "New branch removes forward history");
history.Visit(@"c:\beta"); history.Back();
Check(history.Current == @"C:\Alpha", "Same path does not duplicate history");
history.Visit(null);
Check(history.Current == null && history.CanBack, "Favorites participates in history");

var fixture = Path.Combine(Path.GetTempPath(), "pathwise-check-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(fixture);
try
{
    Directory.CreateDirectory(Path.Combine(fixture, "Beta"));
    Directory.CreateDirectory(Path.Combine(fixture, "Alpha"));
    File.WriteAllText(Path.Combine(fixture, "example.report.txt"), "sample");
    File.WriteAllText(Path.Combine(fixture, "hidden.txt"), "hidden");
    File.SetAttributes(Path.Combine(fixture, "hidden.txt"), FileAttributes.Hidden);
    File.WriteAllText(Path.Combine(fixture, "system.txt"), "system");
    File.SetAttributes(Path.Combine(fixture, "system.txt"), FileAttributes.System);
    var snapshot = DirectoryReader.Read(fixture);
    Check(snapshot.Entries.Count == 3, "Hidden and system files excluded");
    Check(snapshot.Entries.Select(x => x.Name).SequenceEqual(new[] { "Alpha", "Beta", "example.report.txt" }), "Folders first and sorted; full extension retained");
    Check(snapshot.Entries.Count(x => x.IsDirectory) == 2, "Middle pane can contain directories only");
    Check(snapshot.Entries.Last().Length == 6, "File size metadata is correct");
    bool cancelled = false;
    try { DirectoryReader.Read(fixture, new CancellationToken(true)); } catch (OperationCanceledException) { cancelled = true; }
    Check(cancelled, "Cancelled enumeration stops");
    bool missing = false;
    try { DirectoryReader.Read(Path.Combine(fixture, "missing")); } catch (DirectoryNotFoundException) { missing = true; }
    Check(missing, "Unavailable folder reports error instead of fake empty result");
    Directory.CreateDirectory(Path.Combine(fixture, "Alpha", "Nested"));
    File.WriteAllText(Path.Combine(fixture, "Alpha", "nested.txt"), "nested");
    var count = FolderCounter.Count(fixture);
    Check(count.Folders == 3 && count.Files == 2 && !count.IsPartial, "Recursive folder count includes descendants but excludes hidden/system entries");
    Check(DirectoryReader.Read(fixture, showHidden: true).Entries.Any(e => e.Name == "hidden.txt") && !DirectoryReader.Read(fixture, showHidden: true).Entries.Any(e => e.Name == "system.txt"), "Hidden visibility does not reveal protected system files");
    Check(DirectoryReader.Read(fixture, showSystem: true).Entries.Any(e => e.Name == "system.txt") && !DirectoryReader.Read(fixture, showSystem: true).Entries.Any(e => e.Name == "hidden.txt"), "System visibility is controlled separately");
    Check(DirectoryReader.Read(fixture, showHidden: true, showSystem: true).Entries.Count == 5, "Both visibility switches reveal all fixture entries");
    File.SetAttributes(Path.Combine(fixture, "system.txt"), FileAttributes.System | FileAttributes.Hidden);
    Check(DirectoryReader.Read(fixture, showSystem: true).Entries.Any(e => e.Name == "system.txt"), "System switch also reveals files with both system and hidden attributes");
    Check(FolderCounter.Count(fixture, showHidden: true, showSystem: true).Files == 4, "Recursive count follows the selected visibility");
    Check(DirectoryReader.Read(fixture).Entries.Count == 3, "Visibility defaults remain hidden on a fresh read");
    bool countCancelled = false;
    try { FolderCounter.Count(fixture, new CancellationToken(true)); } catch (OperationCanceledException) { countCancelled = true; }
    Check(countCancelled, "Recursive count supports cancellation");
    Check(FolderCounter.Count(fixture, budget: TimeSpan.Zero).TimedOut, "Recursive count reports a partial result on its time budget");
    Check(FolderCounter.Count(Path.Combine(fixture, "missing")).IsPartial, "Unreadable counting target is labelled incomplete");
}
finally
{
    // Only remove files created in this uniquely named fixture directory.
    var resolved = Path.GetFullPath(fixture);
    if (!resolved.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(resolved).StartsWith("pathwise-check-", StringComparison.Ordinal)) throw new Exception("Unexpected fixture path");
    foreach (var file in Directory.GetFiles(resolved)) File.SetAttributes(file, FileAttributes.Normal);
    Directory.Delete(resolved, true);
}
Check(InteractionRules.ResolveTransfer([@"C:\source.txt"], @"C:\target", false, false, false) == TransferAction.Move, "Same drive defaults to Move");
Check(InteractionRules.ResolveTransfer([@"C:\source.txt"], @"D:\target", false, false, false) == TransferAction.Copy, "Different drive defaults to Copy");
Check(InteractionRules.ResolveTransfer([@"C:\source.txt"], @"C:\target", true, false, false) == TransferAction.Copy, "Ctrl forces Copy");
Check(InteractionRules.ResolveTransfer([@"C:\source.txt"], @"D:\target", false, true, false) == TransferAction.Move, "Shift forces Move");
Check(InteractionRules.ResolveTransfer([@"C:\source.txt"], @"C:\target", false, false, true) == TransferAction.Link, "Alt creates Link");
Check(InteractionRules.ResolveTransfer([@"C:\source.txt"], @"C:\target", true, true, false) == TransferAction.Link, "Ctrl+Shift creates Link");
Check(InteractionRules.ResolveTransfer([@"C:\target\source.txt"], @"c:\target\", false, false, false) == TransferAction.None, "Dropping into the existing parent is a no-op move");
Check(InteractionRules.ResolveTransfer([@"C:\target\source.txt"], @"C:\target", true, false, false) == TransferAction.Copy, "Ctrl still copies inside the same directory");
Check(InteractionRules.ResolveTransfer([@"C:\source.txt", @"D:\other.txt"], @"C:\target", false, false, false) == TransferAction.Copy, "Mixed source drives default to Copy");
Check(InteractionRules.ResolveTransfer([@"\\server\share\source.txt"], @"\\server\share\target", false, false, false) == TransferAction.Move, "Same UNC share defaults to Move");
Check(InteractionRules.ResolveTransfer([@"\\server\share\source.txt"], @"\\server\other\target", false, false, false) == TransferAction.Copy, "Different UNC shares default to Copy");
Check(InteractionRules.IsInsideOrSame(@"C:\Data\Child", @"C:\Data") && !InteractionRules.IsInsideOrSame(@"C:\Database", @"C:\Data"), "Self-copy guard respects directory boundaries");
Check(InteractionRules.IsRoot(@"C:\") && InteractionRules.IsRoot(@"\\server\share\") && !InteractionRules.IsRoot(@"C:\Folder"), "Drive and share roots are recognized for destructive-action protection");
var sorting = new[] { new BrowserEntry("b.txt", @"C:\b.txt", false, 20, null, new DateTime(2026, 2, 2)), new BrowserEntry("c.bin", @"C:\c.bin", false, 3, null, new DateTime(2026, 1, 1)), new BrowserEntry("Folder", @"C:\Folder", true, null, null) };
Check(InteractionRules.Sort(sorting, SortField.Kind, false).Select(e => e.Name).SequenceEqual(new[] { "Folder", "c.bin", "b.txt" }), "Type sorting retains folders first");
Check(InteractionRules.Sort(sorting, SortField.Size, true).Select(e => e.Name).SequenceEqual(new[] { "Folder", "b.txt", "c.bin" }), "Size sorting uses numeric values, descending");
Check(InteractionRules.Sort(sorting, SortField.Created, false).Select(e => e.Name).SequenceEqual(new[] { "Folder", "c.bin", "b.txt" }), "Creation date sorts chronologically");
Check(InteractionRules.Sort(sorting.Append(new("..", @"C:\", true, null, null, IsParent: true)), SortField.Name, true)[0].IsParent, "Parent stays first regardless of sort direction");
var summary = StatusSummary.Text(sorting, [sorting[0], sorting[1]]);
Check(summary == "1 Ordner · 2 Dateien · 23 B gesamt | 2 Dateien · 23 B ausgewählt", "Status separates total and selection with one bar and identical field ordering");
Check(!StatusSummary.Text(sorting, []).Contains("ausgewählt") && StatusSummary.Text(sorting, []).Contains("23 B gesamt"), "Unselected status retains total file size without a selection count");

var prefixSearch = new NamePrefixSearch();
string[] prefixNames = ["alpha", "abacus", "abc-folder", "abcd.txt", "Beta", "Äpfel", "😀bild"];
Check(prefixSearch.Type(prefixNames, "a", 100, "folder-a") == 0, "Type selection chooses the first displayed prefix match");
Check(prefixSearch.Type(prefixNames, "b", 200, "folder-a") == 1, "Type selection extends the prefix to ab");
Check(prefixSearch.Type(prefixNames, "c", 300, "folder-a") == 2, "Type selection extends the prefix to abc");
Check(prefixSearch.Type(prefixNames, "x", 400, "folder-a") == 2, "Missing abcx falls back to the longest matching prefix abc");
prefixSearch.Reset();
Check(prefixSearch.Type(["alpha", "abacus"], "abc", 500, "folder-a") == 1, "Missing abc falls back to ab");
prefixSearch.Reset();
Check(prefixSearch.Type(["alpha"], "abc", 600, "folder-a") == 0, "Missing abc and ab fall back to a");
Check(prefixSearch.Type(prefixNames, "B", 2201, "folder-a") == 4, "Pause starts a new case-insensitive prefix");
Check(prefixSearch.Type(prefixNames, "a", 2300, "folder-b") == 0, "Changing folder clears the old prefix");
prefixSearch.Reset();
Check(prefixSearch.Type(prefixNames, "ä", 2400, "folder-b") == 5, "Type selection handles accented names");
prefixSearch.Reset();
Check(prefixSearch.Type(prefixNames, "😀x", 2500, "folder-b") == 6, "Longest-prefix fallback preserves complete Unicode characters");
prefixSearch.Reset();
Check(prefixSearch.Type(prefixNames, "zzz", 2600, "folder-b") == -1, "No first-letter match leaves selection unchanged");
Check(prefixSearch.Type(prefixNames, "\u0003", 2700, "folder-b") == -1, "Control characters do not become a search prefix");

var presenceRoot = Path.Combine(Path.GetTempPath(), "pathwise-presence-check-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(presenceRoot);
try
{
    var empty = Path.Combine(presenceRoot, "Empty");
    Directory.CreateDirectory(Path.Combine(empty, "one", "two", "three"));
    Check(FolderFilePresence.Probe(empty) == FilePresence.Empty, "An entire fileless subtree is proven empty");
    var branch = Path.Combine(presenceRoot, "Branch");
    Directory.CreateDirectory(Path.Combine(branch, "one", "two"));
    File.WriteAllBytes(Path.Combine(branch, "one", "two", "zero.dat"), []);
    Check(FolderFilePresence.Probe(branch) == FilePresence.ContainsFiles, "A zero-byte file three levels down keeps its ancestor branch");
    Check(FolderFilePresence.Probe(Path.Combine(branch, "one")) == FilePresence.ContainsFiles, "Every ancestor on the path to a deep file remains nonempty");
    var hidden = Path.Combine(presenceRoot, "HiddenOnly");
    Directory.CreateDirectory(hidden);
    string secret = Path.Combine(hidden, "hidden.dat");
    File.WriteAllText(secret, "");
    File.SetAttributes(secret, FileAttributes.Hidden | FileAttributes.System);
    Check(FolderFilePresence.Probe(hidden) == FilePresence.Empty, "Hidden/system-only branches are empty under default visibility");
    foreach (var attributes in new[] { FileAttributes.Hidden, FileAttributes.System, FileAttributes.Hidden | FileAttributes.System })
    {
        File.SetAttributes(secret, attributes);
        foreach (bool revealHidden in new[] { false, true })
        foreach (bool revealSystem in new[] { false, true })
        {
            bool visible = DirectoryReader.Read(hidden, showHidden: revealHidden, showSystem: revealSystem).Entries.Count > 0;
            Check((FolderFilePresence.Probe(hidden, showHidden: revealHidden, showSystem: revealSystem) == FilePresence.ContainsFiles) == visible
                && (FolderCounter.Count(hidden, showHidden: revealHidden, showSystem: revealSystem).Files > 0) == visible,
                $"Lists, recursive count and empty-branch filter agree for {attributes}, hidden={revealHidden}, system={revealSystem}");
        }
    }
    File.SetAttributes(secret, FileAttributes.Normal);
    File.SetAttributes(hidden, FileAttributes.Hidden);
    Check(FolderFilePresence.Probe(presenceRoot) == FilePresence.ContainsFiles, "A visible file branch remains nonempty beside a hidden folder");
    Check(FolderFilePresence.Probe(hidden).Equals(FilePresence.ContainsFiles), "An explicitly chosen folder is checked even when its own attribute is hidden");
    File.SetAttributes(hidden, FileAttributes.Normal);
    var invisibleTree = Path.Combine(presenceRoot, "InvisibleTree");
    var hiddenChild = Path.Combine(invisibleTree, "HiddenChild");
    Directory.CreateDirectory(hiddenChild);
    File.WriteAllText(Path.Combine(hiddenChild, "visible.txt"), "");
    File.SetAttributes(hiddenChild, FileAttributes.Hidden);
    Check(FolderFilePresence.Probe(invisibleTree) == FilePresence.Empty
        && FolderCounter.Count(invisibleTree).Files == 0, "Files below a hidden directory do not retain an otherwise empty visible branch");
    Check(FolderFilePresence.Probe(invisibleTree, showHidden: true) == FilePresence.ContainsFiles
        && FolderCounter.Count(invisibleTree, showHidden: true).Files == 1, "Revealing a hidden directory includes its descendant files in both recursive operations");
    File.SetAttributes(hiddenChild, FileAttributes.Normal);
    Check(FolderFilePresence.Probe(Path.Combine(presenceRoot, "Missing")) == FilePresence.Unknown, "An unavailable directory is unknown rather than empty");
    Check(FolderFilePresence.Probe(branch, budget: TimeSpan.Zero) == FilePresence.Unknown, "A time-limited scan never declares an unchecked branch empty");
    bool presenceCancelled = false;
    try { FolderFilePresence.Probe(branch, new CancellationToken(true)); }
    catch (OperationCanceledException) { presenceCancelled = true; }
    Check(presenceCancelled, "Folder filtering respects cancellation before enumeration");
    Check(FolderFilePresence.IsCloudTag(0x9000001A) && FolderFilePresence.IsCloudTag(0x9000F01A)
        && !FolderFilePresence.IsCloudTag(0xA000000C) && !FolderFilePresence.IsCloudTag(0xA0000003),
        "Cloud placeholder tags are distinguished from symbolic links and junctions");
}
finally
{
    foreach (var ownFile in Directory.EnumerateFiles(presenceRoot, "*", SearchOption.AllDirectories))
        File.SetAttributes(ownFile, FileAttributes.Normal);
    Directory.Delete(presenceRoot, true);
}

var totals = EntryTotals.From(sorting);
Check(StatusSummary.Text(totals, EntryTotals.From([sorting[0], sorting[1]])) == summary,
    "Cached totals produce the same complete status text as enumeration");
Check(totals.Add(sorting[0], -1).Add(sorting[0]) == totals, "Selection totals remain exact when entries are removed and added");
var lru = new BoundedCache<string, int>(3, 10, StringComparer.OrdinalIgnoreCase);
lru.Set("a", 1, 3); lru.Set("b", 2, 3); lru.Set("c", 3, 3);
Check(lru.TryGet("A", out int hot) && hot == 1, "Cache respects key comparison and reuses an existing value");
lru.Set("d", 4, 3);
Check(!lru.TryGet("b", out _) && lru.TryGet("a", out _), "Cache evicts the least recently used entry instead of clearing all values");
lru.Set("a", 10, 6);
Check(lru.Count <= 3 && lru.Weight <= 10 && lru.TryGet("a", out int updated) && updated == 10,
    "Replacing a cached item maintains entry and weight bounds");
lru.Set("oversized", 99, 11);
Check(!lru.TryGet("oversized", out _) && lru.Weight <= 10, "An oversized bitmap cannot exceed the cache memory budget");
var parallelCache = new BoundedCache<int, int>(64, 256);
int corrupt = 0;
Parallel.For(0, 4000, i =>
{
    int key = i % 100;
    parallelCache.Set(key, key, 4);
    if (parallelCache.TryGet(key, out int value) && value != key) Interlocked.Increment(ref corrupt);
});
Check(corrupt == 0 && parallelCache.Count <= 64 && parallelCache.Weight <= 256,
    "Concurrent cache access preserves values and both capacity limits");


var searchFixture = Path.Combine(Path.GetTempPath(), "pathwise-search-check-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(searchFixture);
try
{
    string data = Path.Combine(searchFixture, "data"), cache = Path.Combine(searchFixture, "cache");
    Directory.CreateDirectory(Path.Combine(data, "nested"));
    File.WriteAllText(Path.Combine(data, "annual report.PDF"), "synthetic");
    File.WriteAllText(Path.Combine(data, "nested", "Report annual.docx"), "synthetic");
    File.WriteAllText(Path.Combine(data, "nested", "hidden-report.pdf"), "");
    File.SetAttributes(Path.Combine(data, "nested", "hidden-report.pdf"), FileAttributes.Hidden);
    Check(new NameQuery("annual REPORT").Matches("Report annual.docx"), "Search terms match unordered, case-insensitive name parts");
    Check(new NameQuery("report*.doc?").Matches("Report annual.docx") && !new NameQuery("*.pdf").Matches("file.txt"),
        "Name search supports anchored star and question-mark patterns");
    Check(!new NameQuery("nested").Matches("annual report.PDF"), "Names are matched independently of the parent path");
    string retryCache = Path.Combine(searchFixture, "retry-cache");
    Directory.CreateDirectory(retryCache);
    string retryState = Path.Combine(retryCache, "index-retries.json");
    var nextAttempt = DateTime.UtcNow.AddDays(1);
    File.WriteAllText(retryState, System.Text.Json.JsonSerializer.Serialize(new[]
    {
        new { Path = Path.Combine(data, "nested"), Parent = (string?)null, Kind = 0, Attempts = 1, NextUtc = nextAttempt },
        new { Path = Path.Combine(data, "annual report.PDF"), Parent = (string?)data, Kind = 1, Attempts = 1, NextUtc = nextAttempt }
    }));
    File.WriteAllText(Path.Combine(data, "visible report.txt"), "synthetic");
    using (var retryIndex = new SearchIndex(retryCache, 1024 * 1024))
    {
        SearchBatch? last = null;
        await retryIndex.SearchAsync(data, "report", false, false, b => last = b);
        Check(last is { Finished: true, Unavailable: 2 } && last.Entries.Select(x => x.Name).SequenceEqual(["visible report.txt"]),
            "Stored retry deadlines defer only the affected file and directory");
        retryIndex.InvalidateScope(data, retryImmediately: true);
        await retryIndex.SearchAsync(data, "report", false, false, b => last = b);
        Check(last is { Finished: true, Unavailable: 0 } && last.Entries.Length == 3,
            "Explicit refresh overrides file and directory retry deadlines");
        retryIndex.Flush();
        Check(File.ReadAllText(retryState) == "[]", "Cleared retry deadlines stay cleared after reopening");
    }
    File.Delete(Path.Combine(data, "visible report.txt"));
    using (var index = new SearchIndex(cache, 1024 * 1024, useSqlite: false))
    {
        var batches = new List<SearchBatch>();
        await index.SearchIndexedAsync(data, "report", false, false, batches.Add);
        Check(batches.FirstOrDefault(batch => batch.Entries.Length > 0) is { Finished: false, Directories: 1 } first &&
            first.Entries.Single().Name == "annual report.PDF",
            "The first name-search hit is delivered before scanning descendants");
        Check(batches.LastOrDefault() is { Finished: true, Unavailable: 0, Entries.Length: 2 },
            "Recursive name search finds files on different levels and respects hidden visibility");
        SearchBatch? last = null;
        await index.SearchAsync(data, "*.pdf", true, false, b => last = b);
        Check(last!.Entries.Length == 2, "Search combines wildcard names with session visibility");
        index.Flush();
        Check(index.Statistics.Bytes > 0 && index.Statistics.Bytes <= index.Statistics.LimitBytes, "Index persists metadata within its size budget");

        if (OperatingSystem.IsWindows())
        {
            string shard = Directory.EnumerateFiles(cache, "*.json").First(f => Path.GetFileName(f) != "manifest.json"
                && System.Text.Json.JsonSerializer.Deserialize<IndexedDirectory>(File.ReadAllText(f))?.Path == data);
            using (var reader = new FileStream(shard, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                index.Invalidate(data);
                await index.SearchAsync(data, "report", false, false, _ => { });
                Check(index.Statistics.Error?.Contains("0x") == true && index.Statistics.Unavailable == 0,
                    "Cache write conflicts expose an error code without falsely marking the source inaccessible");
            }
            index.Invalidate(data);
            await index.SearchAsync(data, "report", false, false, _ => { });
            Check(index.Statistics.Error == null, "A successful cache write clears the previous transient write error");
            using var sharedReader = new FileStream(shard, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            index.Invalidate(data);
            await index.SearchAsync(data, "report", false, false, _ => { });
            Check(index.Statistics.Error == null, "Shared reads permit atomic cache replacement while a cached snapshot is being read: " + index.Statistics.Error);
        }

        File.WriteAllText(Path.Combine(data, "new-report.txt"), "");
        index.Invalidate(data);
        await index.SearchAsync(data, "new-report", false, false, b => last = b);
        Check(last!.Entries.Length == 1, "Invalidated directory includes newly created files in the next search");
        File.Delete(Path.Combine(data, "new-report.txt"));
        index.Invalidate(data);
        await index.SearchAsync(data, "new-report", false, false, b => last = b);
        Check(last!.Entries.Length == 0, "Fresh directory data removes stale cached search hits");
        bool stopped = false;
        try { await index.SearchAsync(data, "report", false, false, _ => { }, new CancellationToken(true)); }
        catch (OperationCanceledException) { stopped = true; }
        Check(stopped, "A superseded search can be cancelled");
    }


    using (var failures = new SearchIndex(Path.Combine(searchFixture, "failed-cache"), 1024 * 1024))
    {
        string missing = Path.Combine(searchFixture, "unavailable");
        for (int repeat = 0; repeat < 5; repeat++) await failures.SearchAsync(missing, "x", false, false, _ => { });
        Check(failures.Statistics.Unavailable == 1, "Repeated failures count one unavailable directory instead of repeated attempts");
        Directory.CreateDirectory(missing);
        await failures.SearchAsync(missing, "x", false, false, _ => { });
        Check(failures.Statistics.Unavailable == 0, "A recovered source is removed from the unavailable-directory count");
    }

    var summaries = Enumerable.Range(0, 300).Select(i => $"Prüfung-{i:D4}-Rechnung.PDF").ToArray();
    string signature = NameQuery.SummarizeNames(summaries);
    Check(summaries.All(name => new NameQuery(name.Substring(2, 6)).CouldMatch(signature))
        && new NameQuery("*.pdf RECHNUNG").CouldMatch(signature), "Persistent name preselection never rejects real substring or wildcard hits");
    string bulk = Path.Combine(searchFixture, "bulk"), bulkCache = Path.Combine(searchFixture, "bulk-cache");
    for (int d = 0; d < 50; d++)
    {
        string directory = Path.Combine(bulk, $"folder-{d:D3}");
        Directory.CreateDirectory(directory);
        for (int i = 0; i < 40; i++) File.WriteAllText(Path.Combine(directory, $"item-{i:D3}-report.log"), "");
    }
    string hotDirectory = Path.Combine(bulk, "hot");
    Directory.CreateDirectory(hotDirectory);
    File.WriteAllText(Path.Combine(hotDirectory, "keep-report.txt"), "");
    using (var automatic = new SearchIndex(bulkCache, 64 * 1024))
    {
        await automatic.SearchAsync(hotDirectory, "keep", false, false, _ => { });
        automatic.Start([new(bulk)]);
        var until = DateTime.UtcNow.AddSeconds(50);
        while (automatic.Statistics.Working && DateTime.UtcNow < until) await Task.Delay(50);
        automatic.Flush();
        Check(!automatic.Statistics.Working && automatic.CachedDirectory(hotDirectory) != null,
            "Automatic indexing preserves a searched hot directory while evicting never-searched data");
        Check(automatic.Statistics.Bytes <= automatic.Statistics.LimitBytes, "Automatic background indexing stays inside the disk cache budget");
        int cachedCount = automatic.Statistics.Directories;
        await Task.Delay(300);
        Check(automatic.Statistics.Directories == cachedCount, "Evicted branches are not immediately rebuilt in an endless background loop");
        var notified = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        automatic.Changed += _ => notified.TrySetResult();
        File.WriteAllText(Path.Combine(bulk, "watched-report.txt"), "");
        Check(await Task.WhenAny(notified.Task, Task.Delay(5000)) == notified.Task, "Changes in an attached source notify the running index");
        SearchBatch? result = null;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        await automatic.SearchAsync(bulk, "report", false, false, b => result = b);
        watch.Stop();
        Check(result is { Finished: true, Unavailable: 0 } && result.Entries.Length == 2002,
            "A recursive search remains complete across thousands of entries despite cache eviction");
        Console.WriteLine($"Search 2002 synthetic files with 64 KiB cache: {watch.Elapsed.TotalMilliseconds:F2} ms.");
        automatic.Configure(16 * 1024 * 1024, true);
        await automatic.SearchAsync(bulk, "report", false, false, b => result = b);
        watch.Restart();
        for (int repeat = 0; repeat < 5; repeat++)
            await automatic.SearchAsync(bulk, "report", false, false, b => result = b);
        watch.Stop();
        Console.WriteLine($"Warm search 2002 synthetic files, 5 repetitions: {watch.Elapsed.TotalMilliseconds:F2} ms.");
        await automatic.SearchAsync(bulk, "nonexistent-unique-token", false, false, b => result = b);
        Check(result is { Finished: true, Unavailable: 0 } && result.Entries.Length == 0,
            "Warm index name preselection can skip file lists without losing traversal completeness");
        automatic.Clear();
        Check(automatic.Statistics.Directories == 0 && File.Exists(Path.Combine(hotDirectory, "keep-report.txt")),
            "Clearing a populated automatic index leaves every original test file intact");
    }

    using (var reopened = new SearchIndex(cache, 1024 * 1024, useSqlite: false))
    {
        var batches = new List<SearchBatch>();
        await reopened.SearchAsync(data, "report", false, false, batches.Add);
        Check(batches.Any(b => b.Verifying && b.Entries.Length > 0) && batches.Last().Finished,
            "A restarted application delivers stored hits before verifying live metadata");
        Directory.Move(data, data + "-offline");
        reopened.InvalidateScope(data);
        SearchBatch? last = null;
        await reopened.SearchAsync(data, "report", false, false, b => last = b);
        Check(last is { Finished: true, Unavailable: > 0 } && last.Entries.Length == 2 && last.Entries.All(e => e.IsOffline),
            "Unavailable sources retain cached results clearly marked unverified rather than silently empty");
        Directory.Move(data + "-offline", data);
        reopened.Configure(1024, true);
        reopened.Flush();
        Check(reopened.Statistics.Bytes <= reopened.Statistics.LimitBytes && reopened.Statistics.Paused,
            "Reducing the cache limit evicts data and preserves pause state");
        await reopened.SearchAsync(data, "report", false, false, b => last = b);
        Check(last!.Entries.Length == 2, "Evicted data is searched directly even while automatic indexing is paused");
        reopened.Clear();
        Check(reopened.Statistics.Directories == 0 && File.Exists(Path.Combine(data, "annual report.PDF")),
            "Clearing the index leaves source files intact");
    }
}
finally
{
    foreach (var file in Directory.EnumerateFiles(searchFixture, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
    Directory.Delete(searchFixture, true);
}


var orderFixture = Enumerable.Range(0, 12000).Select(i => new BrowserEntry(
    $"item-{i % 79:D3}.{(i % 2 == 0 ? "dll" : "txt")}", $@"C:\Synthetic\{i}", i % 13 == 0,
    i % 5 == 0 ? null : i, i % 7 == 0 ? null : new DateTime(2025, 1, 1).AddDays(i % 30),
    new DateTime(2024, 1, 1).AddDays(i % 11), IsParent: i == 0)).ToArray();
foreach (var field in Enum.GetValues<SortField>())
foreach (bool descending in new[] { false, true })
    Check(SearchOrdering.Sort(orderFixture, field, descending, CancellationToken.None)
        .SequenceEqual(InteractionRules.Sort(orderFixture, field, descending)),
        $"Cancellable background sort preserves stable {field} ordering, descending={descending}");
bool sortingCancelled = false;
try { SearchOrdering.Sort(orderFixture, SortField.Name, false, new CancellationToken(true)); }
catch (OperationCanceledException) { sortingCancelled = true; }
Check(sortingCancelled, "Cancelled result ordering stops without producing a stale presentation");

await NewFeatureChecks.Run(Check);
await NewFeatureChecks.CheckInitialPriority(Check);
await NewFeatureChecks.CheckScanResume(Check);
await NewFeatureChecks.CheckInitialScheduling(Check);
await NewFeatureChecks.CheckSearchPreload(Check);
Console.WriteLine($"{checks} checks passed.");
if (args.Length == 1)
{
    // User-authorized read-only inspection: metadata only, no opening documents or executables.
    var snapshot = DirectoryReader.Read(args[0]);
    Check(snapshot.Entries.All(e => (File.GetAttributes(e.FullPath) & (FileAttributes.Hidden | FileAttributes.System)) == 0), "Authorized sample folder: hidden/system excluded");
    Check(snapshot.Entries.Where(e => !e.IsDirectory).All(e => e.Name == Path.GetFileName(e.FullPath)), "Authorized sample folder: complete file names retained");
    Console.WriteLine($"Sample folder: {snapshot.Entries.Count(e => e.IsDirectory)} folders; {snapshot.Entries.Count(e => !e.IsDirectory)} files; {snapshot.Entries.Where(e => !e.IsDirectory).Select(e => Path.GetExtension(e.Name).ToLowerInvariant()).Distinct().Count()} file extensions. No file contents read or changed.");
}
