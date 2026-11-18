using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pathwise.App;

// Shrink search (12 to 10 characters), then shorten the filter label, then trim the title.
public sealed class PaneHeaderPanel : Panel
{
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

    protected override Size MeasureOverride(Size available)
    {
        Title.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var input = Search?.Child is Grid grid ? grid.Children.OfType<TextBox>().Single() : null;
        MinimumSearchWidth = input == null ? 0 : Math.Ceiling(TextWidth("0000000000", input)) + 28;
        double preferred = input == null ? 0 : Math.Ceiling(TextWidth("000000000000", input)) + 28;
        double full = FullFilterWidth = Math.Ceiling(TextWidth("Nur Ordner mit Dateien", Filter)) + 26;
        double compact = Math.Ceiling(TextWidth("Mit Dateien", Filter)) + 26;
        double gaps = input == null ? Gap : Gap * 2;
        double desired = Title.DesiredSize.Width + preferred + full + gaps;
        double width = double.IsFinite(available.Width) ? Math.Max(0, available.Width) : desired;
        searchWidth = input == null ? 0 : Math.Max(MinimumSearchWidth, preferred - Math.Max(0, desired - width));
        filterWidth = Title.DesiredSize.Width + searchWidth + full + gaps <= width + .1 ? full : compact;
        string label = filterWidth == full ? "Nur Ordner mit Dateien" : "Mit Dateien";
        if (!Equals(Filter.Content, label)) Filter.Content = label;
        Filter.Measure(new Size(filterWidth, double.PositiveInfinity));
        rowHeight = Math.Max(Title.DesiredSize.Height, Filter.DesiredSize.Height);
        if (input != null) rowHeight = Math.Max(rowHeight, input.FontSize + 6);
        Title.Measure(new Size(Math.Max(0, width - searchWidth - filterWidth - gaps), rowHeight));
        Search?.Measure(new Size(searchWidth, rowHeight));
        return new Size(Math.Min(width, desired), rowHeight);
    }
    protected override Size ArrangeOverride(Size finalSize)
    {
        double filterX = Math.Max(0, finalSize.Width - filterWidth);
        Filter.Arrange(new Rect(filterX, (finalSize.Height - rowHeight) / 2, filterWidth, rowHeight));
        double edge = filterX;
        if (Search != null)
        {
            edge = Math.Max(0, filterX - Gap - searchWidth);
            Search.Arrange(new Rect(edge, (finalSize.Height - rowHeight) / 2, searchWidth, rowHeight));
        }
        Title.Arrange(new Rect(0, (finalSize.Height - rowHeight) / 2, Math.Max(0, edge - Gap), rowHeight));
        return finalSize;
    }
}
