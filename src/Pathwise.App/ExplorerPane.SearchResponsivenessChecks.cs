using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunSearchResponsivenessChecksAsync(string root, Action<bool, string> check)
    {
        var rows = Enumerable.Range(0, 150000).Select(i =>
            new BrowserEntry($"module-{150000 - i:D7}.dll", Path.Combine(root, $"module-{i:D7}.dll"), false, i, null)).ToArray();
        var timer = Stopwatch.StartNew();
        double previous = 0, maximum = 0;
        int ticks = 0;
        var heartbeat = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(10) };
        heartbeat.Tick += (_, _) =>
        {
            double now = timer.Elapsed.TotalMilliseconds;
            if (previous > 0) maximum = Math.Max(maximum, now - previous);
            previous = now; ticks++;
        };
        searchTestSource = (_, _, _, _, publish, token) => Task.Run(() =>
        {
            for (int i = 0; i < 12; i++)
            {
                token.ThrowIfCancellationRequested();
                publish(new(rows, i + 1, 0, false, false));
                Thread.Sleep(30);
            }
            token.WaitHandle.WaitOne();
            token.ThrowIfCancellationRequested();
        }, token);
        heartbeat.Start();
        Task? running = null;
        try
        {
            SearchInput.Text = ".dll";
            running = RunRightSearchAsync(0);
            var deadline = DateTime.UtcNow.AddSeconds(20);
            while (Contents.Items.Count != rows.Length && DateTime.UtcNow < deadline) await Task.Delay(20);
            check(Contents.Items.Count == rows.Length && ticks >= 3,
                "150000 DLL hits are prepared while the input dispatcher continues processing");
            var cancel = Stopwatch.StartNew();
            SearchInput.Clear();
            await running.WaitAsync(TimeSpan.FromSeconds(5));
            cancel.Stop();
            await Task.Delay(120);
            check(!searchRunning && SearchStatus.Visibility == Visibility.Collapsed && Contents.Items.Count == 2,
                "Escape/clear cancels an active broad search and restores the normal folder immediately");
            File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "search-responsiveness.txt"),
                [$"150000 hits: maximum input gap {maximum:F2} ms; clear and cancel {cancel.Elapsed.TotalMilliseconds:F2} ms; ticks {ticks}."]);
            check(cancel.ElapsedMilliseconds < 500 && maximum < 500,
                $"Large-result search keeps input gaps and cancellation below 500 ms (gap {maximum:F1} ms, cancellation {cancel.Elapsed.TotalMilliseconds:F1} ms)");
        }
        finally
        {
            SearchInput.Clear();
            searchTestSource = null;
            heartbeat.Stop();
            if (running != null) await running;
        }
    }

    private void CheckHeaderLayout(Action<bool, string> check)
    {
        var title = new TextBlock { Text = "An example folder name", FontSize = 18, TextTrimming = TextTrimming.CharacterEllipsis };
        var input = new TextBox { FontSize = SystemFonts.MessageFontSize, Padding = new Thickness(4, 0, 4, 0), BorderThickness = new Thickness(0) };
        var grid = new Grid(); grid.Children.Add(input);
        var border = new Border { Child = grid, Height = 34, BorderThickness = new Thickness(1) };
        var filter = new CheckBox { Content = "Nur Ordner mit Dateien", FontSize = 12, MinHeight = 0, Padding = new Thickness(4, 0, 0, 0) };
        var header = new PaneHeaderPanel { MinHeight = 34 };
        header.Children.Add(title); header.Children.Add(border); header.Children.Add(filter);
        void Layout(double width)
        {
            header.Measure(new Size(width, 100));
            header.Arrange(new Rect(0, 0, width, header.DesiredSize.Height));
        }
        Layout(900);
        check(title.Text == "An example folder n…" && PaneHeaderPanel.ShortTitle("1234567890123456789😀long") == "1234567890123456789…",
            "Long titles shorten to twenty text elements before allocating search width");
        double natural = title.DesiredSize.Width, full = header.FullFilterWidth;
        check(border.Visibility == Visibility.Visible && border.RenderSize.Width == 360 && border.RenderSize.Height == 34,
            "Search field has generous Explorer-like width and the configured path-field height");
        double width = natural + header.MinimumSearchWidth + full + 17;
        Layout(width);
        check(Equals(filter.Content, "Nur Ordner mit Dateien") && border.Visibility == Visibility.Visible,
            "Search field shrinks before other header content");
        Layout(width - 2);
        check(border.Visibility == Visibility.Collapsed && Equals(filter.Content, "Nur Ordner mit Dateien") && title.RenderSize.Width >= natural - 1,
            "Narrow header hides search first while retaining title and filter caption");
        Layout(natural + full + 7);
        check(Equals(filter.Content, "Mit Dateien") && title.RenderSize.Width >= natural - 1,
            "Only after hiding search does the filter caption shorten");
        Layout(200);
        check(border.Visibility == Visibility.Collapsed && title.RenderSize.Width < natural,
            "Folder title trims further only after search and long filter caption give way");
        filter.IsChecked = true;
        PaneHeaderPanel.SetHiddenCount(filter, 12);
        Layout(900);
        check(Equals(filter.Content, "12 Ordner ausgeblendet"), "Checked filter caption displays the actual hidden-folder count");
        PaneHeaderPanel.SetFilterPending(filter, true);
        Layout(900);
        check(Equals(filter.Content, "Ordner werden geprüft …"), "Pending filter does not pretend that its hidden-folder count is known");
        check(Math.Abs(MiddleHeading.ActualHeight - RightHeading.ActualHeight) < 1
            && Math.Abs(RightHeaderRow.MinHeight - Address.ActualHeight) < 1 && Math.Abs(SearchBoxBorder.Height - Address.ActualHeight) < 1,
            "Both header rows and search field follow the actual path-field height");
        check(SearchMagnifier.Content is TextBlock { FontFamily.Source: "Segoe MDL2 Assets" },
            "Search field includes a Windows magnifier glyph");
    }
    private async Task RenderCompactHeadersAsync()
    {
        var width = RightWidth.Width;
        string text = SearchInput.Text;
        bool wasReady = ready;
        bool? leftChecked = MiddleFileFilter.IsChecked, rightChecked = RightFileFilter.IsChecked;
        int leftCount = PaneHeaderPanel.GetHiddenCount(MiddleFileFilter), rightCount = PaneHeaderPanel.GetHiddenCount(RightFileFilter);
        bool leftPending = PaneHeaderPanel.GetFilterPending(MiddleFileFilter), rightPending = PaneHeaderPanel.GetFilterPending(RightFileFilter);
        try
        {
            ready = false;
            SearchInput.Text = ".dll";
            MiddleFileFilter.IsChecked = RightFileFilter.IsChecked = true;
            SetFilterCaption(MiddleFileFilter, 3, false);
            SetFilterCaption(RightFileFilter, 3, false);
            foreach (int paneWidth in new[] { 320, 760 })
            {
                RightWidth.Width = new GridLength(paneWidth);
                UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                double left = MiddleHeading.ActualWidth, right = RightHeading.ActualWidth;
                double height = Math.Max(MiddleHeading.ActualHeight, RightHeading.ActualHeight);
                var drawing = new System.Windows.Media.DrawingVisual();
                using (var dc = drawing.RenderOpen())
                {
                    dc.DrawRectangle((System.Windows.Media.Brush)Application.Current.Resources["SurfaceBrush"], null, new Rect(0, 0, left + right + 16, height));
                    dc.DrawRectangle(new System.Windows.Media.VisualBrush(MiddleHeading) { ViewboxUnits = System.Windows.Media.BrushMappingMode.Absolute, Viewbox = new Rect(System.Windows.Media.VisualTreeHelper.GetOffset(MiddleHeading).X, System.Windows.Media.VisualTreeHelper.GetOffset(MiddleHeading).Y, left, MiddleHeading.ActualHeight) }, null, new Rect(0, 0, left, MiddleHeading.ActualHeight));
                    dc.DrawRectangle(new System.Windows.Media.VisualBrush(RightHeading) { ViewboxUnits = System.Windows.Media.BrushMappingMode.Absolute, Viewbox = new Rect(System.Windows.Media.VisualTreeHelper.GetOffset(RightHeading).X, System.Windows.Media.VisualTreeHelper.GetOffset(RightHeading).Y, right, RightHeading.ActualHeight) }, null, new Rect(left + 16, 0, right, RightHeading.ActualHeight));
                }
                var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(left + right + 16),
                    (int)Math.Ceiling(height), 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                bitmap.Render(drawing);
                var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                using var output = File.Create(Path.Combine(AppContext.BaseDirectory, $"headers-{paneWidth}-check.png"));
                encoder.Save(output);
            }
        }
        finally
        {
            SearchInput.Text = text;
            MiddleFileFilter.IsChecked = leftChecked; RightFileFilter.IsChecked = rightChecked;
            SetFilterCaption(MiddleFileFilter, leftCount, leftPending);
            SetFilterCaption(RightFileFilter, rightCount, rightPending);
            ready = wasReady;
            RightWidth.Width = width; UpdateLayout();
        }
    }
}
