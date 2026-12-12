using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Pathwise.Core;

namespace Pathwise.App;
public partial class SettingsWindow : Window
{
    private bool numbersReady, syncingNumbers;
    private UpdateCoordinator? updates;

    internal UpdateMode UpdateModeChoice => AutoUpdateMode.SelectedIndex < 0 ? UpdateMode.Off : (UpdateMode)AutoUpdateMode.SelectedIndex;

    internal void ConfigureUpdateUi(UpdateCoordinator? coordinator, UpdateMode mode)
    {
        updates = coordinator;
        AutoUpdateMode.SelectedIndex = (int)mode;
        if (updates != null)
        {
            updates.Changed += RefreshUpdateUi;
            Closed += (_, _) => updates.Changed -= RefreshUpdateUi;
        }
        RefreshUpdateUi();
    }

    private void RefreshUpdateUi()
    {
        UpdateVersion.Text = "Installierte Version: " + InfoWindow.ProgramVersion;
        UpdateStatus.Text = updates?.Status ?? "Updateprüfung im Testmodus deaktiviert.";
        UpdateAction.IsEnabled = updates != null && !updates.Busy;
        SetUpdateAction(updates?.Phase ?? UpdatePhase.Idle, updates?.RequiresElevation == true);
    }

    internal void SetUpdateAction(UpdatePhase phase, bool requiresElevation)
    {
        UpdateActionLabel.Text = phase switch
        {
            UpdatePhase.Found or UpdatePhase.Downloading => "Jetzt herunterladen",
            UpdatePhase.Ready => "Jetzt aktualisieren",
            _ => "Jetzt suchen"
        };
        bool showShield = phase == UpdatePhase.Ready && requiresElevation;
        UpdateShield.Source = showShield ? WindowsIcons.ElevationShield : null;
        UpdateShield.Visibility = UpdateShield.Source != null ? Visibility.Visible : Visibility.Collapsed;
        UpdateActionGlyph.Visibility = UpdateShield.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        UpdateActionGlyph.Text = phase switch
        {
            UpdatePhase.Found or UpdatePhase.Downloading => ActionIcon.Download,
            UpdatePhase.Ready => ActionIcon.Refresh,
            _ => ActionIcon.Search
        };
        System.Windows.Automation.AutomationProperties.SetHelpText(UpdateAction,
            showShield ? "Windows fragt nach Administratorrechten." : "");
    }

    private async void UpdateAction_Click(object sender, RoutedEventArgs e)
    {
        if (updates != null) await updates.ManualActionAsync();
    }

