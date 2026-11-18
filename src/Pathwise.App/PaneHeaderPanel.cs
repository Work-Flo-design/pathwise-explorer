using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pathwise.App;

// Keep a generous search field; hide it first when the pane becomes too narrow.
public sealed class PaneHeaderPanel : Panel
{
    public static readonly DependencyProperty HiddenCountProperty = DependencyProperty.RegisterAttached("HiddenCount", typeof(int),
        typeof(PaneHeaderPanel), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
    public static readonly DependencyProperty FilterPendingProperty = DependencyProperty.RegisterAttached("FilterPending", typeof(bool),
        typeof(PaneHeaderPanel), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
    public static int GetHiddenCount(DependencyObject value) => (int)value.GetValue(HiddenCountProperty);
    public static void SetHiddenCount(DependencyObject value, int count) => value.SetValue(HiddenCountProperty, count);
    public static bool GetFilterPending(DependencyObject value) => (bool)value.GetValue(FilterPendingProperty);
    public static void SetFilterPending(DependencyObject value, bool pending) => value.SetValue(FilterPendingProperty, pending);

    public double MinimumSearchWidth { get; private set; }
    internal double FullFilterWidth { get; private set; }
    private double searchWidth, filterWidth, rowHeight;
    private TextBlock Title => (TextBlock)Children[0];
    private CheckBox Filter => (CheckBox)Children[Children.Count - 1];
    private Border? Search => Children.Count == 3 ? (Border)Children[1] : null;
    private const double Gap = 8;
    private double TextWidth(string text, Control control) => new FormattedText(text, CultureInfo.CurrentUICulture,
        FlowDirection.LeftToRight, new Typeface(control.FontFamily, control.FontStyle, control.FontWeight, control.FontStretch),
        control.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(this).PixelsPerDip).WidthIncludingTrailingWhitespace;

    internal static string ShortTitle(string text)
    {
        var characters = StringInfo.ParseCombiningCharacters(text);
        return characters.Length <= 20 ? text : text[..characters[19]] + "…";
    }

    protected override Size MeasureOverride(Size available)
    {
        Title.Text = ShortTitle(Title.Text);
        Title.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        string fullLabel, shortLabel;
        if (Filter.IsChecked != true) { fullLabel = "Nur Ordner mit Dateien"; shortLabel = "Mit Dateien"; }
        else if (GetFilterPending(Filter)) { fullLabel = "Ordner werden geprüft …"; shortLabel = "Prüfe …"; }
        else { fullLabel = $"{GetHiddenCount(Filter):N0} Ordner ausgeblendet"; shortLabel = $"{GetHiddenCount(Filter):N0} ausgeblendet"; }
        double full = FullFilterWidth = Math.Ceiling(TextWidth(fullLabel, Filter)) + 26;
        double compact = Math.Ceiling(TextWidth(shortLabel, Filter)) + 26;
        MinimumSearchWidth = Search == null ? 0 : 180;
        double preferred = Search == null ? 0 : 360;
        double desired = Title.DesiredSize.Width + preferred + full + (Search == null ? Gap : Gap * 2);
        double width = double.IsFinite(available.Width) ? Math.Max(0, available.Width) : desired;
        double minimumWithSearch = Title.DesiredSize.Width + MinimumSearchWidth + full + Gap * 2;
        bool showSearch = Search != null && width + .1 >= minimumWithSearch;
        if (Search != null)
        {
            var visibility = showSearch ? Visibility.Visible : Visibility.Collapsed;
            if (Search.Visibility != visibility) Search.Visibility = visibility;
        }
        searchWidth = showSearch ? Math.Clamp(width - Title.DesiredSize.Width - full - Gap * 2, MinimumSearchWidth, preferred) : 0;
        double gaps = showSearch ? Gap * 2 : Gap;
        filterWidth = Title.DesiredSize.Width + searchWidth + full + gaps <= width + .1 ? full : compact;
        string label = filterWidth == full ? fullLabel : shortLabel;
        if (!Equals(Filter.Content, label)) Filter.Content = label;
        Filter.Measure(new Size(filterWidth, double.PositiveInfinity));
        rowHeight = Math.Max(MinHeight, Math.Max(Title.DesiredSize.Height, Filter.DesiredSize.Height));
        if (Search is { Height: var height } && double.IsFinite(height)) rowHeight = Math.Max(rowHeight, height);
        Title.Measure(new Size(Math.Max(0, width - searchWidth - filterWidth - gaps), rowHeight));
        if (showSearch) Search!.Measure(new Size(searchWidth, rowHeight));
        return new Size(Math.Min(width, desired), rowHeight);
    }
    protected override Size ArrangeOverride(Size finalSize)
    {
        double filterX = Math.Max(0, finalSize.Width - filterWidth);
        Filter.Arrange(new Rect(filterX, (finalSize.Height - rowHeight) / 2, filterWidth, rowHeight));
        double edge = filterX;
        if (Search != null)
        {
            if (Search.Visibility == Visibility.Visible)
            {
                edge = Math.Max(0, filterX - Gap - searchWidth);
                Search.Arrange(new Rect(edge, (finalSize.Height - rowHeight) / 2, searchWidth, rowHeight));
            }
            else Search.Arrange(new Rect(0, 0, 0, 0));
        }
        Title.Arrange(new Rect(0, (finalSize.Height - rowHeight) / 2, Math.Max(0, edge - Gap), rowHeight));
        return finalSize;
    }
}
