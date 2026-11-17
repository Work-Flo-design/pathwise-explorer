using System.Windows;
using Pathwise.Core;

namespace Pathwise.App;
public partial class SettingsWindow : Window
{
    internal SettingsWindow(ContentView view, SortField sort, bool descending, string theme, bool hidden, bool system, double tooltipOpacity = 0.75, int tooltipDelayMilliseconds = 500)
    {
        InitializeComponent();
        MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 32);
        DefaultView.ItemsSource = MainWindow.ViewLabels;
        DefaultSort.ItemsSource = new[] { "Name", "Dateityp", "Grösse", "Erstellt", "Geändert" };
        DefaultTheme.ItemsSource = new[] { "System übernehmen", "Hell", "Dunkel", "Kontrastreich" };
        DefaultView.SelectedIndex = (int)view;
        DefaultSort.SelectedIndex = (int)sort;
        DefaultDescending.IsChecked = descending;
        DefaultTheme.SelectedItem = theme;
        HiddenFiles.IsChecked = hidden;
        SystemFiles.IsChecked = system;
        TooltipDelaySlider.Value = tooltipDelayMilliseconds is >= 0 and <= 5000 ? tooltipDelayMilliseconds : 500;
        TooltipOpacitySlider.Value = double.IsFinite(tooltipOpacity) && tooltipOpacity >= 0 && tooltipOpacity <= 1 ? tooltipOpacity : 0.75;
    }
    internal ContentView ViewChoice => (ContentView)DefaultView.SelectedIndex;
    internal SortField SortChoice => (SortField)DefaultSort.SelectedIndex;
    internal bool DescendingChoice => DefaultDescending.IsChecked == true;
    internal string ThemeChoice => (string)DefaultTheme.SelectedItem;
    internal bool HiddenChoice => HiddenFiles.IsChecked == true;
    internal bool SystemChoice => SystemFiles.IsChecked == true;
    internal double TooltipOpacityChoice => TooltipOpacitySlider.Value;
    internal int TooltipDelayChoice => (int)TooltipDelaySlider.Value;
    private void ResetDelay_Click(object sender, RoutedEventArgs e) => TooltipDelaySlider.Value = 500;
    private void ResetOpacity_Click(object sender, RoutedEventArgs e) => TooltipOpacitySlider.Value = 0.75;
    private void Apply_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
