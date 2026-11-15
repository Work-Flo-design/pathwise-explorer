using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Pathwise.Core;

namespace Pathwise.App;

public sealed class ThumbnailIcon : Image
{
    public static readonly DependencyProperty EntryProperty = DependencyProperty.Register(nameof(Entry), typeof(BrowserEntry), typeof(ThumbnailIcon), new PropertyMetadata(null, Changed));
    public static readonly DependencyProperty LogicalSizeProperty = DependencyProperty.Register(nameof(LogicalSize), typeof(double), typeof(ThumbnailIcon), new PropertyMetadata(48d, Changed));
    public static readonly DependencyProperty ThumbnailsProperty = DependencyProperty.Register(nameof(Thumbnails), typeof(bool), typeof(ThumbnailIcon), new PropertyMetadata(true, Changed));
    public BrowserEntry? Entry { get => (BrowserEntry?)GetValue(EntryProperty); set => SetValue(EntryProperty, value); }
    public double LogicalSize { get => (double)GetValue(LogicalSizeProperty); set => SetValue(LogicalSizeProperty, value); }
    public bool Thumbnails { get => (bool)GetValue(ThumbnailsProperty); set => SetValue(ThumbnailsProperty, value); }
    private CancellationTokenSource? cancellation;
    private int version;
    private bool started;

    public ThumbnailIcon()
    {
        Stretch = Stretch.Uniform;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        Loaded += (_, _) => { LayoutUpdated -= OnLayout; LayoutUpdated += OnLayout; ScheduleCheck(); };
        Unloaded += (_, _) => { LayoutUpdated -= OnLayout; Reset(); };
    }
    private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs e) => ((ThumbnailIcon)sender).Reset();
    private void Reset()
    {
        cancellation?.Cancel();
        cancellation = null;
        version++;
        started = false;
        Source = WindowsIcons.Fallback(Entry?.IsDirectory == true);
        if (IsLoaded) ScheduleCheck();
    }
    private void ScheduleCheck()
    {
        // Recycled visuals may load after the last LayoutUpdated notification.
        // Check again after layout rather than waiting for another user action.
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,
            () => { if (IsLoaded) OnLayout(this, EventArgs.Empty); });
    }
    private void OnLayout(object? sender, EventArgs e)
    {
        if (started || !IsVisible || Entry == null || ActualWidth <= 0) return;
        var list = FindList(this);
        if (list == null || list.ActualHeight <= 0) return;
        var bounds = TransformToAncestor(list).TransformBounds(new Rect(RenderSize));
        if (!bounds.IntersectsWith(new Rect(list.RenderSize))) return;
        started = true;
        var request = ++version;
        var entry = Entry;
        int size = (int)Math.Ceiling(LogicalSize * VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var useThumb = Thumbnails;
        cancellation = new CancellationTokenSource();
        _ = LoadAsync(entry, size, useThumb, request, cancellation);
    }
    private async Task LoadAsync(BrowserEntry entry, int size, bool thumbnails, int request, CancellationTokenSource owner)
    {
        try
        {
            var icon = await WindowsIcons.GetAsync(entry, size);
            if (request != version || owner.IsCancellationRequested) return;
            if (icon != null) Source = icon;
            if (entry.IsDirectory || !thumbnails) return;
            for (int attempt = 0; attempt < (thumbnails ? 4 : 1); attempt++)
            {
                var image = await WindowsThumbnails.GetAsync(entry, size, thumbnails, owner.Token);
                if (request != version || owner.IsCancellationRequested) return;
                if (image != null) { Source = image; return; }
                if (!thumbnails || entry.IsDirectory) break;
                await Task.Delay(400 * (attempt + 1), owner.Token);
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(cancellation, owner)) cancellation = null;
            owner.Dispose();
        }
    }
    private static ListView? FindList(DependencyObject child)
    {
        for (DependencyObject? current = child; current != null; current = VisualTreeHelper.GetParent(current))
            if (current is ListView list) return list;
        return null;
    }
}
