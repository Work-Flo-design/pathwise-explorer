using Pathwise.Core;
using System.Diagnostics;

internal static class NewFeatureChecks
{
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
            using var index = new SearchIndex(cache, 16 * 1024 * 1024);
            index.Start([new(disk, 1), new(profile, 0), new(site, 6), new(business, 7), new(personal, 8)]);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            while (!index.Statistics.InitialComplete) await Task.Delay(25, timeout.Token);
            index.Flush();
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
                resumed.Start([new(data), new(later)], true);
                check(resumed.Statistics is { InitialComplete: true, Paused: true },
                    "Completed first-pass status survives restart independently of pause");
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
