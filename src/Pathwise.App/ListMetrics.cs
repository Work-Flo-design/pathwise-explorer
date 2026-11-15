using System.Windows;

namespace Pathwise.App;

public static class ListMetrics
{
    public static readonly DependencyProperty ColumnsWidthProperty = DependencyProperty.RegisterAttached("ColumnsWidth", typeof(double), typeof(ListMetrics), new FrameworkPropertyMetadata(double.NaN));
    public static double GetColumnsWidth(DependencyObject item) => (double)item.GetValue(ColumnsWidthProperty);
    public static void SetColumnsWidth(DependencyObject item, double value) => item.SetValue(ColumnsWidthProperty, value);
}

public static class NavigationVisual
{
    public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached("Icon", typeof(System.Windows.Media.ImageSource), typeof(NavigationVisual));
    public static System.Windows.Media.ImageSource? GetIcon(DependencyObject item) => item.GetValue(IconProperty) as System.Windows.Media.ImageSource;
    public static void SetIcon(DependencyObject item, System.Windows.Media.ImageSource? value) => item.SetValue(IconProperty, value);
}
