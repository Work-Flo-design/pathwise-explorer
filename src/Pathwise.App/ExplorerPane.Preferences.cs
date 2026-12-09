using System.IO;
using System.Windows;
using System.Windows.Controls;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    internal static readonly string[] ViewLabels = ["Extra große Symbole", "Große Symbole", "Mittelgroße Symbole", "Kleine Symbole", "Details"];
    private ContentView contentView = ContentView.Details;
    private ContentView defaultView = ContentView.Details;
    private SortField defaultSort = SortField.Name;
    private bool defaultDescending;
    private readonly Dictionary<string, FolderPreferences> folderPreferences = new(StringComparer.OrdinalIgnoreCase);
    private bool applyingPreferences;
    private int visibilityVersion;
    private double tooltipOpacity = 0.75;
    private int tooltipDelayMilliseconds = 500;
    private bool showHidden;
    private bool showSystem;
    private bool backgroundIndex = true, autoStart;
    private UpdateMode updateMode;
    private SettingsWindow? activeSettings;
    private SavedSettings settingsBaseline = new();
    private WindowState lastWindowState = WindowState.Normal;
    private string PreferenceKey => rightPath == null ? "@favorites" : Path.TrimEndingDirectorySeparator(Path.GetFullPath(rightPath));

    private void LoadSettings()
    {
        bool test = Environment.GetCommandLineArgs().Any(a => a is "--self-test" or "--smoke-test" or "--preview");
        var value = !isPrimary ? Host.Primary.CaptureSettings() : test ? new SavedSettings() : SettingsStore.Read(settingsPath);
        if (isPrimary) Host.LastSplitPath = value.LastSplitPath;
        ApplySavedSettings(value);
        settingsBaseline = CaptureSettings();
    }

    private void ApplySavedSettings(SavedSettings value)
    {
        if (isPrimary && double.IsFinite(value.Width) && double.IsFinite(value.Height))
        {
            Host.Width = Math.Clamp(value.Width, Host.MinWidth, 4000);
            Host.Height = Math.Clamp(value.Height, Host.MinHeight, 2400);
        }
        if (double.IsFinite(value.LeftPane) && double.IsFinite(value.MiddlePane) && double.IsFinite(value.RightPane) && value.LeftPane > 0 && value.MiddlePane > 0 && value.RightPane > 0)
        {
            LeftWidth.Width = new GridLength(value.LeftPane, GridUnitType.Star);
            MiddleWidth.Width = new GridLength(value.MiddlePane, GridUnitType.Star);
            RightWidth.Width = new GridLength(value.RightPane, GridUnitType.Star);
        }
        else
        {
            LeftWidth.Width = new GridLength(1, GridUnitType.Star);
            MiddleWidth.Width = new GridLength(1, GridUnitType.Star);
            RightWidth.Width = new GridLength(2, GridUnitType.Star);
        }
        tooltipOpacity = double.IsFinite(value.TooltipOpacity) && value.TooltipOpacity >= 0 && value.TooltipOpacity <= 1 ? value.TooltipOpacity : 0.75;
        SetTooltipDelay(value.TooltipDelayMilliseconds);
        indexLimitMb = value.IndexLimitMb >= 16 ? value.IndexLimitMb : 1024;
        indexPaused = value.IndexPaused;
        backgroundIndex = value.BackgroundIndex;
        autoStart = value.AutoStart && backgroundIndex;
        updateMode = value.EffectiveUpdateMode;
        sourceOrder = value.SourceOrder ?? [];
        theme = new[] { "System übernehmen", "Hell", "Dunkel", "Kontrastreich" }.Contains(value.Theme) ? value.Theme : "System übernehmen";
        defaultSort = Enum.IsDefined(value.Sort) ? value.Sort : SortField.Name;
        defaultDescending = value.Descending;
        defaultView = Enum.IsDefined(value.View) ? value.View : ContentView.Details;
        sortField = defaultSort; sortDescending = defaultDescending; contentView = defaultView;
        folderPreferences.Clear();
        foreach (var pair in value.Folders ?? [])
            if ((pair.Key == "@favorites" || Path.IsPathFullyQualified(pair.Key)) && pair.Value != null)
                folderPreferences[pair.Key == "@favorites" ? pair.Key : Path.TrimEndingDirectorySeparator(Path.GetFullPath(pair.Key))] = pair.Value;
        showHidden = showSystem = false; // Never restore session visibility from disk.
        if (isPrimary && value.Maximized) Host.WindowState = WindowState.Maximized;
        if (ready) ApplyTheme();
    }

    private SavedSettings CaptureSettings()
    {
        var bounds = Host.WindowState == WindowState.Normal ? new Rect(Host.Left, Host.Top, Host.ActualWidth, Host.ActualHeight) : Host.RestoreBounds;
        var layout = isPrimary ? this : Host.Primary;
        return new(bounds.Width, bounds.Height,
            layout.LeftWidth.ActualWidth > 0 ? layout.LeftWidth.ActualWidth : layout.LeftWidth.Width.Value,
            layout.MiddleWidth.ActualWidth > 0 ? layout.MiddleWidth.ActualWidth : layout.MiddleWidth.Width.Value,
            theme, Host.WindowState == WindowState.Maximized || (Host.WindowState == WindowState.Minimized && layout.lastWindowState == WindowState.Maximized),
            defaultSort, defaultDescending, sourceOrder,
            layout.RightWidth.ActualWidth > 0 ? layout.RightWidth.ActualWidth : layout.RightWidth.Width.Value,
            defaultView, new(folderPreferences, StringComparer.OrdinalIgnoreCase), TooltipOpacity: tooltipOpacity, TooltipDelayMilliseconds: tooltipDelayMilliseconds, IndexLimitMb: indexLimitMb, IndexPaused: indexPaused, BackgroundIndex: backgroundIndex, AutoStart: autoStart, LastSplitPath: Host.LastSplitPath,
            AutomaticUpdateMode: updateMode);
    }

    private void SetTooltipDelay(int milliseconds)
    {
        milliseconds = milliseconds < 0 ? 500 : Math.Min(3000, milliseconds);
        if (tooltipDelayMilliseconds != milliseconds) CancelFolderHover();
        tooltipDelayMilliseconds = milliseconds;
        Application.Current.Resources["TooltipDelayMilliseconds"] = milliseconds;
    }

    internal bool SaveSettings()
    {
        if (Environment.GetCommandLineArgs().Any(a => a is "--self-test" or "--smoke-test" or "--preview")) return true;
        try
        {
            var saved = SettingsStore.MergeWindow(CaptureSettings(), settingsBaseline, SettingsStore.Read(settingsPath));
            SettingsStore.Write(settingsPath, saved);
            App.CurrentApp.PublishSettings(saved);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { Status.Text = "Einstellungen konnten nicht gespeichert werden: " + ex.Message; return false; }
    }

    internal void AcceptSharedSettings(SavedSettings saved)
    {
        bool themeChanged = theme != saved.Theme;
        settingsBaseline = saved;
        defaultView = saved.View; defaultSort = saved.Sort; defaultDescending = saved.Descending;
        theme = saved.Theme; tooltipOpacity = saved.TooltipOpacity; SetTooltipDelay(saved.TooltipDelayMilliseconds);
        indexLimitMb = saved.IndexLimitMb; indexPaused = saved.IndexPaused;
        backgroundIndex = saved.BackgroundIndex; autoStart = saved.AutoStart;
        updateMode = saved.EffectiveUpdateMode;
        var nextSourceOrder = saved.SourceOrder ?? [];
        bool orderChanged = !sourceOrder.SequenceEqual(nextSourceOrder, StringComparer.OrdinalIgnoreCase);
        sourceOrder = nextSourceOrder;
        if (orderChanged) ApplySourceOrder();
        folderPreferences.Clear();
        foreach (var pair in saved.Folders ?? []) folderPreferences[pair.Key] = pair.Value;
        if (activeSettings != null) activeSettings.IndexPause.IsChecked = indexPaused;
        if (themeChanged && ready && !closing) ApplyTheme();
    }

    private void ApplyFolderPreferences()
    {
        applyingPreferences = true;
        try
        {
            folderPreferences.TryGetValue(PreferenceKey, out var own);
            sortField = own?.Sort is SortField sort && Enum.IsDefined(sort) ? sort : defaultSort;
            sortDescending = own?.Descending ?? defaultDescending;
            contentView = own?.View is ContentView view && Enum.IsDefined(view) ? view : defaultView;
            SortPicker.SelectedIndex = (int)sortField;
            SortDirection.Content = sortDescending ? "↓ Absteigend" : "↑ Aufsteigend";
            ViewPicker.SelectedIndex = (int)contentView;
            ApplyContentView();
        }
        finally { applyingPreferences = false; }
    }

    private void RememberFolderSort()
    {
        if (!ready || applyingPreferences) return;
        folderPreferences.TryGetValue(PreferenceKey, out var old);
        folderPreferences[PreferenceKey] = (old ?? new()) with { Sort = sortField, Descending = sortDescending };
        SaveSettings();
    }

    private void View_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (ViewPicker.SelectedIndex < 0 || applyingPreferences) return;
        contentView = (ContentView)ViewPicker.SelectedIndex;
        ApplyContentView();
        if (ready)
        {
            folderPreferences.TryGetValue(PreferenceKey, out var old);
            folderPreferences[PreferenceKey] = (old ?? new()) with { View = contentView };
            SaveSettings();
        }
    }

    private void ResetFolder_Click(object sender, RoutedEventArgs e)
    {
        folderPreferences.Remove(PreferenceKey);
        ApplyFolderPreferences();
        ApplySort();
        SaveSettings();
        Status.Text = "Für diesen Ordner gelten wieder die globalen Vorgaben.";
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        if (Application.Current is not App app || closing) return;
        if (app.SharedSettingsDialog is { } sharedDialog) { sharedDialog.Activate(); return; }
        if (activeSettings != null) { activeSettings.Activate(); return; }
        var dialog = new SettingsWindow(defaultView, defaultSort, defaultDescending, theme, showHidden, showSystem, tooltipOpacity, tooltipDelayMilliseconds, indexLimitMb, indexPaused, backgroundIndex, autoStart) { Owner = Host };
        dialog.ConfigureIndexUi(() => EnsureSearchIndex().Statistics, ResetSearchIndexAsync);
        dialog.ConfigureUpdateUi(app.Updates, updateMode);
        dialog.ApplySettingsAsync = ApplyDialogSettingsAsync;
        activeSettings = dialog;
        app.SharedSettingsDialog = dialog;
        try { dialog.ShowDialog(); }
        finally { activeSettings = null; if (ReferenceEquals(app.SharedSettingsDialog, dialog)) app.SharedSettingsDialog = null; }
    }

    internal void OpenSettingsFromBackground() => Settings_Click(this, new RoutedEventArgs());
    internal async Task SetIndexPauseFromBackgroundAsync(bool paused)
    {
        bool previous = indexPaused;
        indexPaused = paused;
        if (!SaveSettings()) { indexPaused = previous; throw new IOException(Status.Text); }
        if (App.CurrentApp.IndexHost is { } shared) await Task.Run(() => shared.Configure(indexLimitMb, paused));
        if (activeSettings != null) activeSettings.IndexPause.IsChecked = paused;
    }

    private async Task ApplyDialogSettingsAsync(SettingsWindow dialog)
    {
        int requestedLimit = dialog.IndexLimitChoice;
        bool requestedPause = dialog.IndexPausedChoice;
        await Task.Run(() =>
        {
            if (!IsSearchTest && App.CurrentApp.IndexHost is { } shared) shared.Configure(requestedLimit, requestedPause);
            else EnsureSearchIndex().Configure(requestedLimit * 1024L * 1024, requestedPause);
        });
        indexLimitMb = requestedLimit;
        indexPaused = requestedPause;
        defaultView = dialog.ViewChoice;
        defaultSort = dialog.SortChoice;
        defaultDescending = dialog.DescendingChoice;
        theme = dialog.ThemeChoice;
        tooltipOpacity = dialog.TooltipOpacityChoice;
        SetTooltipDelay(dialog.TooltipDelayChoice);
        ApplyTheme();
        bool visibilityChanged = showHidden != dialog.HiddenChoice || showSystem != dialog.SystemChoice;
        showHidden = dialog.HiddenChoice; showSystem = dialog.SystemChoice;
        ApplyFolderPreferences();
        ApplySort();
        bool previousBackground = backgroundIndex, previousAutoStart = autoStart;
        UpdateMode previousUpdateMode = updateMode;
        updateMode = dialog.UpdateModeChoice;
        backgroundIndex = dialog.BackgroundChoice;
        autoStart = dialog.AutoStartChoice;
        try
        {
            if (!IsSearchTest) App.CurrentApp.ApplyBackgroundPolicy(backgroundIndex, autoStart);
            if (!SaveSettings()) throw new IOException(Status.Text);
        }
        catch
        {
            backgroundIndex = previousBackground; autoStart = previousAutoStart;
            updateMode = previousUpdateMode;
            if (!IsSearchTest) App.CurrentApp.ApplyBackgroundPolicy(previousBackground, previousAutoStart);
            throw;
        }
        if (!IsSearchTest) App.CurrentApp.Updates?.Configure(updateMode);
        if (visibilityChanged) await Task.WhenAll(RefreshVisibilityAsync(), Host.ShareVisibilityAsync(this));
        else if (SearchActive) QueueRightSearch();
    }

    internal void CopySessionVisibility(ExplorerPane source)
    {
        showHidden = source.showHidden;
        showSystem = source.showSystem;
    }

    internal Task CopySessionVisibilityAsync(ExplorerPane source)
    {
        if (showHidden == source.showHidden && showSystem == source.showSystem) return Task.CompletedTask;
        CopySessionVisibility(source);
        return RefreshVisibilityAsync();
    }

    private DirectorySnapshot ReadVisibleDirectory(string path, CancellationToken token) => DirectoryReader.Read(path, token, showHidden, showSystem);

    private async Task<DirectorySnapshot> ReadVisibleTreeAsync(string path)
    {
        while (true)
        {
            int revision = visibilityVersion;
            bool hidden = showHidden, system = showSystem;
            var snapshot = await Task.Run(() => DirectoryReader.Read(path, showHidden: hidden, showSystem: system));
            if (revision == visibilityVersion || closing) return snapshot;
        }
    }

    private async Task RefreshVisibilityAsync()
    {
        visibilityVersion++;
        CancelFolderHover();
        middleFilterCancellation?.Cancel();
        rightFilterCancellation?.Cancel();
        rightFilterSnapshot = null;
        await RefreshAsync();
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Collect(TreeViewItem node)
        {
            if (node.Tag is string path && !path.StartsWith('@')) paths.Add(path);
            foreach (var child in node.Items.OfType<TreeViewItem>()) Collect(child);
        }
        foreach (var node in Locations.Items.OfType<TreeViewItem>()) Collect(node);
        await RefreshTreeParentsAsync(paths);
    }
}
