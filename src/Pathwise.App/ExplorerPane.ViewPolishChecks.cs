using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunViewPolishChecksAsync(string fixture, Action<bool, string> check)
    {
        var saved = CaptureSettings();
        var widths = detailsView.Columns.Select(c => c.Width).ToArray();
        string folder = Path.Combine(fixture, "ViewPolish");
        Directory.CreateDirectory(folder);
        string photo = Path.Combine(folder, "photo.png");
        WriteTestPicture(photo);
        File.WriteAllText(Path.Combine(folder, "info.log"), "own test metadata");
        try
        {
            check(Host.FindName("ThemePicker") == null, "Window header has no duplicate theme selector");
            var settingsDialog = new SettingsWindow(defaultView, defaultSort, defaultDescending, "Dunkel", false, false);
            check(settingsDialog.ThemeChoice == "Dunkel" && settingsDialog.DefaultTheme.Items.Count == 4,
                "Settings retain System, Light, Dark and High Contrast theme choices");
            settingsDialog.Close();
            await NavigateAsync(folder);
            var entry = Contents.Items.OfType<BrowserEntry>().Single(e => e.FullPath == photo);
            Contents.ItemsSource = new[] { new BrowserEntry("demo.EXE", Path.Combine(folder, "demo.EXE"), false, 1, null) };
            Contents.SelectedIndex = 0;
            var menu = BuildContextMenu(Contents);
            var labels = menu.Items.OfType<MenuItem>().Select(m => m.Header as string).ToList();
            check(labels.IndexOf("Als Administrator ausführen") == labels.IndexOf("Öffnen mit …") + 1,
                "EXE context menu places Run as administrator directly after Open with");
            Contents.ItemsSource = new[] { entry };
            Contents.SelectedIndex = 0;
            check(!BuildContextMenu(Contents).Items.OfType<MenuItem>().Any(m => (string)m.Header == "Als Administrator ausführen"),
                "Other file types do not receive Run as administrator");

            await NavigateAsync(folder);
            Contents.SelectedItem = entry;
            ViewPicker.SelectedIndex = (int)ContentView.Details;
            for (int step = 0; step < 4; step++) ChangeViewWithWheel(120, ModifierKeys.Control);
            check(contentView == ContentView.ExtraLarge && Contents.SelectedItems.Contains(entry),
                "Ctrl+wheel enlarges through all five views while retaining selection");
            check(ChangeViewWithWheel(120, ModifierKeys.Control) && contentView == ContentView.ExtraLarge,
                "Ctrl+wheel is consumed at the largest view without scrolling");
            ChangeViewWithWheel(-240, ModifierKeys.Control);
            check(contentView == ContentView.Medium, "Multiple wheel detents change the view by the corresponding number of sizes");
            ChangeViewWithWheel(60, ModifierKeys.Control);
            check(contentView == ContentView.Medium, "High-resolution wheel waits for a complete detent");
            ChangeViewWithWheel(60, ModifierKeys.Control);
            check(contentView == ContentView.Large, "High-resolution wheel accumulates partial detents");
            check(!ChangeViewWithWheel(-120, ModifierKeys.None) && contentView == ContentView.Large,
                "Ordinary wheel remains normal scrolling");
            ChangeViewWithWheel(-1200, ModifierKeys.Control);
            check(contentView == ContentView.Details && folderPreferences[PreferenceKey].View == ContentView.Details,
                "Ctrl+wheel clamps at Details and persists the current folder view");

            check(EntryInfoTip.BaseText(entry).Contains(entry.Size) && EntryInfoTip.BaseText(entry).Contains(entry.Changed),
                "Symbol tooltip contains file size and modification date");
            var dimensions = await WindowsImageProperties.GetAsync(entry, CancellationToken.None);
            check(dimensions is { Width: 640, Height: 480 }, "Windows metadata supplies original 640x480 image dimensions");
            check((WindowsImageProperties.StoreFlags(true) & 8) != 0 && (WindowsImageProperties.StoreFlags(true) & 16) == 0,
                "Cloud metadata requests fast properties and never opens slow originals");
            bool cancelled = false;
            try { await WindowsImageProperties.GetAsync(entry, new CancellationToken(true)); }
            catch (OperationCanceledException) { cancelled = true; }
            check(cancelled, "Cancelled tooltip metadata requests do not start property extraction");

            foreach (var mode in new[] { ContentView.Small, ContentView.Medium, ContentView.Large, ContentView.ExtraLarge })
            {
                ViewPicker.SelectedIndex = (int)mode;
                Contents.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                var row = Contents.ItemContainerGenerator.ContainerFromItem(entry) as ListViewItem;
                check(row?.ToolTip is EntryInfoTip, $"Whole item has the details tooltip in symbol view: {mode}");
                if (mode == ContentView.Medium)
                {
                    var tip = (EntryInfoTip)row!.ToolTip;
                    tip.PlacementTarget = row;
                    try
                    {
                        tip.IsOpen = true;
                        for (int attempt = 0; attempt < 40 && !(tip.Content is TextBlock block && block.Text.Contains("640 × 480")); attempt++)
                            await Task.Delay(50);
                        check(tip.Content is TextBlock text && text.Text.Contains("640 × 480") && text.Text.Contains(entry.Size),
                            "Opening the real tooltip adds original image dimensions without losing basic details");
                    }
                    finally { tip.IsOpen = false; }
                }
            }

            // Fit all columns from the outset, without requiring a user resize.
            Host.Width = 1800; Host.Height = 900;
            LeftWidth.Width = new GridLength(1, GridUnitType.Star);
            MiddleWidth.Width = new GridLength(1, GridUnitType.Star);
            RightWidth.Width = new GridLength(6, GridUnitType.Star);
            foreach (var column in detailsView.Columns) column.Width = 80;
            rightEntries = Enumerable.Range(0, 250).Select(i => new BrowserEntry($"row-{i:D4}.log",
                Path.Combine(folder, $"row-{i:D4}.log"), false, i + 1, DateTime.Now)).ToArray();
            ApplySort();
            ViewPicker.SelectedIndex = (int)ContentView.Details;
            Contents.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            RefreshDetailsScrolling();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(detailsScroll != null && headerScroll != null && detailsScroll.ComputedHorizontalScrollBarVisibility != Visibility.Visible && detailsScroll.ScrollableWidth < 1,
                "Fitting details columns have no initial horizontal scrollbar or blank scroll range");

            detailsView.Columns[0].Width = 1500;
            Contents.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var scroll = detailsScroll!;
            check(scroll.ComputedHorizontalScrollBarVisibility == Visibility.Visible && scroll.ScrollableWidth > 100,
                "Overflowing details columns show a horizontal scrollbar");
            scroll.ScrollToHorizontalOffset(240);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Contents.UpdateLayout();
            var header = VisualChildren<GridViewColumnHeader>(Contents).First(h => ReferenceEquals(h.Column, detailsView.Columns[0]));
            var firstRow = (ListViewItem)Contents.ItemContainerGenerator.ContainerFromIndex(0)!;
            var cells = VisualChildren<GridViewRowPresenter>(firstRow).Single();
            double headerX = header.TransformToAncestor(Contents).Transform(new Point()).X;
            double rowX = cells.TransformToAncestor(Contents).Transform(new Point()).X;
            check(scroll.HorizontalOffset > 100 && Math.Abs(headerScroll!.HorizontalOffset - scroll.HorizontalOffset) < 1
                && Math.Abs(headerX - rowX) <= 3, $"Details header and rows move together (header={headerX}, row={rowX})");
            scroll.ScrollToRightEnd();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(Math.Abs(headerScroll!.HorizontalOffset - scroll.HorizontalOffset) <= 3,
                "Details header remains synchronized at the far right with a vertical scrollbar present");

            foreach (var column in detailsView.Columns) column.Width = 80;
            Contents.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(scroll.ComputedHorizontalScrollBarVisibility != Visibility.Visible && scroll.HorizontalOffset < 1 && headerScroll!.HorizontalOffset < 1,
                "Fitting columns clear the stale horizontal offset and unnecessary scrollbar");
            RightWidth.Width = new GridLength(2, GridUnitType.Star);
            PaneGrid.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(scroll.ComputedHorizontalScrollBarVisibility != Visibility.Visible,
                "Shrinking the right pane keeps horizontal scrolling hidden while columns still fit");

            ViewPicker.SelectedIndex = (int)ContentView.Large;
            Contents.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(detailsScroll == null && headerScroll == null, "Symbol views detach details-scroll synchronization");
            ViewPicker.SelectedIndex = (int)ContentView.Details;
            Contents.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(detailsScroll != null && detailsScroll.ComputedHorizontalScrollBarVisibility != Visibility.Visible,
                "Returning to Details initializes scrollbar visibility correctly");
        }
        finally
        {
            for (int i = 0; i < widths.Length; i++) detailsView.Columns[i].Width = widths[i];
            Host.WindowState = WindowState.Normal;
            ApplySavedSettings(saved);
            await NavigateAsync(fixture);
        }
    }
}
