using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunSearchChecksAsync(string fixture, Action<bool, string> check)
    {
        string root = Path.Combine(fixture, "Search");
        Directory.CreateDirectory(Path.Combine(root, "nested"));
        File.WriteAllText(Path.Combine(root, "annual report.pdf"), "");
        File.WriteAllText(Path.Combine(root, "nested", "annual report.docx"), "");
        try
        {
            await NavigateAsync(root);
            Host.UpdateLayout();
            double footerHeight = Footer.ActualHeight;
            check(Status.Text.Length == 0 && Summary.IsVisible && Math.Abs(footerHeight - Summary.ActualHeight) < 1,
                "The idle footer has one line and no redundant ready message");
            var middle = Folders.ItemsSource;
            SearchInput.Text = "annual report";
            Host.UpdateLayout();
            check(SearchStatus.IsVisible && !Summary.IsVisible && Math.Abs(Footer.ActualHeight - footerHeight) < 1,
                "The preparing search replaces the counts in the same line");
            await RunRightSearchAsync(0);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(Contents.Items.Count == 2 && ReferenceEquals(Folders.ItemsSource, middle),
                "Recursive search replaces only the right pane");
            check(detailsView.Columns.Contains(searchLocationColumn) && SearchStatus.Text.Contains("Suche abgeschlossen"),
                "Search exposes locations and a truthful completion status");
            check(Summary.Visibility == Visibility.Collapsed && !SearchStatus.Text.Contains("gesamt") && !SearchStatus.Text.Contains("Treffer"),
                "Search footer contains only found folder/file counts and completion state");
            check(Math.Abs(Footer.ActualHeight - footerHeight) < 1,
                "The completed search does not change the footer height");
            var menu = BuildContextMenu(Contents);
            Contents.SelectedItem = Contents.Items[0];
            menu = BuildContextMenu(Contents);
            check(menu.Items.OfType<MenuItem>().Any(i => (i.Header as string) == "Übergeordneten Ordner öffnen"),
                "Search result context menu offers its containing folder");
            var nested = Folders.Items.OfType<BrowserEntry>().Single(e => e.Name == "nested");
            Folders.SelectedItem = nested;
            while (IsLoadingView) await Task.Delay(10);
            check(SearchInput.Text.Length == 0 && !SearchActive && Contents.Items.Count == 1,
                "Changing the middle folder cancels search and clears its input");
            using (var preloadWait = new CancellationTokenSource(TimeSpan.FromSeconds(4)))
                while (searchPreload == null || !StringComparer.OrdinalIgnoreCase.Equals(preloadingScope, nested.FullPath))
                    await Task.Delay(20, preloadWait.Token);
            var nestedPreload = searchPreload;
            check(nestedPreload.DirectoryCount > 0, "Selecting the middle folder loads its SQLite scope in the background");

            SearchInput.Text = "annual";
            await RunRightSearchAsync(0);
            var navigation = CreateNode("Synthetic search location", root);
            Locations.Items.Add(navigation);
            try
            {
                navigation.IsSelected = true;
                while (IsLoadingView) await Task.Delay(10);
                check(SearchInput.Text.Length == 0 && !SearchActive && rightPath == root,
                    "Changing the left location cancels search and clears its input");
                using (var preloadWait = new CancellationTokenSource(TimeSpan.FromSeconds(4)))
                    while (searchPreload == null || !StringComparer.OrdinalIgnoreCase.Equals(preloadingScope, root))
                        await Task.Delay(20, preloadWait.Token);
                check(!ReferenceEquals(nestedPreload, searchPreload) && nestedPreload.DirectoryCount == 0,
                    "Selecting a left location releases the old warmed scope and prepares the new one");
            }
            finally { Locations.Items.Remove(navigation); }

            var hit = Contents.Items.OfType<BrowserEntry>().First(e => !e.IsDirectory);
            await OpenSearchParentAsync(hit);
            check(!SearchActive && Contents.SelectedItem is BrowserEntry selected && selected.FullPath == hit.FullPath,
                "Opening a result's parent exits search and selects the hit");
            await NavigateAsync(root);
            SearchInput.Text = "not-found";
            await RunRightSearchAsync(0);
            SearchInput.Clear();
            check(Contents.Items.Count == 2 && !detailsView.Columns.Contains(searchLocationColumn),
                "Clearing search restores the normal folder list and columns");
            SearchInput.Text = "annual";
            SearchInput.Text = "no-hit";
            await RunRightSearchAsync(0);
            await Task.Delay(300);
            check(Contents.Items.Count == 0 && SearchStatus.Text.Contains("Suche abgeschlossen"),
                "Superseded query callbacks cannot overwrite the current results");
            SearchInput.Clear();
            var dialog = new SettingsWindow(defaultView, defaultSort, defaultDescending, theme, false, false) { Owner = Host };
            try
            {
                dialog.ConfigureIndexUi(() => EnsureSearchIndex().Statistics with
                {
                    Sources = Enum.GetValues<IndexSourceState>().Select((state, i) =>
                        new IndexSourceStatus(root, $"Testquelle {i}", state)).ToArray()
                }, ResetSearchIndexAsync);
                dialog.Show();
                dialog.SettingsTabs.SelectedIndex = 2;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                check(dialog.IndexLimitChoice == 1024 && dialog.IndexUsage.Text.Contains("Cache"),
                    "Search Index tab shows default budget and current disk usage");
                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3)))
                    while (dialog.IndexSourceList.Items.Count != Enum.GetValues<IndexSourceState>().Length)
                        await Task.Delay(20, timeout.Token);
                dialog.UpdateLayout();
                var sourceRow = (FrameworkElement)dialog.IndexSourceList.ItemContainerGenerator.ContainerFromIndex(2)!;
                var sourceText = string.Join(" ", VisualChildren<TextBlock>(sourceRow).Select(text => text.Text));
                check(sourceText.Contains("Testquelle 2") && sourceText.Contains("Index erstellt"),
                    "Search index settings render the source name, icon and status text");
                dialog.IndexLimitInput.Text = "0";
                check(!dialog.ApplyButton.IsEnabled, "An invalid index budget cannot be applied");
                dialog.IndexLimitInput.Text = "2";
                dialog.IndexPause.IsChecked = true;
                check(dialog.ApplyButton.IsEnabled && dialog.IndexLimitChoice == 2048 && dialog.IndexPausedChoice,
                    "Index budget and automatic pause are editable");

                dialog.IndexLimitInput.Text = "128";
                check(dialog.IndexLimitChoice == 131072 && dialog.IndexSizeSlider.Value == 5 && dialog.ApplyButton.IsEnabled,
                    "Free GB input accepts values above the slider maximum without clamping them");
                dialog.IndexLimitInput.Text = "1,5";
                check(dialog.IndexLimitChoice == 1536, "GB input accepts a decimal comma");
                dialog.IndexSizeSlider.Value = 4.5;
                check(dialog.IndexLimitChoice == 4608 && dialog.IndexSizeSlider.Maximum == 5
                    && dialog.IndexSizeSlider.TickFrequency == .5, "Cache slider selects half-GB steps up to 5 GB");


                dialog.UpdateLayout();
                var content = (FrameworkElement)dialog.Content;
                var size = content.RenderSize;
                var drawing = new System.Windows.Media.DrawingVisual();
                using (var dc = drawing.RenderOpen())
                {
                    dc.DrawRectangle((System.Windows.Media.Brush)Application.Current.Resources["CanvasBrush"], null, new Rect(size));
                    dc.DrawRectangle(new System.Windows.Media.VisualBrush(content), null, new Rect(size));
                }
                var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(size.Width),
                    (int)Math.Ceiling(size.Height), 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                bitmap.Render(drawing);
                var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                using var output = File.Create(Path.Combine(AppContext.BaseDirectory, "settings-search-index-check.png"));
                encoder.Save(output);
                check(size.Width > 300 && size.Height > 300, "Search index settings render within their window");

            }
            finally { dialog.Close(); }

            SearchInput.Text = "annual";
            await RunRightSearchAsync(0);
            int completedVersion = searchVersion;
            EnsureSearchIndex().Invalidate(root);
            await Task.Delay(650);
            check(!searchRunning && completedVersion == searchVersion && (SearchInput.ToolTip as string)?.Contains("F5") == true,
                "Filesystem changes mark completed results for refresh without restarting a broad search");
            SearchInput.Clear();

            await RunSelectionPropertyChecksAsync(root, check);
            await RunSettingsButtonChecksAsync(check);
            CheckHeaderLayout(check);
            await RenderCompactHeadersAsync();
            await NavigateAsync(root);
            await RunSearchResponsivenessChecksAsync(root, check);
            await ResetSearchIndexAsync(false);
            check(EnsureSearchIndex().Statistics.Directories == 0 && indexPaused && File.Exists(Path.Combine(root, "annual report.pdf")),
                "Cache deletion pauses automatic indexing without touching source files");
            await ResetSearchIndexAsync(true);
            check(!indexPaused && EnsureSearchIndex().Statistics.Directories == 0,
                "Index rebuild clears existing metadata and restores automatic-indexing mode");
        }
        finally { SearchInput.Clear(); await NavigateAsync(fixture); }
    }
    private async Task RunSelectionPropertyChecksAsync(string root, Action<bool, string> check)
    {
        File.WriteAllBytes(Path.Combine(root, "annual report.pdf"), new byte[1234567]);
        await NavigateAsync(root);
        Contents.SelectAll();
        check(BuildContextMenu(Contents).Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Eigenschaften")).IsEnabled,
            "Properties are enabled for a normal multi-selection outside search");
        var properties = new SelectionPropertiesWindow(Contents.SelectedItems.OfType<BrowserEntry>().ToArray(), EnsureSearchIndex) { Owner = Host };
        try
        {
            properties.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            await properties.Calculation;
            check(properties.Result.Text.Contains("1 Ordner") && properties.Result.Text.Contains("2 Dateien") && properties.Progress.Text == "Fertig",
                "Multi-selection properties asynchronously display recursive verified totals");
            check(properties.Result.Text.Contains($"{1234567:N0} Byte") && properties.Result.Text.Contains(StatusSummary.Size(1234567)),
                "Properties combine a readable size with the exact unrounded byte total");
            SaveWindowCheckImage(properties, "selection-properties-check.png");
        }
        finally { properties.Close(); Contents.UnselectAll(); }
        check(PaneHeaderPanel.ShortTitle("12345678901234567890") == "12345678901234567890",
            "Twenty-character titles remain unchanged");
    }

    private async Task RunSettingsButtonChecksAsync(Action<bool, string> check)
    {
        int saved = 500;
        var dialog = new SettingsWindow(defaultView, defaultSort, defaultDescending, theme, false, false) { Owner = Host };
        dialog.ApplySettingsAsync = window => { saved = window.TooltipDelayChoice; return Task.CompletedTask; };
        try
        {
            dialog.Show();
            dialog.TooltipDelayInput.Text = "700";
            dialog.ApplyButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(dialog.IsVisible && saved == 700, "Settings Apply saves without closing the settings window");
            var buttons = ((System.Windows.Controls.Panel)dialog.ApplyButton.Parent).Children.OfType<Button>().Select(b => b.Content as string);
            check(buttons.SequenceEqual(new[] { "OK", "Abbrechen", "Übernehmen" }), "Settings buttons are ordered OK Cancel Apply in the existing right-aligned group");
            dialog.TooltipDelayInput.Text = "900";
        }
        finally { dialog.Close(); }
        check(saved == 700, "Closing settings discards only edits made since the last Apply");

        var ok = new SettingsWindow(defaultView, defaultSort, defaultDescending, theme, false, false) { Owner = Host };
        ok.ApplySettingsAsync = window => { saved = window.TooltipDelayChoice; return Task.CompletedTask; };
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            ok.TooltipDelayInput.Text = "800";
            ok.OkButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        });
        bool? result = ok.ShowDialog();
        check(result == true && !ok.IsVisible && saved == 800, "Settings OK saves and closes its modal window");

        var failed = new SettingsWindow(defaultView, defaultSort, defaultDescending, theme, false, false) { Owner = Host };
        failed.ApplySettingsAsync = _ => Task.FromException(new IOException("Synthetic save error"));
        try
        {
            failed.Show();
            failed.ApplyButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(failed.IsVisible && failed.SettingsActionError.Visibility == Visibility.Visible,
                "Settings save failure remains visible without closing the dialog");
        }
        finally { failed.Close(); }
    }

}
