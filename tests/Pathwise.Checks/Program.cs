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
Check(summary.Contains("23 B gesamt") && summary.Contains("2 Dateien ausgewählt") && summary.EndsWith("23 B"), "Status shows total and selected direct file sizes");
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

Console.WriteLine($"{checks} checks passed.");
if (args.Length == 1)
{
    // User-authorized read-only inspection: metadata only, no opening documents or executables.
    var snapshot = DirectoryReader.Read(args[0]);
    Check(snapshot.Entries.All(e => (File.GetAttributes(e.FullPath) & (FileAttributes.Hidden | FileAttributes.System)) == 0), "Authorized sample folder: hidden/system excluded");
    Check(snapshot.Entries.Where(e => !e.IsDirectory).All(e => e.Name == Path.GetFileName(e.FullPath)), "Authorized sample folder: complete file names retained");
    Console.WriteLine($"Sample folder: {snapshot.Entries.Count(e => e.IsDirectory)} folders; {snapshot.Entries.Count(e => !e.IsDirectory)} files; {snapshot.Entries.Where(e => !e.IsDirectory).Select(e => Path.GetExtension(e.Name).ToLowerInvariant()).Distinct().Count()} file extensions. No file contents read or changed.");
}