    internal SettingsWindow(ContentView view, SortField sort, bool descending, string theme, bool hidden, bool system, double tooltipOpacity = 0.75, int tooltipDelayMilliseconds = 500, int indexLimitMb = 1024, bool indexPaused = false, bool backgroundIndex = true, bool autoStart = false)
    {
        InitializeComponent();
        MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 32);
        DefaultView.ItemsSource = ExplorerPane.ViewLabels;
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
        IndexLimitInput.Text = ((indexLimitMb >= 16 ? indexLimitMb : 1024) / 1024d).ToString("0.####", CultureInfo.CurrentCulture);
        IndexPause.IsChecked = indexPaused;
        BackgroundIndexChoice.IsChecked = backgroundIndex;
        AutoStartChoiceBox.IsChecked = autoStart;
        numbersReady = true;
        SyncNumericText();
    }
    internal bool BackgroundChoice => BackgroundIndexChoice.IsChecked == true;
    internal bool AutoStartChoice => BackgroundChoice && AutoStartChoiceBox.IsChecked == true;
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
        bool cacheValid = TryCacheSize(out int cacheLimit);
        if (cacheValid)
        {
            syncingIndex = true;
            try { IndexSizeSlider.Value = Math.Clamp(Math.Round(cacheLimit / 512d) / 2, .5, 5); }
            finally { syncingIndex = false; }
        }
        IndexInputError.Text = cacheValid ? "" : "Bitte eine gültige Größe in GB eingeben (mindestens 0,016 GB).";
        IndexInputError.Visibility = cacheValid ? Visibility.Collapsed : Visibility.Visible;
        bool valid = opacityValid && delayValid && cacheValid && !indexActionBusy && !applyingSettings;
        ApplyButton.IsEnabled = OkButton.IsEnabled = valid;
        TooltipInputError.Text = !opacityValid ? "Bitte für die Deckkraft eine ganze Zahl von 0 bis 100 eingeben."
            : !delayValid ? "Bitte für die Verweildauer eine ganze Zahl von 0 bis 3000 eingeben." : "";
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


    private bool syncingIndex;
    private bool TryCacheSize(out int megabytes)
    {
        megabytes = 1024;
        string text = IndexLimitInput.Text.Trim().Replace(',', '.');
        if (!double.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out double gb)
            || !double.IsFinite(gb) || gb * 1024 < 16 || gb * 1024 > int.MaxValue) return false;
        megabytes = (int)Math.Round(gb * 1024, MidpointRounding.AwayFromZero);
        return true;
    }
    private void IndexSize_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!numbersReady || syncingIndex) return;
        IndexLimitInput.Text = IndexSizeSlider.Value.ToString("0.0", CultureInfo.CurrentCulture);
    }

    private Func<IndexStatistics>? indexStatistics;
    private Func<bool, Task>? resetIndex;
    private readonly System.Windows.Threading.DispatcherTimer indexStatsTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    internal int IndexLimitChoice => TryCacheSize(out int value) ? value : 1024;
    internal bool IndexPausedChoice => IndexPause.IsChecked == true;
    internal void ConfigureIndexUi(Func<IndexStatistics> statistics, Func<bool, Task> reset)
    {
        indexStatistics = statistics; resetIndex = reset;
        indexStatsTimer.Tick += async (_, _) => await UpdateIndexStatsAsync();
        Loaded += async (_, _) => { indexStatsTimer.Start(); await UpdateIndexStatsAsync(); };
        Closed += (_, _) => indexStatsTimer.Stop();
    }
    private sealed record IndexSourceRow(string Name, string Path, string Symbol, string Status, bool Complete)
    {
        internal static IndexSourceRow From(IndexSourceStatus source)
        {
            var (symbol, status) = source.State switch
            {
                IndexSourceState.Indexing => ("⏳", "Indexierung läuft"),
                IndexSourceState.Ready => ("✓", "Index erstellt"),
                IndexSourceState.Updating => ("↻", "Wird aktualisiert"),
                IndexSourceState.Stale => ("!", "Index veraltet"),
                IndexSourceState.Unavailable => ("⊘", "Nicht erreichbar"),
                IndexSourceState.Paused => ("Ⅱ", "Pausiert"),
                _ => ("○", "Indexierung ausstehend")
            };
            return new(source.Name, source.Path, symbol, status, source.State == IndexSourceState.Ready);
        }
    }
    private IndexSourceRow[] sourceRows = [];
    private async Task UpdateIndexStatsAsync()
    {
        if (indexStatistics == null) return;
        var value = await Task.Run(indexStatistics);
        if (!IsVisible) return;
        var rows = (value.Sources ?? []).Select(IndexSourceRow.From).ToArray();
        if (!sourceRows.SequenceEqual(rows)) IndexSourceList.ItemsSource = sourceRows = rows;
        IndexUsage.Text = $"Aktueller Cache: {(value.DiskBytes ?? value.Bytes) / (1024d * 1024 * 1024):N3} GB · aktives Limit: {value.LimitBytes / (1024d * 1024 * 1024):N3} GB\nIm Index: {value.Directories:N0} Ordner · {value.Files:N0} Dateien"
            + (value.CountsPending ? " · Zählung läuft …" : "");
        IndexState.Text = (value.Paused ? "Pausiert" : !value.InitialComplete
            ? value.Working ? "Erster Durchlauf …" : "Bereit zur Erfassung"
            : value.Working ? "Wird aktualisiert …" : "Bereit")
            + $"\n{value.Processed:N0} Verzeichnisabgleiche"
            + (value.Unavailable > 0 ? $" · {value.Unavailable:N0} nicht erreichbar oder geschützt" : "")
            + (App.CurrentApp.IndexHost?.DiscoveryError == null ? "" : "\nQuellenprüfung ausstehend")
            + (value.Error == null ? "" : value.Error.StartsWith("Änderungsüberwachung", StringComparison.Ordinal) ? "\nAbgleich läuft …" : "\n" + value.Error);
        IndexState.ToolTip = value.CurrentPath;
    }
    private bool indexActionBusy;
    private async Task ResetIndexFromDialogAsync(bool rebuild)
    {
        if (resetIndex == null || indexActionBusy) return;
        indexActionBusy = true;
        IndexClearButton.IsEnabled = IndexRebuildButton.IsEnabled = false;
        ReadNumericInputs();
        IndexPause.IsChecked = !rebuild;
        try { await resetIndex(rebuild); }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { IndexState.Text = ex.Message; }
        finally
        {
            indexActionBusy = false;
            IndexClearButton.IsEnabled = IndexRebuildButton.IsEnabled = true;
            ReadNumericInputs();
        }
        await UpdateIndexStatsAsync();
    }
    private async void IndexClear_Click(object sender, RoutedEventArgs e) => await ResetIndexFromDialogAsync(false);
    private async void IndexRebuild_Click(object sender, RoutedEventArgs e) => await ResetIndexFromDialogAsync(true);

    internal Func<SettingsWindow, Task>? ApplySettingsAsync { get; set; }
    private bool applyingSettings;
    private async Task ApplyValuesAsync(bool close)
    {
        if (applyingSettings || !ReadNumericInputs()) return;
        applyingSettings = true;
        SettingsTabs.IsEnabled = false;
        SettingsActionError.Visibility = Visibility.Collapsed;
        ReadNumericInputs();
        try
        {
            if (ApplySettingsAsync != null) await ApplySettingsAsync(this);
            await UpdateIndexStatsAsync();
            if (close && IsVisible) DialogResult = true;
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            SettingsActionError.Text = "Einstellungen konnten nicht gespeichert werden: " + ex.Message;
            SettingsActionError.Visibility = Visibility.Visible;
        }
        finally
        {
            applyingSettings = false;
            SettingsTabs.IsEnabled = true;
            ReadNumericInputs();
        }
    }
    private async void Apply_Click(object sender, RoutedEventArgs e) => await ApplyValuesAsync(false);
    private async void Ok_Click(object sender, RoutedEventArgs e) => await ApplyValuesAsync(true);

}
