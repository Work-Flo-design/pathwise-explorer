using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Pathwise.Core;

namespace Pathwise.App;
public partial class SettingsWindow : Window
{
    private bool numbersReady, syncingNumbers;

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
        TooltipDelaySlider.Value = tooltipDelayMilliseconds < 0 ? 500 : Math.Min(3000, tooltipDelayMilliseconds);
        TooltipOpacitySlider.Value = double.IsFinite(tooltipOpacity) && tooltipOpacity >= 0 && tooltipOpacity <= 1 ? tooltipOpacity : 0.75;
        numbersReady = true;
        SyncNumericText();
    }
    internal ContentView ViewChoice => (ContentView)DefaultView.SelectedIndex;
    internal SortField SortChoice => (SortField)DefaultSort.SelectedIndex;
    internal bool DescendingChoice => DefaultDescending.IsChecked == true;
    internal string ThemeChoice => (string)DefaultTheme.SelectedItem;
    internal bool HiddenChoice => HiddenFiles.IsChecked == true;
    internal bool SystemChoice => SystemFiles.IsChecked == true;
    internal double TooltipOpacityChoice => TooltipOpacitySlider.Value;
    internal int TooltipDelayChoice => (int)TooltipDelaySlider.Value;

    private static bool TryNumber(TextBox input, int maximum, out int value) =>
        int.TryParse(input.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value) && value >= 0 && value <= maximum;

    private bool ReadNumericInputs()
    {
        bool opacityValid = TryNumber(TooltipOpacityInput, 100, out int opacity);
        bool delayValid = TryNumber(TooltipDelayInput, 3000, out int delay);
        syncingNumbers = true;
        try
        {
            if (opacityValid) TooltipOpacitySlider.Value = opacity / 100d;
            if (delayValid) TooltipDelaySlider.Value = delay;
        }
        finally { syncingNumbers = false; }
        bool valid = opacityValid && delayValid;
        ApplyButton.IsEnabled = valid;
        TooltipInputError.Text = !opacityValid ? "Bitte für die Deckkraft eine ganze Zahl von 0 bis 100 eingeben."
            : !delayValid ? "Bitte für die Wartezeit eine ganze Zahl von 0 bis 3000 eingeben." : "";
        TooltipInputError.Visibility = valid ? Visibility.Collapsed : Visibility.Visible;
        return valid;
    }

    private void SyncNumericText()
    {
        syncingNumbers = true;
        try
        {
            TooltipOpacityInput.Text = Math.Round(TooltipOpacitySlider.Value * 100).ToString(CultureInfo.CurrentCulture);
            TooltipDelayInput.Text = ((int)TooltipDelaySlider.Value).ToString(CultureInfo.CurrentCulture);
        }
        finally { syncingNumbers = false; }
        ReadNumericInputs();
    }

    private void TooltipNumbers_Changed(object sender, TextChangedEventArgs e)
    {
        if (numbersReady && !syncingNumbers) ReadNumericInputs();
    }
    private void TooltipSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (numbersReady && !syncingNumbers) SyncNumericText();
    }
    private void TooltipNumber_LostFocus(object sender, RoutedEventArgs e)
    {
        if (numbersReady && ReadNumericInputs()) SyncNumericText();
    }
    private void ResetDelay_Click(object sender, RoutedEventArgs e)
    {
        TooltipDelaySlider.Value = 500;
        SyncNumericText();
    }
    private void ResetOpacity_Click(object sender, RoutedEventArgs e)
    {
        TooltipOpacitySlider.Value = 0.75;
        SyncNumericText();
    }
    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (ReadNumericInputs()) DialogResult = true;
    }
}
