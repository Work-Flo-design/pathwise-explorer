using System.IO;
using System.Windows.Controls;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunQuickAccessChecksAsync(string fixture, Action<bool, string> check)
    {
        var reader = quickAccessReader;
        var writer = quickAccessWriter;
        var original = favorites.ToArray();
        var alpha = new BrowserEntry("Alpha", Path.Combine(fixture, "Alpha"), true, null, null);
        var beta = new BrowserEntry("Beta", Path.Combine(fixture, "Beta"), true, null, null);
        IReadOnlyList<BrowserEntry> pins = [];
        quickAccessReader = () => Task.FromResult(pins);
        quickAccessWriter = (path, pinned) =>
        {
            pins = pinned ? pins.Append(new BrowserEntry(Path.GetFileName(path), path, true, null, null)).ToArray() : pins.Where(e => !InteractionRules.SamePath(e.FullPath, path)).ToArray();
            return Task.FromResult(pins);
        };
        try
        {
            ApplyQuickAccess([]);
            await GoToFavoritesAsync();
            check(favorites.Count == 0 && quickAccessRoot!.Items.Count == 0 && Contents.Items.Count == 0 && Folders.Items.Count == 1, "Empty Windows pins stay empty without fabricated user-folder favorites");
            pins = [alpha, beta];
            await RefreshQuickAccessAsync(true);
            check(favorites.Count == 2 && quickAccessRoot!.Items.Count == 2 && Contents.Items.Count == 2 && Folders.Items.Count == 3, $"Shell pin snapshots populate navigation and both Quick Access panes (pins={favorites.Count}, tree={quickAccessRoot?.Items.Count}, right={Contents.Items.Count}, middle={Folders.Items.Count})");
            var node = quickAccessRoot!.Items.OfType<TreeViewItem>().Single(n => (string)n.Tag == alpha.FullPath);
            node.IsExpanded = true;
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (node.Items.Count == 1 && node.Items[0] is TreeViewItem { Tag: "@placeholder" } && DateTime.UtcNow < deadline) await Task.Delay(20);
            pins = [beta, alpha];
            await RefreshQuickAccessAsync(true);
            check(ReferenceEquals(quickAccessRoot.Items[1], node) && node.IsExpanded, "Pin refresh preserves existing expanded nodes and follows Windows order");
            Contents.SelectedItem = Contents.Items.OfType<BrowserEntry>().Single(e => e.FullPath == alpha.FullPath);
            check(BuildContextMenu(Contents).Items.OfType<MenuItem>().Any(m => (string)m.Header == "Von Schnellzugriff lösen"), "Pinned folders offer Unpin in the normal folder context menu");
            await ExecuteCommandAsync("quick-unpin", [alpha], null);
            check(!IsQuickAccessPinned(alpha.FullPath) && Directory.Exists(alpha.FullPath) && Contents.Items.Count == 1, "Unpin refreshes Quick Access without deleting the folder");
            await NavigateAsync(fixture);
            Contents.SelectedItem = Contents.Items.OfType<BrowserEntry>().Single(e => e.FullPath == alpha.FullPath);
            check(BuildContextMenu(Contents).Items.OfType<MenuItem>().Any(m => (string)m.Header == "An Schnellzugriff anheften"), "Unpinned folders offer Pin in their context menu");
            var middle = Folders.ItemsSource;
            var right = Contents.ItemsSource;
            await ExecuteCommandAsync("quick-pin", [alpha], null);
            check(IsQuickAccessPinned(alpha.FullPath) && ReferenceEquals(middle, Folders.ItemsSource) && ReferenceEquals(right, Contents.ItemsSource) && history.Current == fixture, "Pinning from a normal folder leaves current panes and navigation intact");
            pins = [beta];
            await RefreshQuickAccessAsync(true);
            check(!IsQuickAccessPinned(alpha.FullPath) && ReferenceEquals(middle, Folders.ItemsSource) && history.Current == fixture, "External pin changes update the sidebar without navigating away");
            var lateSnapshot = new TaskCompletionSource<IReadOnlyList<BrowserEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);
            quickAccessReader = () => lateSnapshot.Task;
            var outdatedRefresh = RefreshQuickAccessAsync(true);
            quickAccessReader = () => Task.FromResult(pins);
            await RefreshQuickAccessAsync(true);
            lateSnapshot.SetResult([alpha]);
            await outdatedRefresh;
            check(!IsQuickAccessPinned(alpha.FullPath) && IsQuickAccessPinned(beta.FullPath), "An older shell snapshot cannot overwrite a newer Quick Access result");
            var lateNavigation = new TaskCompletionSource<IReadOnlyList<BrowserEntry>>(TaskCreationOptions.RunContinuationsAsynchronously);
            quickAccessReader = () => lateNavigation.Task;
            var oldNavigation = GoToFavoritesAsync();
            await NavigateAsync(beta.FullPath);
            lateNavigation.SetResult(pins);
            await oldNavigation;
            check(history.Current == beta.FullPath, "A delayed Quick Access request cannot override newer folder navigation");
            quickAccessReader = () => throw new IOException("Synthetic shell error");
            await RefreshQuickAccessAsync(true);
            check(favorites.Count == 1 && Status.Text.StartsWith("Windows-Schnellzugriff konnte nicht"), "Shell read failure preserves the previous pin list and reports the failure");
            quickAccessReader = () => Task.FromResult(pins);
            quickAccessWriter = (_, _) => throw new IOException("Synthetic pin error");
            await ExecuteCommandAsync("quick-pin", [alpha], null);
            check(!quickAccessBusy && !IsQuickAccessPinned(alpha.FullPath) && Status.Text.StartsWith("Schnellzugriff-Aktion nicht"), "Shell command failure does not invent a successful pin");
        }
        finally
        {
            quickAccessReader = reader;
            quickAccessWriter = writer;
            ApplyQuickAccess(original);
        }

        if (!Environment.GetCommandLineArgs().Contains("--test-quick-access")) return;
        var testPath = Path.Combine(fixture, "QuickAccess-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testPath);
        File.WriteAllText(Path.Combine(testPath, "sample.txt"), "PathWise synthetic Quick Access test");
        var testEntry = new BrowserEntry("Quick Access test", testPath, true, null, null);
        var before = await WindowsQuickAccess.ReadAsync();
        try
        {
            await WindowsQuickAccess.SetPinnedAsync(testPath, true);
            check((await WindowsQuickAccess.ReadAsync()).Any(e => InteractionRules.SamePath(e.FullPath, testPath)), "Windows shell pin verb changes the real shared Quick Access list");
            await RefreshQuickAccessAsync(true);
            check(IsQuickAccessPinned(testPath), "PathWise imports an externally requested Windows pin");
            await ExecuteCommandAsync("quick-unpin", [testEntry], null);
            check(!(await WindowsQuickAccess.ReadAsync()).Any(e => InteractionRules.SamePath(e.FullPath, testPath)), "PathWise Unpin is confirmed by independently reading Windows");
            await ExecuteCommandAsync("quick-pin", [testEntry], null);
            check((await WindowsQuickAccess.ReadAsync()).Any(e => InteractionRules.SamePath(e.FullPath, testPath)), "PathWise Pin is confirmed by independently reading Windows");
            await WindowsQuickAccess.SetPinnedAsync(testPath, false);
            await RefreshQuickAccessAsync(true);
            check(!IsQuickAccessPinned(testPath) && Directory.Exists(testPath), "External Windows unpin reaches PathWise without deleting any folder");
        }
        finally
        {
            await WindowsQuickAccess.SetPinnedAsync(testPath, false);
            await RefreshQuickAccessAsync(true);
        }
        var after = await WindowsQuickAccess.ReadAsync();
        check(before.Select(e => e.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(after.Select(e => e.FullPath)), "Native tests restore the original Windows pin set and alter only their own test pin");
    }
}
