using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Pathwise.Core;

namespace Pathwise.App;

public partial class MainWindow
{
    private ContentView? appliedView;
    private GridView detailsView = null!;
    private Style detailsRowStyle = null!;
    private ItemsPanelTemplate detailsPanel = null!;

    private void InitializeViews()
    {
        Contents.PreviewMouseWheel += Contents_ViewWheel;
        Contents.LayoutUpdated += (_, _) => RefreshDetailsScrolling();
        detailsView = (GridView)Contents.View;
        detailsView.ColumnHeaderContainerStyle = (Style)Application.Current.Resources[typeof(GridViewColumnHeader)];
        detailsRowStyle = Contents.ItemContainerStyle;
        detailsPanel = Contents.ItemsPanel;
        applyingPreferences = true;
        try
        {
            ViewPicker.ItemsSource = ViewLabels;
            ViewPicker.SelectedIndex = (int)contentView;
            ApplyContentView();
        }
        finally { applyingPreferences = false; }
    }

    private void ApplyContentView()
    {
        if (detailsView == null || appliedView == contentView) return;
        appliedView = contentView;
        var selected = Contents.SelectedItems.OfType<BrowserEntry>().ToArray();
        if (contentView == ContentView.Details)
        {
            Contents.ItemTemplate = null;
            Contents.ItemsPanel = detailsPanel;
            Contents.ItemContainerStyle = detailsRowStyle;
            Contents.View = detailsView;
            ScrollViewer.SetHorizontalScrollBarVisibility(Contents, ScrollBarVisibility.Auto);
        }
        else
        {
            var (image, width, height) = contentView switch
            {
                ContentView.ExtraLarge => (256d, 280d, 316d),
                ContentView.Large => (96d, 128d, 152d),
                ContentView.Medium => (48d, 104d, 104d),
                _ => (16d, 210d, 28d)
            };
            Contents.View = null;
            var row = new Style(typeof(ListViewItem), (Style)Application.Current.Resources[typeof(ListViewItem)]);
            row.Setters.Add(new Setter(FrameworkElement.WidthProperty, width - 4));
            row.Setters.Add(new Setter(FrameworkElement.HeightProperty, height - 4));
            row.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(2)));
            row.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(4)));
            row.Setters.Add(new Setter(FrameworkElement.ToolTipProperty, new Binding(".") { Converter = EntryInfoTipConverter.Instance }));
            row.Setters.Add(new Setter(ToolTipService.InitialShowDelayProperty, 500));
            row.Setters.Add(new Setter(ToolTipService.ShowDurationProperty, 30000));
            Contents.ItemContainerStyle = row;
            var panel = new FrameworkElementFactory(typeof(VirtualizingIconPanel));
            panel.SetValue(VirtualizingPanel.IsVirtualizingProperty, true);
            panel.SetValue(VirtualizingPanel.VirtualizationModeProperty, VirtualizationMode.Recycling);
            // CLR panel properties are set by the public attached dimensions.
            panel.SetValue(IconDimensions.WidthProperty, width);
            panel.SetValue(IconDimensions.HeightProperty, height);
            Contents.ItemsPanel = new ItemsPanelTemplate(panel);
            Contents.ItemTemplate = IconTemplate(image, contentView == ContentView.Small);
            ScrollViewer.SetHorizontalScrollBarVisibility(Contents, ScrollBarVisibility.Disabled);
        }
        ScrollViewer.SetCanContentScroll(Contents, true);
        foreach (var entry in selected.Where(Contents.Items.Contains))
            if (!Contents.SelectedItems.Contains(entry)) Contents.SelectedItems.Add(entry);
    }

    private static DataTemplate IconTemplate(double imageSize, bool small)
    {
        var stack = new FrameworkElementFactory(typeof(StackPanel));
        stack.SetValue(StackPanel.OrientationProperty, small ? Orientation.Horizontal : Orientation.Vertical);
        stack.SetValue(FrameworkElement.HorizontalAlignmentProperty, small ? HorizontalAlignment.Left : HorizontalAlignment.Center);
        var icon = new FrameworkElementFactory(typeof(ThumbnailIcon));
        icon.SetBinding(ThumbnailIcon.EntryProperty, new Binding("."));
        icon.SetValue(ThumbnailIcon.LogicalSizeProperty, imageSize);
        icon.SetValue(ThumbnailIcon.ThumbnailsProperty, !small);
        icon.SetValue(FrameworkElement.WidthProperty, imageSize);
        icon.SetValue(FrameworkElement.HeightProperty, imageSize);
        icon.SetValue(FrameworkElement.MarginProperty, small ? new Thickness(0, 0, 7, 0) : new Thickness(0, 0, 0, 6));
        stack.AppendChild(icon);
        var name = new FrameworkElementFactory(typeof(TextBlock));
        name.SetBinding(TextBlock.TextProperty, new Binding(nameof(BrowserEntry.Name)));
        name.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
        name.SetValue(TextBlock.TextWrappingProperty, small ? TextWrapping.NoWrap : TextWrapping.Wrap);
        name.SetValue(TextBlock.TextAlignmentProperty, small ? TextAlignment.Left : TextAlignment.Center);
        name.SetValue(FrameworkElement.WidthProperty, small ? 175d : imageSize == 256 ? 264d : imageSize == 96 ? 112d : 88d);
        name.SetValue(FrameworkElement.MaxHeightProperty, small ? 22d : 40d);
        stack.AppendChild(name);
        return new DataTemplate { VisualTree = stack };
    }
}

public static class IconDimensions
{
    public static readonly DependencyProperty WidthProperty = DependencyProperty.RegisterAttached("Width", typeof(double), typeof(IconDimensions), new PropertyMetadata(128d, Changed));
    public static readonly DependencyProperty HeightProperty = DependencyProperty.RegisterAttached("Height", typeof(double), typeof(IconDimensions), new PropertyMetadata(152d, Changed));
    public static double GetWidth(DependencyObject d) => (double)d.GetValue(WidthProperty);
    public static void SetWidth(DependencyObject d, double value) => d.SetValue(WidthProperty, value);
    public static double GetHeight(DependencyObject d) => (double)d.GetValue(HeightProperty);
    public static void SetHeight(DependencyObject d, double value) => d.SetValue(HeightProperty, value);
    private static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not VirtualizingIconPanel panel) return;
        panel.TileWidth = GetWidth(d);
        panel.TileHeight = GetHeight(d);
        panel.InvalidateMeasure();
    }
}
