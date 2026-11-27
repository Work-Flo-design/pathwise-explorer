using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private int viewWheelDelta;
    private ScrollViewer? detailsScroll;
    private ScrollViewer? headerScroll;

    private void Contents_ViewWheel(object sender, MouseWheelEventArgs e)
    {
        if (ChangeViewWithWheel(e.Delta, Keyboard.Modifiers)) e.Handled = true;
    }

    private bool ChangeViewWithWheel(int delta, ModifierKeys modifiers)
    {
        if ((modifiers & ModifierKeys.Control) == 0) { viewWheelDelta = 0; return false; }
        if (fileOperationBusy || IsLoadingView) return true;
        if (Math.Sign(delta) != Math.Sign(viewWheelDelta)) viewWheelDelta = 0;
        viewWheelDelta += delta;
        int steps = viewWheelDelta / Mouse.MouseWheelDeltaForOneLine;
        viewWheelDelta %= Mouse.MouseWheelDeltaForOneLine;
        if (steps != 0)
            ViewPicker.SelectedIndex = Math.Clamp((int)contentView - steps, 0, ViewLabels.Length - 1);
        return true; // Also at the limits: Ctrl+wheel must not scroll the folder.
    }

    private void RefreshDetailsScrolling()
    {
        ScrollViewer? scroll = null, header = null;
        if (contentView == ContentView.Details)
        {
            var presenter = VisualChildren<GridViewHeaderRowPresenter>(Contents).FirstOrDefault();
            if (presenter != null)
            {
                header = ClosestContainer<ScrollViewer>(VisualTreeHelper.GetParent(presenter));
                scroll = header == null ? null : ClosestContainer<ScrollViewer>(VisualTreeHelper.GetParent(header));
            }
        }
        if (!ReferenceEquals(scroll, detailsScroll))
        {
            if (detailsScroll != null) detailsScroll.ScrollChanged -= Details_ScrollChanged;
            detailsScroll = scroll;
            if (detailsScroll != null) detailsScroll.ScrollChanged += Details_ScrollChanged;
        }
        headerScroll = header;
        if (scroll == null || header == null || scroll.ActualWidth <= 0) return;
        var vertical = scroll.Template.FindName("PART_VerticalScrollBar", scroll) as ScrollBar;
        double available = Math.Max(0, scroll.ActualWidth - scroll.Padding.Left - scroll.Padding.Right
            - (vertical?.Visibility == Visibility.Visible ? vertical.ActualWidth : 0));
        double columns = ListMetrics.GetColumnsWidth(Contents);
        if (available <= 0 || !double.IsFinite(columns)) return;
        var visibility = columns > available + .5 ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        if (scroll.HorizontalScrollBarVisibility != visibility)
        {
            scroll.HorizontalScrollBarVisibility = visibility;
            if (visibility == ScrollBarVisibility.Disabled) scroll.ScrollToHorizontalOffset(0);
        }
        // Keep the header's horizontal viewport equal to the rows', including
        // the space reserved for a vertical scrollbar.
        if (double.IsNaN(header.Width) || Math.Abs(header.Width - available) > .5)
        {
            header.Width = available;
            header.HorizontalAlignment = HorizontalAlignment.Left;
        }
        SyncDetailsHeader();
    }

    private void Details_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, detailsScroll)) SyncDetailsHeader();
    }

    private void SyncDetailsHeader()
    {
        if (detailsScroll != null && headerScroll != null
            && Math.Abs(headerScroll.HorizontalOffset - detailsScroll.HorizontalOffset) > .1)
            headerScroll.ScrollToHorizontalOffset(detailsScroll.HorizontalOffset);
    }
}
