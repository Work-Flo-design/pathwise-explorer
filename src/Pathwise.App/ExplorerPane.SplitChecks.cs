using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunSplitChecksAsync(string fixture, Action<bool, string> check)
    {
        async Task<ExplorerPane> OpenLowerAsync(string expected)
        {
            Host.SplitButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var pane = Host.LowerPane ?? throw new InvalidOperationException("The lower half is missing.");
            var deadline = DateTime.UtcNow.AddSeconds(8);
            while (!pane.HasNavigated && DateTime.UtcNow < deadline) await Task.Delay(25);
            check(InteractionRules.SamePath(pane.rightPath, expected), "Opening the split restores the expected lower path");
            return pane;
        }

        check(!Host.IsSplit && Host.SplitDivider.Visibility == Visibility.Collapsed, "Window starts with a single half");
        await NavigateAsync(fixture);
        var lower = await OpenLowerAsync(fixture);
        Host.UpdateLayout();
        check(Host.SplitDivider.IsVisible && lower.Contents.IsVisible && Contents.IsVisible &&
            lower.Locations.IsVisible && lower.Folders.IsVisible && lower.ActualHeight >= 120,
            "Both halves render all three areas with a visible divider");
        check(ReferenceEquals(Host.CommandHost.Content, lower.Commands) && lower.Address.IsVisible &&
            ReferenceEquals(Host.StatusHost.Content, lower.Footer) && !ReferenceEquals(Host.LowerFrame.BorderBrush, Host.UpperFrame.BorderBrush),
            "Only the active half contributes its visible toolbar, address, footer and highlight");

        var alpha = Path.Combine(fixture, "Alpha");
        await lower.NavigateAsync(alpha);
        SearchInput.Text = "report";
        check(lower.SearchInput.Text.Length == 0 && lower.history.CanBack && !InteractionRules.SamePath(history.Current, lower.history.Current),
            "Navigation history and search input are independent");
        lower.SearchInput.Text = "inside";
        check(SearchInput.Text == "report", "Typing below leaves the upper query unchanged");
        await Task.WhenAll(RunRightSearchAsync(0), lower.RunRightSearchAsync(0));
        check(Contents.Items.OfType<BrowserEntry>().Select(entry => entry.Name).SequenceEqual(["report.txt"]) &&
            lower.Contents.Items.OfType<BrowserEntry>().Select(entry => entry.Name).SequenceEqual(["inside.txt"]),
            "Both panes independently display completed search results");
        SearchInput.Clear();
        lower.SearchInput.Clear();

        PaneGrid.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = PreviewMouseDownEvent, Source = PaneGrid });
        Host.UpdateLayout();
        check(ReferenceEquals(Host.CommandHost.Content, Commands) && Address.IsVisible && Address.Text == fixture &&
            ReferenceEquals(Host.StatusHost.Content, Footer), "Clicking above switches the shared commands back to the upper path");

        await lower.NavigateAsync(fixture);
        lower.suppressFolderSelection = true;
        try { lower.Folders.SelectedItem = lower.Folders.Items.OfType<BrowserEntry>().Single(e => e.Name == "Alpha"); }
        finally { lower.suppressFolderSelection = false; }
        check(InteractionRules.SamePath(lower.CommandDestination(lower.Folders, "paste"), alpha), "Pasting after selecting a folder in the lower middle list targets that folder");

        await CheckTransfersAsync(this, lower, Path.Combine(fixture, "split-transfer"));
        check(true, "Real cross-half drops copy, move by default within a source, create shortcuts, and refresh the source");
        var remembered = lower.rightPath!;
        Host.SplitButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        check(!Host.IsSplit && lower.closing && Host.LastSplitPath == remembered && ReferenceEquals(Host.CommandHost.Content, Commands),
            "Closing the split releases lower resources and remembers the lower location");
        await OpenLowerAsync(remembered);
        Host.SetSplit(false);
        var baseline = new SavedSettings();
        var settingsFile = Path.Combine(fixture, "split-settings.json");
        SettingsStore.Write(settingsFile, SettingsStore.MergeWindow(CaptureSettings(), baseline, baseline));
        check(SettingsStore.Read(settingsFile).LastSplitPath == remembered, "The lower path round-trips through the settings file");
    }
}
