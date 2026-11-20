using Pathwise.Core;
using System.Diagnostics;

internal static class NewFeatureChecks
{
    internal static async Task CheckSearchPreload(Action<bool, string> check)
    {
        if (!OperatingSystem.IsWindows()) return;
        string fixture = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "pathwise-preload-" + Guid.NewGuid().ToString("N")));
        string source = Path.Combine(fixture, "source"), nested = Path.Combine(source, "nested"), cache = Path.Combine(fixture, "cache");
        try
        {
            Directory.CreateDirectory(nested);
            string report = Path.Combine(nested, "Öl-Report.pdf");
            File.WriteAllText(report, "test");
            string hidden = Path.Combine(nested, "Öl-Geheim.pdf");
            File.WriteAllText(hidden, "test");
            File.SetAttributes(hidden, FileAttributes.Hidden);
            using var index = new SearchIndex(cache, 16 * 1024 * 1024);
            SearchBatch? batch = null;
            await index.SearchAsync(source, "Öl", true, false, value => batch = value);
            var stored = batch!.Entries.Single(item => item.FullPath == report);
            using var preload = await index.PreloadScopeAsync(source);
            check(preload?.DirectoryCount == 2, "SQLite loads a compact scope with grouped directory paths");
            await index.SearchIndexedAsync(source, "Öl", false, false, value => batch = value, preload: preload);
            check(batch!.Entries.Single() == stored, "Warm RAM search preserves accented names, visibility and complete result metadata");
            using var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            bool stopped = false;
            try { using var cancelledLoad = await index.PreloadScopeAsync(source, cancelled.Token); }
            catch (OperationCanceledException) { stopped = true; }
            check(stopped, "An obsolete scope preload respects cancellation");
            string added = Path.Combine(nested, "new-Report.pdf");
            File.WriteAllText(added, "updated");
            index.Invalidate(nested);
            await index.SearchIndexedAsync(source, "new-Report.pdf", false, false, value => batch = value, preload: preload);
            check(batch!.Entries.Single().FullPath == added, "Invalidated directories fall back to the live search despite an older RAM snapshot");
            await index.SearchIndexedAsync(nested, "new-Report.pdf", false, false, value => batch = value, preload: preload);
            check(batch!.Entries.Single().FullPath == added, "A snapshot for a different search scope leaves the ordinary search available");
            using var second = await index.PreloadScopeAsync(nested);
            var reserve = typeof(SearchScopePreload).GetMethod("Reserve", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            bool Charge(SearchScopePreload value, int mib) => (bool)reserve.Invoke(value, [mib * 1024L * 1024])!;
            check(second != null && Charge(preload!, 400) && !Charge(second, 150),
                "Simultaneous scopes share the 500 MiB budget");
            preload!.Dispose();
            check(Charge(second!, 150), "Releasing a scope makes its reservation available to another scope");
            File.SetAttributes(hidden, FileAttributes.Normal);
        }
        finally
        {
            if (Directory.Exists(fixture))
            {
                foreach (string file in Directory.EnumerateFiles(fixture, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(fixture, true);
            }
        }
    }

    internal static async Task CheckScanResume(Action<bool, string> check)
    {
        string fixture = Path.Combine(Path.GetTempPath(), "pathwise-resume-" + Guid.NewGuid().ToString("N"));
        string source = Path.Combine(fixture, "source"), cache = Path.Combine(fixture, "cache");
        const int folders = 240;
        try
        {
            for (int i = 0; i < folders; i++)
            {
                string folder = Directory.CreateDirectory(Path.Combine(source, $"folder-{i:D3}")).FullName;
                File.WriteAllText(Path.Combine(folder, "fixture.txt"), "");
            }
            long before;
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using (var first = new SearchIndex(cache, 16 * 1024 * 1024))
            {
                first.Start([new(source)]);
                while (first.Statistics.Files < 32) await Task.Delay(5, timeout.Token);
                first.Configure(16 * 1024 * 1024, true);
                await Task.Delay(60, timeout.Token);
                before = first.Statistics.Processed;
                check(before > 0 && before < folders + 1, "The fixture pauses an incomplete background traversal");
            }
            using (var progress = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(cache, "scan-progress.json"))))
                before = progress.RootElement.GetProperty("Processed").GetInt64();
            long completedCount;
            using (var resumed = new SearchIndex(cache, 16 * 1024 * 1024))
            {
                resumed.Start([new(source)], pause: true);
                var restored = resumed.Statistics;
                check(restored.Processed == before && !restored.InitialComplete,
                     $"A new index instance restores the interrupted position and verification count ({before} → {restored.Processed}, complete={restored.InitialComplete})");
                resumed.Configure(16 * 1024 * 1024, false);
                while (resumed.Statistics.Working) await Task.Delay(20, timeout.Token);
                var finished = resumed.Statistics;
                completedCount = finished.Processed;
                // A watcher may legitimately schedule an extra check independently of the traversal.
                check(finished is { Files: folders, InitialComplete: true } && completedCount - before < folders,
                    $"The unfinished traversal resumes without restarting from the root (processed={completedCount}, files={finished.Files})");
            }
            string additional = Directory.CreateDirectory(Path.Combine(fixture, "additional")).FullName;
            using (var expanded = new SearchIndex(cache, 16 * 1024 * 1024))
            {
                expanded.Start([new(source), new(additional, 5)]);
                while (expanded.Statistics.Working) await Task.Delay(20, timeout.Token);
                var expandedStatus = expanded.Statistics;
                check(expandedStatus.Processed > completedCount && expandedStatus.Processed < completedCount + folders
                    && expandedStatus.Sources?.Count == 2 && expandedStatus.InitialComplete,
                    "A newly attached source is scanned without restarting the other sources");
                completedCount = expandedStatus.Processed;
            }
            using (var reset = new SearchIndex(cache, 16 * 1024 * 1024))
            {
                reset.Start([new(source), new(additional, 5)], pause: true);
                check(reset.Statistics.InitialComplete && reset.Statistics.Processed >= completedCount,
                    "A completed checkpoint restores its count as well as its completion state");
                reset.Clear();
            }
            using (var fresh = new SearchIndex(cache, 16 * 1024 * 1024))
            {
                fresh.Start([new(source)], pause: true);
                check(fresh.Statistics is { Processed: 0, Files: 0, InitialComplete: false },
                    "Clearing the cache discards the checkpoint for a clean rebuild");
            }
        }
        finally { if (Directory.Exists(fixture)) Directory.Delete(fixture, true); }
    }

    internal static async Task CheckInitialScheduling(Action<bool, string> check)
    {
        string fixture = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "pathwise-scheduling-" + Guid.NewGuid().ToString("N")));
        string first = Path.Combine(fixture, "first"), next = Path.Combine(fixture, "next"), cache = Path.Combine(fixture, "cache");
        string excluded = Path.Combine(next, "test-work");
        SearchRoot[] roots = [new(first, 0, first), new(next, 1, next)];
        try
        {
            Directory.CreateDirectory(first);
            Directory.CreateDirectory(excluded);
            File.WriteAllText(Path.Combine(first, "old.txt"), "");
            File.WriteAllText(Path.Combine(excluded, "excluded-test.txt"), "");
            for (int i = 0; i < 160; i++)
                File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(next, $"data-{i:D3}")).FullName, "entry.txt"), "");
            using (var seed = new SearchIndex(cache, 16 * 1024 * 1024))
                await seed.SearchAsync(first, "old.txt", false, false, _ => { });
            File.WriteAllText(Path.Combine(first, "later.txt"), "");
            var queue = Enumerable.Repeat(new { Path = first, Force = false, Priority = 0 }, 3000)
                .Concat(Enumerable.Repeat(new { Path = next, Force = false, Priority = 1 }, 3000))
                .Append(new { Path = first, Force = true, Priority = -1 }).ToArray();
            string progress = Path.Combine(cache, "scan-progress.json");
            File.WriteAllText(progress, System.Text.Json.JsonSerializer.Serialize(new
            {
                Format = 1, Roots = roots, Seen = new[] { first }, Queue = queue, Unavailable = Array.Empty<string>(), Processed = 1, InitialComplete = false
            }));
            using (var checkpoint = new SearchIndex(cache, 16 * 1024 * 1024, excludedDirectory: excluded)) checkpoint.Start(roots, pause: true);
            using (var recorded = System.Text.Json.JsonDocument.Parse(File.ReadAllText(progress)))
                check(recorded.RootElement.GetProperty("Queue").GetArrayLength() == 2,
                    "Resuming a bloated checkpoint retains only the new source and the coalesced deferred update");

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using (var index = new SearchIndex(cache, 16 * 1024 * 1024, excludedDirectory: excluded))
            {
                index.Start(roots, pause: true);
                for (int i = 0; i < 400; i++) index.Invalidate(first);
                index.Configure(16 * 1024 * 1024, false);
                bool sawIndexing = false, flickered = false, updatedEarly = false;
                while (index.Statistics.Working)
                {
                    var status = index.Statistics;
                    var nextState = status.Sources!.Single(source => source.Path == next).State;
                    if (nextState == IndexSourceState.Indexing) sawIndexing = true;
                    if (sawIndexing && nextState == IndexSourceState.Pending) flickered = true;
                    if (!status.InitialComplete && index.CachedDirectory(first)?.Entries.Any(item => item.Entry.Name == "later.txt") == true
                        && !index.Statistics.InitialComplete) updatedEarly = true;
                    await Task.Delay(2, timeout.Token);
                }
                check(!updatedEarly && !flickered && sawIndexing && index.Statistics.InitialComplete &&
                    index.CachedDirectory(first)?.Entries.Any(item => item.Entry.Name == "later.txt") == true,
                    "First traversal completes with stable source status before processing queued changes");
                check(index.Statistics.Files == 162 && index.CachedDirectory(excluded) == null,
                    "The explicitly excluded development tree is absent from the background index");
                SearchBatch? results = null;
                await index.SearchIndexedAsync(next, "excluded-test.txt", false, false, batch => results = batch);
                check(results?.Entries.Length == 0, "The development exclusion also covers the direct search fallback");
            }
            using (var release = new SearchIndex(cache, 16 * 1024 * 1024))
            {
                release.Start(roots);
                while (release.Statistics.Working) await Task.Delay(10, timeout.Token);
                check(release.Statistics.Files == 163 && release.CachedDirectory(excluded)?.Entries.Length == 1,
                    "Removing the development exclusion restores the test tree without rebuilding the prior scan");
            }
        }
        finally { if (Directory.Exists(fixture)) Directory.Delete(fixture, true); }
    }

    internal static async Task CheckInitialPriority(Action<bool, string> check)
    {
        string fixture = Path.Combine(Path.GetTempPath(), "pathwise-priority-" + Guid.NewGuid().ToString("N"));
        string cache = Path.Combine(fixture, "cache");
        string disk = Path.Combine(fixture, "disk");
        string profile = Path.Combine(disk, "profile");
        string ordinary = Path.Combine(disk, "other");
        string local = Path.Combine(profile, "local");
        string site = Path.Combine(profile, "site");
        string business = Path.Combine(profile, "business");
        string personal = Path.Combine(profile, "personal");
        foreach (string path in new[] { ordinary, local, site, business, personal }) Directory.CreateDirectory(path);
        try
        {
            using var index = new SearchIndex(cache, 16 * 1024 * 1024, useSqlite: false);
            index.Start([new(disk, 1, disk, "Local disk"), new(profile, 0, disk, "Local disk"), new(site, 6), new(business, 7), new(personal, 8)]);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            while (!index.Statistics.InitialComplete) await Task.Delay(25, timeout.Token);
            index.Flush();
            var sourceRows = index.Statistics.Sources!;
            check(sourceRows.Count == 4 && sourceRows[0] is { Name: "Local disk", State: IndexSourceState.Ready }
                && sourceRows.All(source => source.State == IndexSourceState.Ready),
                "Index status groups the profile into its disk and completes each separate cloud source");
            var manifest = System.Text.Json.JsonSerializer.Deserialize<IndexRecord[]>(File.ReadAllText(Path.Combine(cache, "manifest.json")))!;
            var actual = manifest.Select(entry => entry.Path).ToArray();
            check(actual.SequenceEqual([profile, local, disk, ordinary, site, business, personal], StringComparer.OrdinalIgnoreCase),
                "Nested cloud roots remain deferred until their own phase, with no duplicate profile traversal");
        }
        finally { Directory.Delete(fixture, true); }
    }
    internal static async Task Run(Action<bool, string> check)
    {
        string fixture = Path.Combine(Path.GetTempPath(), "pathwise-properties-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(fixture);
        try
        {
            string data = Path.Combine(fixture, "data"), nested = Path.Combine(data, "nested"), cache = Path.Combine(fixture, "cache");
            Directory.CreateDirectory(nested);
            File.WriteAllBytes(Path.Combine(data, "a.dll"), new byte[11]);
            File.WriteAllBytes(Path.Combine(nested, "b.dll"), new byte[17]);
            File.WriteAllBytes(Path.Combine(nested, "hidden.sys"), new byte[23]);
            File.SetAttributes(Path.Combine(nested, "hidden.sys"), FileAttributes.Hidden | FileAttributes.System);
            BrowserEntry root = new("data", data, true, null, null), child = new("nested", nested, true, null, null);
            BrowserEntry file = new("a.dll", Path.Combine(data, "a.dll"), false, 11, null);
            var selection = new[] { root, child, file, root };
            check(SelectionProperties.Roots(selection).Length == 1, "Overlapping property selections reduce to unique roots");
            var verified = SelectionProperties.Measure(selection, null, null, CancellationToken.None);
            check(verified.Totals == new EntryTotals(2, 3, 51) && verified is { Finished: true, Skipped: 0, Provisional: false },
                "Properties count each directory and file once, including hidden/system entries and all logical bytes");
            var partial = SelectionProperties.Measure([new("absent", Path.Combine(data, "absent"), true, null, null)], null, null, CancellationToken.None);
            check(partial.Skipped == 1 && partial.Totals == default, "Unreadable property roots remain explicitly incomplete");
            bool stopped = false;
            try { SelectionProperties.Measure(selection, null, null, new CancellationToken(true)); }
            catch (OperationCanceledException) { stopped = true; }
            check(stopped, "Recursive properties support cancellation before filesystem access");
            using (var index = new SearchIndex(cache, 16 * 1024 * 1024))
            {
                await index.SearchAsync(data, ".dll", true, true, _ => { });
                var estimate = SelectionProperties.Measure(selection, index.CachedDirectory, null, CancellationToken.None);
                check(estimate.Provisional && estimate.Totals == verified.Totals, "Cached property estimates agree with validated metadata for unchanged data");
                check(index.Statistics.Files == 3 && index.Statistics.Directories == 2 && !index.Statistics.CountsPending,
                    "Index statistics count unique cached folders and files including hidden entries");
                index.Flush();
            }
            using (var reopened = new SearchIndex(cache, 16 * 1024 * 1024))
            {
                Directory.Move(data, data + "-offline");
                SearchBatch? batch = null;
                var timer = Stopwatch.StartNew();
                await reopened.SearchIndexedAsync(data, ".dll", false, false, b => batch = b);
                check(batch is { Finished: true, Unavailable: 0 } && batch.Entries.Length == 2 && batch.Entries.All(e => e.IsOffline),
                    "Restarted index search answers from persisted names without reopening an offline source and labels unverified hits");
                Console.WriteLine($"Restarted cache-only query, offline source: {timer.Elapsed.TotalMilliseconds:F2} ms.");
                await reopened.SearchIndexedAsync(data, "*.sys", true, true, b => batch = b);
                check(batch is { Finished: true, Unavailable: 0 } && batch.Entries.Single().Name == "hidden.sys",
                    "The SQLite shortlist still applies wildcard, hidden and system visibility rules");
                await reopened.SearchIndexedAsync(nested, ".dll", false, false, b => batch = b);
                check(batch is { Finished: true, Unavailable: 0 } && batch.Entries.Single().Name == "b.dll",
                    "The SQLite shortlist is confined to the selected folder subtree");
                stopped = false;
                try { await reopened.SearchIndexedAsync(data, ".dll", true, true, _ => { }, new CancellationToken(true)); }
                catch (OperationCanceledException) { stopped = true; }
                check(stopped, "Direct persisted-index query supports cancellation");
                Directory.Move(data + "-offline", data);
                File.WriteAllText(Path.Combine(data, "new.dll"), "");
                reopened.InvalidateScope(data);
                await reopened.SearchIndexedAsync(data, "*.dll", false, false, b => batch = b);
                check(batch!.Entries.Length == 3, "Explicit scope invalidation verifies saved data and discovers new names");
                File.SetAttributes(Path.Combine(nested, "hidden.sys"), FileAttributes.Normal);
                Directory.Delete(nested, true);
                reopened.Invalidate(data);
                await reopened.SearchIndexedAsync(data, ".dll", false, false, b => batch = b);
                check(reopened.Statistics.Files == 2 && reopened.Statistics.Directories == 1 && batch!.Entries.Length == 2,
                    "Deleted directory branches are removed from index statistics and subsequent queries");
            }
            string later = Path.Combine(fixture, "later");
            string offline = Path.Combine(fixture, "offline");
            Directory.CreateDirectory(later);
            File.WriteAllText(Path.Combine(later, "late.txt"), "");
            using (var automatic = new SearchIndex(Path.Combine(fixture, "automatic"), 16 * 1024 * 1024))
            {
                automatic.Start([new(data)]);
                var deadline = DateTime.UtcNow.AddSeconds(10);
                while (automatic.Statistics.Working && DateTime.UtcNow < deadline) await Task.Delay(25);
                check(automatic.Statistics is { InitialComplete: true, Working: false, Processed: > 0, Files: 2 },
                    "Background index distinguishes its completed first pass from later activity");
                automatic.Start([new(later)]);
                deadline = DateTime.UtcNow.AddSeconds(10);
                while ((!automatic.Statistics.InitialComplete || automatic.Statistics.Files != 3) && DateTime.UtcNow < deadline) await Task.Delay(25);
                check(automatic.Statistics is { InitialComplete: true, Files: 3 }, "A later attached source joins the running background index without rebuilding existing data");
                long previous = automatic.Statistics.Processed;
                automatic.RequestScopeRefresh(data);
                deadline = DateTime.UtcNow.AddSeconds(10);
                while ((automatic.Statistics.Processed <= previous || automatic.Statistics.Working) && DateTime.UtcNow < deadline) await Task.Delay(25);
                check(automatic.Statistics.Processed > previous && automatic.Statistics.Files == 3,
                    "An explicit notification-gap repair reconciles saved metadata even when a watcher is healthy again");
            }
            using (var resumed = new SearchIndex(Path.Combine(fixture, "automatic"), 16 * 1024 * 1024))
            {
                resumed.Start([new(data), new(later), new(offline)], true);
                check(resumed.Statistics is { InitialComplete: false, Paused: true }
                    && resumed.Statistics.Sources!.Count(source => source.State == IndexSourceState.Ready) == 2
                    && resumed.Statistics.Sources!.Single(source => source.Path == offline).State == IndexSourceState.Paused,
                    "Completed sources survive restart and a newly added source remains paused");
                resumed.Configure(16 * 1024 * 1024, false);
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                while (resumed.Statistics.Working) await Task.Delay(25, timeout.Token);
                check(resumed.Statistics.Sources!.Single(source => source.Path == offline).State == IndexSourceState.Unavailable,
                    "An unreachable source is distinguished from a completed source");
            }
        }
        finally
        {
            // Only the test-owned GUID fixture is ever mutated or removed.
            foreach (string file in Directory.EnumerateFiles(fixture, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(fixture, true);
        }
    }
}
