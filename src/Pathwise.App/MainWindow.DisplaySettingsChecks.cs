using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class MainWindow
{
    private async Task RunDisplaySettingsChecksAsync(string fixture, Action<bool, string> check)
    {
        var saved = CaptureSettings();
        string file = Path.Combine(fixture, "display-settings.json");
        try
        {
            check(new SavedSettings().TooltipOpacity == .75, "New installations default to 75 percent tooltip opacity");
            File.WriteAllText(file, """{"Width":1360,"Height":840,"Theme":"Dunkel"}""");
            check(SettingsStore.Read(file).TooltipOpacity == .75, "Old settings without opacity migrate to 75 percent");
            ApplySavedSettings(new(Theme: "Dunkel", TooltipOpacity: .95));
            ApplyTheme();
            var brush = (SolidColorBrush)Application.Current.Resources["InformationBackgroundBrush"];
            check(brush.Color.A == 255 && brush.Opacity == .95 && brush.IsFrozen,
                "Tooltip opacity is absolute rather than multiplied by the translucent theme surface");
            var tip = new EntryInfoTip(new("sample.txt", Path.Combine(fixture, "sample.txt"), false, 1, null));
            check(tip.Opacity == 1 && ReferenceEquals(tip.Background, brush)
                && ReferenceEquals(tip.Foreground, Application.Current.Resources["TextBrush"]),
                "Only the tooltip background receives the chosen opacity; text keeps the theme brush");
            var plain = new ToolTip();
            PointerToolTips.Attach(plain);
            check(ReferenceEquals(plain.Background, brush) && plain.Opacity == 1,
                "Ordinary and manual tooltips use the same background opacity");

            ApplySavedSettings(new(Theme: "System übernehmen", TooltipOpacity: .75));
            ApplyTheme();
#pragma warning disable WPF0001
            check(ThemeMode == System.Windows.ThemeMode.System && Application.Current.ThemeMode == System.Windows.ThemeMode.System,
                "System profile continues to delegate appearance to Windows");
#pragma warning restore WPF0001
            check(((SolidColorBrush)Application.Current.Resources["InformationBackgroundBrush"]).Opacity == .75,
                "System profile allows the independent tooltip opacity override");
            var dialog = new SettingsWindow(defaultView, defaultSort, defaultDescending, theme, false, false, tooltipOpacity) { Owner = this };
            try
            {
                dialog.Show();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                check(dialog.SettingsTabs.Items.OfType<TabItem>().Select(t => (string)t.Header)
                    .SequenceEqual(new[] { "Allgemein", "Darstellung" }), "Settings offer General followed by Appearance");
                dialog.SettingsTabs.SelectedIndex = 1;
                dialog.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                check(dialog.TooltipOpacityChoice == .75 && dialog.DefaultTheme.Items.Count == 4,
                    "Appearance exposes 75 percent and the existing four profiles");
                dialog.TooltipOpacitySlider.Value = .42;
                check(Math.Abs(dialog.TooltipOpacityChoice - .42) < .0001, "Opacity slider accepts a custom percentage");
                var reset = VisualChildren<Button>(dialog).Single(b => (b.Content as string) == "Auf 75 % zurücksetzen");
                reset.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                check(dialog.TooltipOpacityChoice == .75, "Reset button restores 75 percent");

                // Render our own settings client area as a local QA artifact.
                var content = (FrameworkElement)dialog.Content;
                var size = content.RenderSize;
                var drawing = new DrawingVisual();
                using (var dc = drawing.RenderOpen())
                {
                    dc.DrawRectangle((Brush)Application.Current.Resources["CanvasBrush"], null, new Rect(size));
                    dc.DrawRectangle(new VisualBrush(content), null, new Rect(size));
                }
                var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width), (int)Math.Ceiling(size.Height), 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(drawing);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var output = File.Create(Path.Combine(AppContext.BaseDirectory, "settings-darstellung-check.png"));
                encoder.Save(output);
                check(size.Width > 300 && size.Height > 200 && dialog.ActualHeight <= dialog.MaxHeight + 1,
                    "Appearance tab renders within the available settings window");
            }
            finally { dialog.Close(); }
            check(tooltipOpacity == .75, "Changing the dialog does not modify applied settings before confirmation");

            tooltipOpacity = .92;
            SettingsStore.Write(file, CaptureSettings());
            ApplySavedSettings(SettingsStore.Read(file));
            check(tooltipOpacity == .92, "Custom tooltip opacity survives settings-file round trip");
            ApplySavedSettings(new(TooltipOpacity: double.NaN));
            check(tooltipOpacity == .75, "Invalid stored opacity falls back to 75 percent");
            check(InformationBackground(Brushes.White, 0).Opacity == 0
                && InformationBackground(Brushes.Black, 1).Opacity == 1,
                "Transparent and fully opaque endpoints are supported");
        }
        finally { ApplySavedSettings(saved); ApplyFolderPreferences(); }
    }
}