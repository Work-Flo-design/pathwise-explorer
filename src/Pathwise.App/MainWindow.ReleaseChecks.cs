using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Pathwise.Core;

namespace Pathwise.App;

public partial class MainWindow
{
    private async Task RunReleaseChecksAsync(string fixture, Action<bool, string> check)
    {
        var darkItem = ThemePicker.Items.OfType<ComboBoxItem>().Single(x => (string)x.Content == "Dunkel");
        var lightItem = ThemePicker.Items.OfType<ComboBoxItem>().Single(x => (string)x.Content == "Hell");
        ThemePicker.SelectedItem = lightItem;
        var light = ((SolidColorBrush)Application.Current.Resources["CanvasBrush"]).Color;
        ThemePicker.SelectedItem = darkItem;
        var dark = ((SolidColorBrush)Application.Current.Resources["CanvasBrush"]).Color;
        check(dark.R + dark.G + dark.B < light.R + light.G + light.B, "Windows Fluent resources switch to genuinely dark surfaces");
#pragma warning disable WPF0001
        check(ThemeMode == System.Windows.ThemeMode.Dark, "Window frame uses the explicit Windows dark theme");
#pragma warning restore WPF0001
        SystemMetrics_Changed(null, new System.ComponentModel.PropertyChangedEventArgs("HighContrast"));
        await Dispatcher.InvokeAsync(() => { });
        check(theme == "Dunkel", "System notifications preserve an explicit theme override");
        ThemePicker.SelectedIndex = 0;
#pragma warning disable WPF0001
        check(ThemeMode == System.Windows.ThemeMode.System, "System mode delegates light/dark changes to Windows");
#pragma warning restore WPF0001
        check(FontFamily.Source == SystemFonts.MessageFontFamily.Source && Math.Abs(FontSize - SystemFonts.MessageFontSize) < 0.01, "Window uses system font family and size");

        await NavigateAsync(fixture);
        var oldFolders = Folders.ItemsSource;
        var oldContents = Contents.ItemsSource;
        var oldTitle = RightTitle.Text;
        using var gate = new ManualResetEventSlim();
        var reader = viewReader;
        try
        {
            viewReader = (path, token) => { gate.Wait(token); return DirectoryReader.Read(path, token); };
            var loading = NavigateAsync(Path.Combine(fixture, "Alpha"));
            await Task.Delay(80);
            check(Folders.IsEnabled && Contents.IsEnabled && ReferenceEquals(oldFolders, Folders.ItemsSource) && ReferenceEquals(oldContents, Contents.ItemsSource) && RightTitle.Text == oldTitle && IsLoadingView, "Navigation preserves old themed rows without disabled-state flashing while loading");
            gate.Set();
            await loading;
        }
        finally { gate.Set(); viewReader = reader; }
        await NavigateAsync(fixture);
        oldContents = Contents.ItemsSource;
        using var previewGate = new ManualResetEventSlim();
        try
        {
            viewReader = (path, token) => { previewGate.Wait(token); return DirectoryReader.Read(path, token); };
            var loading = LoadRightAsync(Folders.Items.OfType<BrowserEntry>().Single(e => e.Name == "Alpha"));
            await Task.Delay(80);
            check(Contents.IsEnabled && ReferenceEquals(oldContents, Contents.ItemsSource), "Right preview retains its old rows and background during loading");
            previewGate.Set();
            await loading;
        }
        finally { previewGate.Set(); viewReader = reader; }

        var roots = new[]
        {
            new CloudRoot(@"C:\Cloud\Company", "::company", "company.dll,1"),
            new CloudRoot(@"C:\Cloud\Company\Site", "::site", "site.dll,2")
        };
        check(CloudRegistration.Match(@"C:\Cloud\Company\Site\Documents", roots)?.ShellName == "::site", "SharePoint chooses the most specific registered cloud namespace");
        check(CloudRegistration.Match(@"C:\Cloud\CompanyBackup", roots) == null, "Cloud matching respects path boundaries");

        await NavigateAsync(fixture);
        var entry = Contents.Items.OfType<BrowserEntry>().First(e => !e.IsDirectory);
        Contents.SelectedItem = entry;
        var blankClick = new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, Environment.TickCount, System.Windows.Input.MouseButton.Left) { RoutedEvent = System.Windows.Input.Mouse.PreviewMouseDownEvent, Source = Contents };
        Contents.RaiseEvent(blankClick);
        check(Contents.SelectedItems.Count == 0 && history.Current == fixture && !Summary.Text.Contains("ausgewählt"), "Clearing right selection keeps the folder and restores status totals");
        check(ScrollViewer.GetHorizontalScrollBarVisibility(Locations) == ScrollBarVisibility.Disabled, "Left horizontal scrolling is disabled");
        var sample = CreateNode(new string('W', 180), fixture);
        Locations.Items.Insert(0, sample);
        Locations.UpdateLayout();
        sample.ApplyTemplate();
        var label = sample.Template.FindName("SourceLabel", sample) as TextBlock;
        check(label != null && label.TextTrimming == TextTrimming.CharacterEllipsis && label.ActualWidth > 0 && label.ActualWidth <= Locations.ActualWidth - 43 && new FormattedText((string)sample.Header, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(label.FontFamily, label.FontStyle, label.FontWeight, label.FontStretch), label.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(label).PixelsPerDip).Width > label.ActualWidth, $"Long source names use constrained ellipsis labels (label={label != null}, trimming={label?.TextTrimming}, actual={label?.ActualWidth}, desired={label?.DesiredSize.Width}, tree={Locations.ActualWidth})");
        Locations.Items.Remove(sample);
        check(Icon != null, "Approved logo is embedded as the window icon");
        using var logo = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/PathWise-Explorer-256.png"))?.Stream;
        check(logo != null && logo.Length > 0, "Approved unlettered logo is embedded as a UI resource");
    }
}
