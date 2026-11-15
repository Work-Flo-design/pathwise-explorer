using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Pathwise.App;

// WPF has no virtualizing wrap panel. Keep the standard ListView/selection/drag
// controls and realize only the visible tile rows plus a small buffer.
public sealed class VirtualizingIconPanel : VirtualizingPanel, IScrollInfo
{
    public double TileWidth { get; set; } = 128;
    public double TileHeight { get; set; } = 152;
    private double offset;
    private int columns = 1;
    public int Columns => columns;
    public int RealizedCount => InternalChildren.Count;
    public ScrollViewer? ScrollOwner { get; set; }
    public bool CanHorizontallyScroll { get; set; }
    public bool CanVerticallyScroll { get; set; }
    public double ExtentWidth { get; private set; }
    public double ExtentHeight { get; private set; }
    public double ViewportWidth { get; private set; }
    public double ViewportHeight { get; private set; }
    public double HorizontalOffset => 0;
    public double VerticalOffset => offset;

    protected override Size MeasureOverride(Size available)
    {
        _ = InternalChildren; // Initialize WPF generator binding before GenerateNext.
        var owner = ItemsControl.GetItemsOwner(this);
        if (owner == null) return new();
        ViewportWidth = double.IsFinite(available.Width) ? available.Width : Math.Max(TileWidth, owner.ActualWidth);
        ViewportHeight = double.IsFinite(available.Height) ? available.Height : Math.Max(TileHeight, owner.ActualHeight);
        columns = Math.Max(1, (int)(ViewportWidth / TileWidth));
        ExtentWidth = ViewportWidth;
        ExtentHeight = Math.Ceiling(owner.Items.Count / (double)columns) * TileHeight;
        offset = Math.Clamp(offset, 0, Math.Max(0, ExtentHeight - ViewportHeight));
        ScrollOwner?.InvalidateScrollInfo();
        int first = Math.Max(0, ((int)(offset / TileHeight) - 1) * columns);
        int end = Math.Min(owner.Items.Count, ((int)Math.Ceiling((offset + ViewportHeight) / TileHeight) + 1) * columns);
        var generator = ItemContainerGenerator;
        var start = generator.GeneratorPositionFromIndex(first);
        int visualIndex = start.Offset == 0 ? start.Index : start.Index + 1;
        using (generator.StartAt(start, GeneratorDirection.Forward, true))
        {
            for (int index = first; index < end; index++, visualIndex++)
            {
                var child = (UIElement)generator.GenerateNext(out bool fresh);
                // A generated container may be recycled but no longer attached.
                // Realization and visual attachment must both be checked.
                if (fresh || VisualTreeHelper.GetParent(child) != this)
                {
                    if (visualIndex >= InternalChildren.Count) AddInternalChild(child);
                    else InsertInternalChild(visualIndex, child);
                    generator.PrepareItemContainer(child);
                }
                child.Measure(new Size(TileWidth, TileHeight));
            }
        }
        for (int i = InternalChildren.Count - 1; i >= 0; i--)
        {
            var position = new GeneratorPosition(i, 0);
            int item = generator.IndexFromGeneratorPosition(position);
            if (item >= first && item < end) continue;
            if (generator is IRecyclingItemContainerGenerator recycle) recycle.Recycle(position, 1);
            else generator.Remove(position, 1);
            RemoveInternalChildRange(i, 1);
        }
        return new Size(ViewportWidth, ViewportHeight);
    }

    protected override Size ArrangeOverride(Size final)
    {
        for (int i = 0; i < InternalChildren.Count; i++)
        {
            int index = ItemContainerGenerator.IndexFromGeneratorPosition(new GeneratorPosition(i, 0));
            InternalChildren[i].Arrange(new Rect((index % columns) * TileWidth, (index / columns) * TileHeight - offset, TileWidth, TileHeight));
        }
        return final;
    }

    protected override void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Remove:
            case NotifyCollectionChangedAction.Replace:
                if (args.ItemUICount > 0) RemoveInternalChildRange(args.Position.Index, args.ItemUICount);
                break;
            case NotifyCollectionChangedAction.Move:
                if (args.ItemUICount > 0) RemoveInternalChildRange(args.OldPosition.Index, args.ItemUICount);
                break;
            case NotifyCollectionChangedAction.Reset:
                if (InternalChildren.Count > 0) RemoveInternalChildRange(0, InternalChildren.Count);
                break;
        }
        InvalidateMeasure();
    }

    protected override void BringIndexIntoView(int index)
    {
        double top = (index / Math.Max(1, columns)) * TileHeight;
        if (top < offset) SetVerticalOffset(top);
        else if (top + TileHeight > offset + ViewportHeight) SetVerticalOffset(top + TileHeight - ViewportHeight);
    }
    public Rect MakeVisible(Visual visual, Rect rectangle)
    {
        _ = InternalChildren; // Initialize WPF generator binding before GenerateNext.
        var owner = ItemsControl.GetItemsOwner(this);
        if (owner != null && ItemsControl.ContainerFromElement(owner, visual) is DependencyObject child)
        {
            int index = owner.ItemContainerGenerator.IndexFromContainer(child);
            if (index >= 0) BringIndexIntoView(index);
        }
        return rectangle;
    }
    public void SetVerticalOffset(double value)
    {
        double next = Math.Clamp(value, 0, Math.Max(0, ExtentHeight - ViewportHeight));
        if (Math.Abs(next - offset) < 0.01) return;
        offset = next;
        ScrollOwner?.InvalidateScrollInfo();
        InvalidateMeasure();
    }
    public void SetHorizontalOffset(double value) { }
    public void LineUp() => SetVerticalOffset(offset - TileHeight);
    public void LineDown() => SetVerticalOffset(offset + TileHeight);
    public void PageUp() => SetVerticalOffset(offset - ViewportHeight);
    public void PageDown() => SetVerticalOffset(offset + ViewportHeight);
    public void MouseWheelUp() => SetVerticalOffset(offset - TileHeight * 3);
    public void MouseWheelDown() => SetVerticalOffset(offset + TileHeight * 3);
    public void LineLeft() { }
    public void LineRight() { }
    public void PageLeft() { }
    public void PageRight() { }
    public void MouseWheelLeft() { }
    public void MouseWheelRight() { }
}
