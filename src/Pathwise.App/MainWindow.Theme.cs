using System.Windows;
using System.Windows.Media;
namespace Pathwise.App;
public partial class MainWindow
{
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
        Set("TextBrush", contrast ? SystemColors.WindowTextBrush : Read("TextFillColorPrimaryBrush", SystemColors.WindowTextBrush));
        Set("MutedBrush", contrast ? SystemColors.WindowTextBrush : Read("TextFillColorSecondaryBrush", SystemColors.GrayTextBrush));
        Set("LineBrush", contrast ? SystemColors.WindowTextBrush : Read("CardStrokeColorDefaultBrush", SystemColors.ControlDarkBrush));
        Set("AccentBrush", contrast ? SystemColors.HighlightBrush : Read("AccentFillColorDefaultBrush", SystemColors.HighlightBrush));
        Set("SelectionBrush", contrast ? SystemColors.HighlightBrush : Read("AccentFillColorDefaultBrush", SystemColors.HighlightBrush));
        Set("SelectionTextBrush", contrast ? SystemColors.HighlightTextBrush : Read("TextOnAccentFillColorPrimaryBrush", SystemColors.HighlightTextBrush));
        Set("HoverBrush", contrast ? SystemColors.ControlBrush : Read("SubtleFillColorSecondaryBrush", SystemColors.ControlLightBrush));
    }
    private void SystemMetrics_Changed(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!closing) Dispatcher.BeginInvoke(() => { if (!closing) ApplyTheme(); });
    }
}
