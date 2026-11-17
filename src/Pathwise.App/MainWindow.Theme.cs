using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace Pathwise.App;
public partial class MainWindow
{
    private void CompactHelpHeader_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item) return;
        // Remove only the native top-level header's decorative spacing.
        // Keep the original menu template and popup behavior.
        item.ApplyTemplate();
        if (item.Template.FindName("Border", item) is Border border) border.Margin = new Thickness(0);
        if (item.Template.FindName("HeaderPresenter", item) is ContentPresenter presenter
            && VisualTreeHelper.GetParent(presenter) is Grid grid) grid.Margin = new Thickness(0);
    }

    private void ApplyTheme()
    {
        bool contrast = theme == "Kontrastreich" || (theme == "System übernehmen" && SystemParameters.HighContrast);
#pragma warning disable WPF0001 // Documented .NET 10 Fluent API.
        var mode = contrast ? System.Windows.ThemeMode.None : theme == "Hell" ? System.Windows.ThemeMode.Light : theme == "Dunkel" ? System.Windows.ThemeMode.Dark : System.Windows.ThemeMode.System;
        if (Application.Current.ThemeMode != mode) Application.Current.ThemeMode = mode;
        if (ThemeMode != mode) ThemeMode = mode;
#pragma warning restore WPF0001
        Brush Read(string key, Brush fallback) => TryFindResource(key) as Brush ?? fallback;
        void Set(string key, Brush brush) => Application.Current.Resources[key] = brush;
        Set("CanvasBrush", contrast ? SystemColors.WindowBrush : Read("ApplicationBackgroundBrush", SystemColors.WindowBrush));
        Set("SurfaceBrush", contrast ? SystemColors.WindowBrush : Read("LayerFillColorDefaultBrush", Read("ApplicationBackgroundBrush", SystemColors.WindowBrush)));
        Set("InformationBackgroundBrush", InformationBackground((Brush)Application.Current.Resources["SurfaceBrush"], tooltipOpacity));
        Set("TextBrush", contrast ? SystemColors.WindowTextBrush : Read("TextFillColorPrimaryBrush", SystemColors.WindowTextBrush));
        Set("MutedBrush", contrast ? SystemColors.WindowTextBrush : Read("TextFillColorSecondaryBrush", SystemColors.GrayTextBrush));
        Set("LineBrush", contrast ? SystemColors.WindowTextBrush : Read("CardStrokeColorDefaultBrush", SystemColors.ControlDarkBrush));
        Set("AccentBrush", contrast ? SystemColors.HighlightBrush : Read("AccentFillColorDefaultBrush", SystemColors.HighlightBrush));
        Set("SelectionBrush", contrast ? SystemColors.HighlightBrush : Read("AccentFillColorDefaultBrush", SystemColors.HighlightBrush));
        Set("SelectionTextBrush", contrast ? SystemColors.HighlightTextBrush : Read("TextOnAccentFillColorPrimaryBrush", SystemColors.HighlightTextBrush));
        Set("HoverBrush", contrast ? SystemColors.ControlBrush : Read("SubtleFillColorSecondaryBrush", SystemColors.ControlLightBrush));
        Set("HeaderInteractionTextBrush", contrast ? SystemColors.HighlightTextBrush : Brushes.Black);
    }
    internal static SolidColorBrush InformationBackground(Brush surface, double opacity)
    {
        var color = surface is SolidColorBrush solid ? solid.Color : SystemColors.WindowColor;
        color.A = 255; // User value is absolute opacity, not multiplied by the theme's alpha.
        var brush = new SolidColorBrush(color) { Opacity = opacity };
        brush.Freeze();
        return brush;
    }

    private void SystemMetrics_Changed(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!closing) Dispatcher.BeginInvoke(() => { if (!closing) ApplyTheme(); });
    }
}
