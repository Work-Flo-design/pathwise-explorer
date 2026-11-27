using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private bool VisibleRowsAttached(VirtualizingIconPanel panel)
    {
        int first = (int)(panel.VerticalOffset / panel.TileHeight) * panel.Columns;
        int end = Math.Min(Contents.Items.Count,
            (int)Math.Ceiling((panel.VerticalOffset + panel.ViewportHeight) / panel.TileHeight) * panel.Columns);
        for (int i = first; i < end; i++)
        {
            if (Contents.ItemContainerGenerator.ContainerFromIndex(i) is not ListViewItem row
                || VisualTreeHelper.GetParent(row) != panel || !row.IsVisible
                || row.RenderSize.Width <= 0 || row.DataContext != Contents.Items[i]) return false;
        }
        return true;
    }

    private async Task RunLargeFolderScrollChecksAsync(string photo, Action<bool, string> check)
    {
        var missing = new BrowserEntry("uncreated.log", System.IO.Path.Combine(System.IO.Path.GetDirectoryName(photo)!, "uncreated.log"), false, 0, null);
        var mediumIcon = await WindowsIcons.GetAsync(missing, 48);
        var largeIcon = await WindowsIcons.GetAsync(missing, 256);
        check(mediumIcon is BitmapSource { IsFrozen: true, PixelWidth: >= 48 }, "Windows supplies a native 48-pixel file-type icon without opening an original");
        check(largeIcon is BitmapSource { IsFrozen: true, PixelWidth: >= 256 }, "Windows supplies a native 256-pixel file-type icon instead of stretching 16 pixels");
        var folderIcon = await WindowsIcons.GetAsync(new("folder", System.IO.Path.GetDirectoryName(photo)!, true, null, null), 256);
        check(folderIcon is BitmapSource { IsFrozen: true, PixelWidth: >= 256 }, "Windows supplies a native high-resolution folder icon");
        check(!System.IO.File.Exists(missing.FullPath) && !ReferenceEquals(mediumIcon, largeIcon),
            "Icon cache separates resolutions and never creates or reads the requested document");

        rightEntries = [missing];
        ViewPicker.SelectedIndex = (int)ContentView.ExtraLarge;
        ApplySort();
        Contents.UpdateLayout();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        await Task.Delay(500);
        check(VisualChildren<ThumbnailIcon>(Contents).Any(i => i.Entry == missing && i.Source is BitmapSource { PixelWidth: >= 256 }),
            "A file without a thumbnail displays the high-resolution Windows icon in extra-large view");

        // Reuse only our generated photo; no real user or cloud contents are accessed.
        rightEntries = Enumerable.Range(0, 8000).Select(i =>
            new BrowserEntry($"photo-{i:D5}.png", photo, false, 1, null)).ToArray();
        ApplySort();
        foreach (var view in new[] { ContentView.Small, ContentView.Medium, ContentView.Large, ContentView.ExtraLarge })
        {
            ViewPicker.SelectedIndex = (int)view;
            Contents.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var panel = VisualChildren<VirtualizingIconPanel>(Contents).Single();
            var scroll = VisualChildren<ScrollViewer>(Contents).First();
            scroll.ScrollToTop();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(ReferenceEquals(panel.ScrollOwner, scroll) && scroll.ScrollableHeight > 0,
                $"Large-folder scrollbar owns the virtual panel: {view}");

            await Task.Delay(1500); // Initial thumbnails have finished before scrolling.
            scroll.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120)
                { RoutedEvent = Mouse.MouseWheelEvent, Source = scroll });
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Contents.UpdateLayout();
            int index = (int)Math.Ceiling(panel.VerticalOffset / panel.TileHeight) * panel.Columns;
            check(panel.VerticalOffset > 0 && Contents.ItemContainerGenerator.ContainerFromIndex(index) is ListViewItem,
                $"Mouse wheel realizes new rows in an 8000-photo folder: {view}");

            for (int step = 0; step < 40; step++)
            {
                scroll.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120)
                    { RoutedEvent = Mouse.MouseWheelEvent, Source = scroll });
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            }
            check(VisibleRowsAttached(panel), $"Repeated mouse-wheel scrolling keeps every visible row attached: {view}");
            scroll.PageDown();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(VisibleRowsAttached(panel), $"Page scrolling keeps all visible rows attached: {view}");

            scroll.ScrollToVerticalOffset(panel.ExtentHeight / 2);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Contents.UpdateLayout();
            index = (int)Math.Ceiling(panel.VerticalOffset / panel.TileHeight) * panel.Columns;
            check(index > 1000 && Contents.ItemContainerGenerator.ContainerFromIndex(index) is ListViewItem && panel.RealizedCount < 150,
                $"Scrollbar jump realizes middle rows with bounded memory: {view}");

            var container = (ListViewItem)Contents.ItemContainerGenerator.ContainerFromIndex(index)!;
            var bounds = container.TransformToAncestor(Contents).TransformBounds(new Rect(container.RenderSize));
            var icon = VisualChildren<ThumbnailIcon>(container).FirstOrDefault();
            await Task.Delay(1500);
            check(bounds.IntersectsWith(new Rect(Contents.RenderSize)) && container.IsVisible && container.RenderSize.Width > 0
                    && icon is { IsLoaded: true, Source: not null } && icon.Entry?.Name == $"photo-{index:D5}.png"
                    && (view == ContentView.Small || icon.Source is BitmapSource { PixelWidth: > 16 }),
                $"Recycled middle row is visible and bound to its new photo: {view}; bounds={bounds}; icon={icon?.Entry?.Name}; expected={index}; loaded={icon?.IsLoaded}; source={icon?.Source?.GetType().Name}; pixels={(icon?.Source as BitmapSource)?.PixelWidth}");

            scroll.ScrollToEnd();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Contents.UpdateLayout();
            check(Contents.ItemContainerGenerator.ContainerFromIndex(7999) is ListViewItem && panel.RealizedCount < 150,
                $"Scrollbar reaches the last photo: {view}");
            scroll.ScrollToTop();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Contents.UpdateLayout();
            check(Contents.ItemContainerGenerator.ContainerFromIndex(0) is ListViewItem,
                $"Scrollbar returns to the first photo: {view}");
        }
    }
}
