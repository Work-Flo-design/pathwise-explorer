using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task CheckGuideWindowAsync(InfoWindow help, Action<bool, string> check)
    {
        check(help.ResizeMode == ResizeMode.CanResizeWithGrip && help.SizeToContent == SizeToContent.Manual,
            "Help window can be resized independently of document length");
        help.Width = 760; help.Height = 650; help.UpdateLayout();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var scroll = VisualChildren<ScrollViewer>(help.GuideReader).First();
        check(scroll.ScrollableHeight > 0 && help.GuideReader.Document.Blocks.Count > 25,
            "User guide is structured and scrolls within a finite viewport");
        SaveWindowCheckImage(help, "help-wide-check.png");
        double previousHeight = help.ActualHeight;
        help.Width = 420; help.Height = 380; help.UpdateLayout();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        check(help.ActualWidth < 500 && help.ActualHeight < previousHeight && scroll.ScrollableHeight > 0,
            "Help reflows after narrowing and shortening the window");
        check(scroll.ExtentWidth <= scroll.ViewportWidth + 1, "Narrow help keeps the entire text width inside its viewport");
        scroll.ScrollToEnd();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var close = VisualChildren<Button>(help).Single(b => Equals(b.Content, "Schließen"));
        var content = (FrameworkElement)help.Content;
        Point point = close.TranslatePoint(new Point(), content);
        check(scroll.VerticalOffset > 0 && point.Y + close.ActualHeight <= content.ActualHeight + 1,
            "Guide can reach its end while Close remains visible outside the scrolling text");
        var text = new TextRange(help.GuideReader.Document.ContentStart, help.GuideReader.Document.ContentEnd).Text;
        check(text.Contains("Strg+N") && text.Contains("Cache löschen") && text.Contains("Byte") && text.Contains("Verweildauer"),
            "Guide explains multiple windows, cache actions, exact sizes and dwell time");
        SaveWindowCheckImage(help, "help-narrow-end-check.png");
    }
    private static void SaveWindowCheckImage(Window window, string name)
    {
        window.UpdateLayout();
        var content = (FrameworkElement)window.Content;
        var size = content.RenderSize;
        var drawing = new DrawingVisual();
        using (var dc = drawing.RenderOpen())
        {
            dc.DrawRectangle((Brush)Application.Current.Resources["CanvasBrush"], null, new Rect(size));
            var offset = VisualTreeHelper.GetOffset(content);
            dc.DrawRectangle(new VisualBrush(content) { ViewboxUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(offset.X, offset.Y, size.Width, size.Height) }, null, new Rect(size));
        }
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width), (int)Math.Ceiling(size.Height), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(Path.Combine(AppContext.BaseDirectory, name)); encoder.Save(output);
    }
    private static void CheckSharedSettingsMerge(Action<bool, string> check)
    {
        var baseline = new SavedSettings(Folders: new() { [@"C:\Fixture\A"] = new(View: ContentView.Details) });
        var other = baseline with { Theme = "Dunkel", IndexPaused = true, Folders = new(baseline.Folders!)
            { [@"C:\Fixture\B"] = new(View: ContentView.Large) } };
        var current = baseline with { Folders = new(baseline.Folders!) { [@"C:\Fixture\A"] = new(Sort: SortField.Created) } };
        var merged = SettingsStore.MergeWindow(current, baseline, other);
        check(merged.Theme == "Dunkel" && merged.IndexPaused && merged.Folders!.ContainsKey(@"C:\Fixture\B")
            && merged.Folders[@"C:\Fixture\A"].Sort == SortField.Created,
            "Window saves preserve peer global settings and independent folder preferences");
        var removed = SettingsStore.MergeWindow(baseline with { Folders = [] }, baseline, other);
        check(!removed.Folders!.ContainsKey(@"C:\Fixture\A") && removed.Folders.ContainsKey(@"C:\Fixture\B"),
            "Resetting one folder does not erase preferences added by another window");
    }
}
