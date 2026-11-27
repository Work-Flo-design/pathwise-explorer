using System.Diagnostics;
using System.IO;
using System.Windows;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private void RunPerformanceMeasurements(string fixture, Action<bool, string> check)
    {
        // Synthetic metadata only: no file contents or cloud storage are accessed.
        var previous = rightEntries;
        var oldSort = sortField;
        var oldDescending = sortDescending;
        bool oldFilter = RightFileFilter.IsChecked == true;
        var rows = Enumerable.Range(0, 8000).Select(i =>
            new BrowserEntry($"item-{8000 - i:D5}.log", Path.Combine(fixture, $"item-{i:D5}.log"), false, i + 1, null)).ToArray();
        try
        {
            RightFileFilter.IsChecked = false;
            rightEntries = rows;
            sortField = SortField.Name; sortDescending = false;
            ApplySort();
            Contents.SelectedItem = Contents.Items[0];
            for (int i = 0; i < 10; i++) UpdateSummary();
            long before = GC.GetAllocatedBytesForCurrentThread();
            var timer = Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++) UpdateSummary();
            timer.Stop();
            string summary = $"Status 8000 entries / 1000 updates: {timer.Elapsed.TotalMilliseconds:F2} ms; {GC.GetAllocatedBytesForCurrentThread() - before} bytes allocated";
            before = GC.GetAllocatedBytesForCurrentThread();
            timer.Restart();
            for (int i = 0; i < 20; i++) ApplySort();
            timer.Stop();
            string sorting = $"Unchanged order 8000 entries / 20 updates: {timer.Elapsed.TotalMilliseconds:F2} ms; {GC.GetAllocatedBytesForCurrentThread() - before} bytes allocated";
            File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "performance-checks.txt"), [summary, sorting]);
            check(Contents.Items.Count == 8000 && Contents.SelectedItems.Count == 1 && Summary.Text.Contains("8’000"),
                "Performance fixture preserves all entries, selection and summary");

            var unchanged = Contents.ItemsSource;
            ApplySort();
            check(ReferenceEquals(unchanged, Contents.ItemsSource) && Contents.SelectedItems.Count == 1,
                "Unchanged sorting reuses the displayed snapshot without rebuilding selection or visuals");
            foreach (var field in Enum.GetValues<SortField>())
            foreach (bool descending in new[] { false, true })
            {
                sortField = field; sortDescending = descending;
                ApplySort();
                check(Contents.Items.Cast<BrowserEntry>().SequenceEqual(InteractionRules.Sort(rows, field, descending))
                    && Contents.SelectedItems.Count == 1,
                    $"Cached sorting still applies {field}, descending={descending} and preserves selection");
            }
            rightEntries = [rows[0] with { Length = 123 }, new("directory", Path.Combine(fixture, "directory"), true, null, null)];
            ApplySort();
            check(visibleTotals == new EntryTotals(1, 1, 123),
                "A refreshed snapshot invalidates ordering and status totals, including changed file metadata");
            Contents.SelectAll();
            check(selectedTotals == visibleTotals && Summary.Text == StatusSummary.Text(rightEntries, rightEntries, skippedRightEntries),
                "Select-all updates exact file and directory totals without scanning the full list on every selection event");
            Contents.UnselectAll();
            check(selectedTotals == default && !Summary.Text.Contains("ausgewählt"), "Clearing selection removes all incremental totals");

        }
        finally
        {
            rightEntries = previous; sortField = oldSort; sortDescending = oldDescending;
            RightFileFilter.IsChecked = oldFilter;
            ApplySort();
        }
    }
}
