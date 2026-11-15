using System.Windows;
using Pathwise.Core;

namespace Pathwise.App;
public partial class SettingsWindow : Window
{
    internal SettingsWindow(ContentView view, SortField sort, bool descending, string theme, bool hidden, bool system)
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
    }
    internal ContentView ViewChoice => (ContentView)DefaultView.SelectedIndex;
    internal SortField SortChoice => (SortField)DefaultSort.SelectedIndex;
    internal bool DescendingChoice => DefaultDescending.IsChecked == true;
    internal string ThemeChoice => (string)DefaultTheme.SelectedItem;
    internal bool HiddenChoice => HiddenFiles.IsChecked == true;
    internal bool SystemChoice => SystemFiles.IsChecked == true;
    private void Apply_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
