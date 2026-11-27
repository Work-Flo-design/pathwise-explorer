using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private static IEnumerable<T> VisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match) yield return match;
            foreach (var nested in VisualChildren<T>(child)) yield return nested;
        }
    }
    private async Task RunLayoutChecksAsync(string fixture, Action<bool, string> check)
    {
        var oldOrder = sourceOrder;
        var group = new TreeViewItem { Header = "Test drives" };
        var drive = new TreeViewItem { Header = "Test drive", Tag = fixture };
        group.Items.Add(drive);
        var cloud = new TreeViewItem { Header = "Test cloud" };
        AddSource(group, "test:drives"); AddSource(cloud, "test:cloud");
        string? location = history.Current;
        suppressTreeSelection = true;
        try { drive.IsSelected = true; } finally { suppressTreeSelection = false; }
        check(ReorderSource(group, cloud, true) && Locations.Items.IndexOf(group) > Locations.Items.IndexOf(cloud) && history.Current == location && group.Items.Contains(drive) && ReferenceEquals(Locations.SelectedItem, drive), "Source reorder moves the complete group while preserving selection without navigation or file changes");
        check(!ReorderSource(drive, cloud, false), "Individual drive/child cannot be reordered");
        check(SourceFromData(new DataObject(DataFormats.FileDrop, new[] { fixture })) == null && DropDestination(Locations, drive) == null, "Left navigation rejects incoming filesystem drops");
        check(SourceFromData(new DataObject(SourceFormat, "foreign\ntest:drives")) == null, "Foreign source-order drag tickets are rejected");
        var ticket = new DataObject(SourceFormat, sourceDragSession + "\ntest:drives");
        check(ReferenceEquals(SourceFromData(ticket), group) && sourceOrder.Contains("test:drives"), "Own source-order ticket resolves and order is ready for persistence");
        Locations.Items.Remove(group); Locations.Items.Remove(cloud);
        sourceKeys.Remove(group); sourceKeys.Remove(cloud); sourceOrder = oldOrder;

        var view = (GridView)Contents.View;
        var widths = view.Columns.Select(c => c.Width).ToArray();
        foreach (var column in view.Columns) column.Width = 35;
        Contents.UpdateLayout();
        var row = Contents.ItemContainerGenerator.ContainerFromIndex(0) as ListViewItem;
        check(row != null && Math.Abs(row.ActualWidth - (view.Columns.Sum(c => c.ActualWidth) + 2)) < 1 && row.ActualWidth < Contents.ActualWidth, "Right row hitbox ends at the last column when the viewport is wider");
        var header = VisualChildren<GridViewColumnHeader>(Contents).First(h => ReferenceEquals(h.Column, view.Columns[0]));
        header.ApplyTemplate();
        var gripper = header.Template.FindName("PART_HeaderGripper", header) as Thumb;
        check(gripper != null && !CanStartFileDrag(gripper) && !CanStartFileDrag(header), "Column grippers and headers cannot start a file drag");
        double before = view.Columns[0].ActualWidth;
        gripper!.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        gripper.RaiseEvent(new DragDeltaEventArgs(40, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        gripper.RaiseEvent(new DragCompletedEventArgs(40, 0, false) { RoutedEvent = Thumb.DragCompletedEvent });
        Contents.UpdateLayout();
        check(view.Columns[0].ActualWidth > before + 20 && Math.Abs(ListMetrics.GetColumnsWidth(Contents) - (view.Columns.Sum(c => c.ActualWidth) + 2)) < 1, "Native manual column resize works and updates row width");
        view.Columns[0].Width = double.NaN;
        Contents.UpdateLayout();
        check(view.Columns[0].ActualWidth > 0 && Math.Abs(ListMetrics.GetColumnsWidth(Contents) - (view.Columns.Sum(c => c.ActualWidth) + 2)) < 1, "Auto-fit sizing still updates the right-row boundary");
        for (int index = 0; index < widths.Length; index++) view.Columns[index].Width = widths[index];

        double left = LeftWidth.ActualWidth, middle = MiddleWidth.ActualWidth, right = RightWidth.ActualWidth;
        void DragSplitter(GridSplitter splitter, double delta)
        {
            splitter.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
            splitter.RaiseEvent(new DragDeltaEventArgs(delta, 0) { RoutedEvent = Thumb.DragDeltaEvent });
            splitter.RaiseEvent(new DragCompletedEventArgs(delta, 0, false) { RoutedEvent = Thumb.DragCompletedEvent });
            PaneGrid.UpdateLayout();
        }
        DragSplitter(RightSplitter, 10000);
        check(RightWidth.ActualWidth >= RightWidth.MinWidth - 1 && LeftWidth.ActualWidth + MiddleWidth.ActualWidth + RightWidth.ActualWidth + 12 <= PaneGrid.ActualWidth + 1, "Splitter cannot push the right minimum beyond the window");
        DragSplitter(LeftSplitter, -10000);
        check(LeftWidth.ActualWidth >= LeftWidth.MinWidth - 1 && MiddleWidth.ActualWidth >= MiddleWidth.MinWidth - 1, "Splitter preserves the left and middle minimum widths");
        LeftWidth.Width = new GridLength(left, GridUnitType.Star); MiddleWidth.Width = new GridLength(middle, GridUnitType.Star); RightWidth.Width = new GridLength(right, GridUnitType.Star);
        PaneGrid.UpdateLayout();
        check(row!.Padding.Top <= 3 && ((Style)Application.Current.Resources[typeof(TreeViewItem)]).Setters.OfType<Setter>().Any(s => s.Property == Control.PaddingProperty && s.Value is Thickness { Top: 3 }), "Lists and tree use compact vertical padding");
        var icon = await WindowsIcons.NavigationAsync(fixture, null);
        check(icon != null && icon.IsFrozen, "Navigation obtains a real Windows folder icon");
    }
}
