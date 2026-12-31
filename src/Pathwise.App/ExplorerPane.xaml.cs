using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane : UserControl
{
    private readonly NavigationHistory history = new();
    private readonly List<BrowserEntry> favorites = [];
    private readonly HashSet<TreeViewItem> loadingNodes = [];
    private Func<string, CancellationToken, DirectorySnapshot> viewReader = null!;
    private bool IsLoadingView => navigationCancellation != null || previewCancellation != null;
    private int navigationVersion;
    private int rightVersion;
    private int refreshVersion;
    private int skippedRightEntries;
    private bool suppressFolderSelection;
    private bool suppressTreeSelection;
    private bool ready;
    private bool closing;
    private CancellationTokenSource? navigationCancellation;
    private CancellationTokenSource? previewCancellation;
    private readonly TaskCompletionSource knownLocationsLoaded = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private string? rightPath;
    private string theme = "System übernehmen";
    private readonly string settingsPath = Path.Combine(App.ProfilePath, "settings.json");

    internal MainWindow Host { get; }
    private readonly bool isPrimary;
    private readonly string? startPath;
    internal string? DisplayedPath => archiveView != null ? history.Current : rightPath;
    internal bool HasNavigated { get; private set; }

    internal ExplorerPane(MainWindow host, bool isPrimary = false, string? startPath = null)
    {
        Host = host;
        this.isPrimary = isPrimary;
        this.startPath = startPath;
        InitializeComponent();
        PaneLayout.Children.Remove(Commands);
        PaneLayout.Children.Remove(Footer);
        MiddleHeaderRow.SetBinding(MinHeightProperty, new System.Windows.Data.Binding(nameof(ActualHeight)) { Source = Address });
        RightHeaderRow.SetBinding(MinHeightProperty, new System.Windows.Data.Binding(nameof(ActualHeight)) { Source = Address });
        SearchBoxBorder.SetBinding(HeightProperty, new System.Windows.Data.Binding(nameof(ActualHeight)) { Source = Address });
        AddHandler(PreviewMouseDownEvent, new MouseButtonEventHandler((_, _) => Host.ActivatePane(this)), true);
        AddHandler(GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) => Host.ActivatePane(this)), true);
        viewReader = ReadVisibleDirectory;
        LoadSettings();
        InitializeInteractions();
        InitializeViews();
        InitializeSearch();
        if (isPrimary)
        {
            lastWindowState = Host.WindowState;
            Host.StateChanged += (_, _) => { if (Host.WindowState != WindowState.Minimized) lastWindowState = Host.WindowState; };
            SystemEvents.UserPreferenceChanged += SystemPreference_Changed;
            SystemParameters.StaticPropertyChanged += SystemMetrics_Changed;
        }
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (ready) return; // Theme template reloads must not initialize the window again.
        ready = true;
        if (!isPrimary)
        {
            var locations = BuildLocationsAsync();
            await NavigateAsync(startPath);
            if (!closing) StartQuickAccessUpdates();
            await locations;
            return;
        }
        ApplyTheme();
        if (App.IsSessionProbe) { await NavigateAsync(App.ProbeData); return; }
        await NavigateAsync(null);
        if (closing) return;
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ContextIdle);
        if (closing) return;
        bool selfTest = Environment.GetCommandLineArgs().Contains("--self-test");
        var extraDiscoveryGate = selfTest ? new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously) : null;
        var locationsTask = BuildLocationsAsync(extraDiscoveryGate?.Task);
        if (selfTest)
        {
            await knownLocationsLoaded.Task;
            await RunWindowChecksAsync(locationsTask);
            extraDiscoveryGate!.SetResult();
            await locationsTask;
            Host.Close();
            return;
        }
        StartQuickAccessUpdates();
        // A deterministic opt-in smoke test closes the real window after startup.
        if (Environment.GetCommandLineArgs().Contains("--smoke-test"))
        {
            await locationsTask;
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "smoke-test.txt"), $"Window loaded; middle={Folders.Items.Count}; right={Contents.Items.Count}; sdkTarget=net10.0-windows");
            Host.Close();
        }
    }

    private static BrowserEntry FolderEntry(string name, string path) => new(name, path, true, null, null);

    private sealed record Place(string Name, string Path, string? ShellName = null, string? IconResource = null);

    private static List<Place> KnownPlaces()
    {
        string Known(Environment.SpecialFolder folder) => Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);
        return new List<Place>
        {
            new("Desktop", Known(Environment.SpecialFolder.DesktopDirectory)),
            new("Dokumente", Known(Environment.SpecialFolder.MyDocuments)),
            new("Downloads", DownloadPath()),
            new("Bilder", Known(Environment.SpecialFolder.MyPictures)),
            new("Musik", Known(Environment.SpecialFolder.MyMusic)),
            new("Videos", Known(Environment.SpecialFolder.MyVideos))
        }.Where(p => !string.IsNullOrWhiteSpace(p.Path)).ToList();
    }

    internal static IEnumerable<string> KnownStoragePaths() => KnownPlaces().Select(place => place.Path);

    private async Task BuildLocationsAsync(Task? extraDiscoveryGate = null)
    {
        var favoriteRoot = new TreeViewItem { Header = "Schnellzugriff", Tag = "@favorites", IsExpanded = true };
        SetNavigationIcon(favoriteRoot, null, WindowsQuickAccess.Namespace);
        AddSource(favoriteRoot, "favorites");
        quickAccessRoot = favoriteRoot;
        try
        {
            // Get paths without verifying redirected or disconnected folders.
            var known = await Task.Run(KnownPlaces);
            if (closing) return;
            var local = new TreeViewItem { Header = "Dieser PC", IsExpanded = true };
            foreach (var place in known) local.Items.Add(CreateNode(place.Name, place.Path));
            SetNavigationIcon(local, null, "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}");
            AddSource(local, "local");
            AddRecycleBinSource();
            knownLocationsLoaded.TrySetResult();
            if (extraDiscoveryGate == null) _ = RefreshQuickAccessAsync(true);
            if (extraDiscoveryGate != null) await extraDiscoveryGate;

            // Account registration and drive-letter discovery run off the UI thread.
            // Never query IsReady or VolumeLabel here: disconnected drives can stall for minutes.
            var extra = await Task.Run(() => (Cloud: CloudPlaces(), Drives: Directory.GetLogicalDrives()
                .Select(path => (Path: path, External: StorageSourceCatalog.UsesRemovableIcon(path))).ToArray(),
                Network: Environment.GetFolderPath(Environment.SpecialFolder.NetworkShortcuts, Environment.SpecialFolderOption.DoNotVerify)));
            if (closing) return;
            int index = 1;
            foreach (var place in extra.Cloud) AddSource(CreateNode(place.Name, place.Path, place.ShellName, place.IconResource), "cloud:" + place.Path.ToUpperInvariant(), index++);
            var drives = new TreeViewItem { Header = "Laufwerke", IsExpanded = true };
            foreach (var drive in extra.Drives.OrderBy(item => item.Path, StringComparer.OrdinalIgnoreCase))
                drives.Items.Add(CreateNode(drive.Path, drive.Path, removableIcon: drive.External));
            SetNavigationIcon(drives, null, "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}");
            AddSource(drives, "drives");
            if (!string.IsNullOrWhiteSpace(extra.Network)) AddSource(CreateNode("Netzwerkadressen", extra.Network), "network");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            if (!closing) Status.Text = "Einige Speicherorte konnten nicht ermittelt werden. Pfade lassen sich weiterhin oben eingeben. " + ex.Message;
        }
        finally { knownLocationsLoaded.TrySetResult(); }
    }

    private static List<Place> CloudPlaces()
    {
        var result = new List<Place>();
        var cloudPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var accounts = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\OneDrive\Accounts");
            if (accounts != null)
                foreach (var accountName in accounts.GetSubKeyNames())
                {
                    using var account = accounts.OpenSubKey(accountName);
                    if (account?.GetValue("UserFolder") is string path && !string.IsNullOrWhiteSpace(path) && cloudPaths.Add(path))
                        result.Add(new("OneDrive · " + (account.GetValue("DisplayName") as string ?? accountName), path));
                    using var mounts = account?.OpenSubKey("ScopeIdToMountPointPathCache");
                    if (mounts == null) continue;
                    foreach (var key in mounts.GetValueNames())
                        if (mounts.GetValue(key) is string mount && !string.IsNullOrWhiteSpace(mount) && cloudPaths.Add(mount))
                            result.Add(new("SharePoint · " + DisplayName(mount), mount));
                }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { }
        foreach (var key in new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" })
            if (Environment.GetEnvironmentVariable(key) is string path && !string.IsNullOrWhiteSpace(path) && cloudPaths.Add(path))
                result.Add(new("OneDrive · " + DisplayName(path), path));
        var registrations = CloudRegistration.Discover();
        return result.Select(place =>
        {
            var registration = CloudRegistration.Match(place.Path, registrations);
            return registration == null ? place : place with { ShellName = registration.ShellName, IconResource = registration.IconResource };
        }).ToList();
    }

    internal static string DownloadPath()
    {
        try
        {
            using var shell = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders");
            if (shell?.GetValue("{374DE290-123F-4565-9164-39C4925E467B}") is string downloads)
                return Environment.ExpandEnvironmentVariables(downloads);
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException) { }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.DoNotVerify), "Downloads");
    }

    private TreeViewItem CreateNode(string name, string path, string? shellName = null, string? iconResource = null, bool removableIcon = false)
    {
        var node = new TreeViewItem { Header = name, Tag = path, ToolTip = path, Style = (Style)Application.Current.Resources[typeof(TreeViewItem)] };
        if (removableIcon && WindowsIcons.RemovableDrive is { } icon)
            NavigationVisual.SetIcon(node, icon);
        else SetNavigationIcon(node, path, shellName, iconResource);
        node.Items.Add(new TreeViewItem { Header = "Wird geladen …", Tag = "@placeholder" });
        node.Expanded += Node_Expanded;
        return node;
    }

    private async void Node_Expanded(object sender, RoutedEventArgs e)
    {
        if (sender is not TreeViewItem node || e.OriginalSource != node || node.Items.Count != 1 || node.Items[0] is not TreeViewItem { Tag: "@placeholder" }) return;
        // Dependency properties belong to the UI thread. Capture only the path string
        // before dispatching work; never access node.Tag from inside Task.Run.
        if (node.Tag is not string path || !loadingNodes.Add(node)) return;
        try
        {
            var snapshot = await ReadVisibleTreeAsync(path);
            if (closing) return;
            node.Items.Clear();
            foreach (var entry in snapshot.Entries.Where(x => x.IsDirectory)) node.Items.Add(CreateNode(entry.Name, entry.FullPath));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or InvalidOperationException)
        {
            if (closing) return;
            node.IsExpanded = false;
            Status.Text = "Speicherort nicht erreichbar: " + ex.Message;
            if (ex is InvalidOperationException) App.SaveFailure(ex);
        }
        finally { loadingNodes.Remove(node); }
    }

    private async void Location_Selected(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (!ready || suppressTreeSelection || Locations.SelectedItem is not TreeViewItem { Tag: string path }) return;
        if (path == RecycleBinTag)
        {
            recycleBinPreviousSelection = e.OldValue as TreeViewItem;
            Status.Text = "Papierkorb: Doppelklick oder Enter öffnet das Windows-Fenster. Ziehen ändert die Reihenfolge.";
            return;
        }
        if (path == "@favorites")
        {
            StopSearchPreload();
            int intent = navigationVersion;
            await RefreshQuickAccessAsync(false);
            if (intent != navigationVersion || Locations.SelectedItem is not TreeViewItem { Tag: "@favorites" }) return;
        }
        SearchInput.Clear();
        await NavigateAsync(path == "@favorites" ? null : path);
    }

    private async Task NavigateAsync(string? path, int historyDirection = 0)
    {
        if (archiveView?.IsBusy == true) return;
        CancelRightSearch();
        CancelFolderHover();
        navigationCancellation?.Cancel();
        previewCancellation?.Cancel();
        var cancellation = new CancellationTokenSource();
        navigationCancellation = cancellation;
        int version = ++navigationVersion;
        ++rightVersion;
        // Keep themed lists painted during asynchronous loading.
        // Avoid disabled control backgrounds while loading.
        Status.Text = "Ordner wird geladen …";
        try
        {
            if (path != null) path = Path.GetFullPath(Environment.ExpandEnvironmentVariables(path));
            var archiveCandidates = path == null ? [] : ArchiveCandidates(path).ToArray();
            string? origin = archiveCandidates.Length == 0 ? null : await Task.Run(
                () => archiveCandidates.FirstOrDefault(candidate => !Directory.Exists(candidate)
                    && File.Exists(ArchiveReader.FirstVolume(candidate))), cancellation.Token);
            if (version != navigationVersion || closing) return;
            if (origin != null)
            {
                if (await ShowArchiveAsync(origin, path!, cancellation.Token) && version == navigationVersion && !closing)
                {
                    SetSearchPreload(null);
                    CommitNavigation(path, historyDirection);
                    Summary.Text = "";
                    Status.Text = "";
                }
                else if (version == navigationVersion && !closing)
                {
                    Address.Text = history.Current ?? "Schnellzugriff";
                    Status.Text = "";
                }
                return;
            }
            SetSearchPreload(path);
            var snapshot = path == null ? new DirectorySnapshot(favorites.ToArray(), 0) : await Task.Run(() => viewReader(path, cancellation.Token), cancellation.Token);
            if (version != navigationVersion || closing) return;
            CloseArchive();
            CommitNavigation(path, historyDirection);
            var parentPath = path == null ? "@favorites" : Directory.GetParent(path)?.FullName ?? "@favorites";
            Folders.ItemsSource = new[] { new BrowserEntry("..", parentPath, true, null, null, IsParent: true) }
                .Concat(snapshot.Entries.Where(x => x.IsDirectory || ArchiveReader.IsArchive(x.Name))).ToArray();
            StartMiddleFilter();
            MiddleEmpty.Visibility = Visibility.Collapsed;
            MiddleTitle.Text = path == null ? "Schnellzugriff" : DisplayName(path);
            MiddleTitle.ToolTip = path;
            ShowRight(path, snapshot);
            if (path == null) quickAccessViewDirty = false;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            if (version == navigationVersion)
            {
                SetSearchPreload(rightPath);
                Status.Text = "Ordner konnte nicht geöffnet werden: " + ex.Message;
                if (SearchActive) QueueRightSearch();
            }
        }
        finally
        {
            if (version == navigationVersion) { Folders.IsEnabled = true; Contents.IsEnabled = true; }
            if (ReferenceEquals(navigationCancellation, cancellation)) navigationCancellation = null;
            cancellation.Dispose();
        }
    }

    private async void Folder_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (!ready || suppressFolderSelection || Folders.SelectedItem is not BrowserEntry { IsParent: false, IsDirectory: true } entry) return;
        SearchInput.Clear();
        await LoadRightAsync(entry);
    }
    private async Task LoadRightAsync(BrowserEntry entry)
    {
        CancelRightSearch();
        previewCancellation?.Cancel();
        var cancellation = new CancellationTokenSource();
        previewCancellation = cancellation;
        int version = ++rightVersion;
        int nav = navigationVersion;
        // Avoid disabled control backgrounds while loading.
        Status.Text = "Inhalt wird geladen …";
        SetSearchPreload(entry.FullPath);
        try
        {
            var snapshot = entry.FullPath == "@favorites" ? new DirectorySnapshot(favorites.ToArray(), 0) : await Task.Run(() => viewReader(entry.FullPath, cancellation.Token), cancellation.Token);
            if (version == rightVersion && nav == navigationVersion && !closing) ShowRight(entry.FullPath == "@favorites" ? null : entry.FullPath, snapshot);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            if (version == rightVersion && nav == navigationVersion)
            {
                rightPath = entry.FullPath;
                RightTitle.Text = DisplayName(entry.FullPath);
                RightTitle.ToolTip = entry.FullPath;
                searchOriginal = new DirectorySnapshot([], 0);
                SearchInput.IsEnabled = true;
                rightEntries = Array.Empty<BrowserEntry>();
                skippedRightEntries = 0;
                ApplySort();
                UpdateSummary();
                RightEmpty.Text = "Inhalt konnte nicht geladen werden";
                RightEmpty.Visibility = Visibility.Visible;
                Status.Text = "Ordner nicht erreichbar: " + ex.Message;
                if (SearchActive) QueueRightSearch();
            }
        }
        finally
        {
            if (version == rightVersion && nav == navigationVersion) Contents.IsEnabled = true;
            if (ReferenceEquals(previewCancellation, cancellation)) previewCancellation = null;
            cancellation.Dispose();
        }
    }

    private void ShowRight(string? path, DirectorySnapshot snapshot)
    {
        SetSearchPreload(path);
        rightPath = path;
        WatchVisibleFolders();
        RightTitle.Text = path == null ? "Schnellzugriff" : DisplayName(path);
        RightTitle.ToolTip = path;
        searchOriginal = snapshot;
        SearchInput.IsEnabled = path != null;
        rightEntries = snapshot.Entries;
        skippedRightEntries = snapshot.Skipped;
        ApplyFolderPreferences();
        ApplySort();
        RightEmpty.Text = path == null ? "Noch keine Ordner im Schnellzugriff angeheftet." : "Dieser Ordner ist leer";
        RightEmpty.Visibility = snapshot.Entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateSummary();
        Status.Text = path == null ? quickAccessError ?? "" : "";
        UpdateSearchColumn();
        if (SearchActive) QueueRightSearch();
        else SearchStatus.Visibility = Visibility.Collapsed;
    }
    private void UpdateSummary()
    {
        if (suppressSummary) return;
        if (Contents.ItemsSource == null || !ReferenceEquals(summarySource, Contents.ItemsSource))
        {
            visibleTotals = EntryTotals.From(Contents.Items.OfType<BrowserEntry>());
            summarySource = Contents.ItemsSource;
        }
        Summary.Text = StatusSummary.Text(visibleTotals, selectedTotals, skippedRightEntries);
    }

    private static string DisplayName(string path) => string.IsNullOrEmpty(Path.GetFileName(Path.TrimEndingDirectorySeparator(path))) ? path : Path.GetFileName(Path.TrimEndingDirectorySeparator(path));

    private async void Folder_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(Folders, e.OriginalSource as DependencyObject) is ListViewItem { DataContext: BrowserEntry { IsParent: false } entry }) await OpenEntryAsync(entry);
    }
    private async void Content_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(Contents, e.OriginalSource as DependencyObject) is ListViewItem { DataContext: BrowserEntry entry })
            await OpenFromRightDoubleClickAsync(entry);
    }

    private async Task OpenFromRightDoubleClickAsync(BrowserEntry entry)
    {
        if (entry.IsDirectory && !entry.IsParent && !IsLoadingView &&
            Folders.Items.OfType<BrowserEntry>().FirstOrDefault(folder => !folder.IsParent &&
                InteractionRules.SamePath(folder.FullPath, entry.FullPath)) is { } folder)
        {
            Folders.ScrollIntoView(folder);
            if (ReferenceEquals(Folders.SelectedItem, folder))
            {
                SearchInput.Clear();
                await LoadRightAsync(folder);
            }
            else Folders.SelectedItem = folder;
            return;
        }
        await OpenEntryAsync(entry);
    }
    private async Task OpenEntryAsync(BrowserEntry entry)
    {
        if (IsLoadingView) { Status.Text = "Bitte warten, der neue Ordnerinhalt wird geladen."; return; }
        if (entry.IsParent) { SearchInput.Clear(); await NavigateUpAsync(); }
        else if (entry.IsDirectory)
        {
            if (SearchActive) SearchInput.Clear();
            await NavigateAsync(entry.FullPath == "@favorites" ? null : entry.FullPath);
        }
        else if (ArchiveReader.IsArchive(entry.Name)) await OpenArchiveAsync(entry.FullPath);
        else
            try { Process.Start(new ProcessStartInfo(entry.FullPath) { UseShellExecute = true }); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException) { Status.Text = "Datei konnte nicht geöffnet werden: " + ex.Message; }
    }
    private async void Folders_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter && Folders.SelectedItem is BrowserEntry entry) { e.Handled = true; await OpenEntryAsync(entry); } }
    private async void Contents_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter && Contents.SelectedItem is BrowserEntry entry) { e.Handled = true; await OpenEntryAsync(entry); } }
    private async void Address_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        var path = Address.Text.Trim().Trim('"');
        if (path.Length == 0) return;
        await NavigateAsync(path.Equals("Schnellzugriff", StringComparison.OrdinalIgnoreCase) ? null : path);
    }
    private async void Back_Click(object sender, RoutedEventArgs e)
    {
        if (history.CanBack) await NavigateAsync(history.BackTarget, -1);
    }
    private async void Forward_Click(object sender, RoutedEventArgs e) { if (history.CanForward) await NavigateAsync(history.ForwardTarget, 1); }
    private async void Up_Click(object sender, RoutedEventArgs e)
    {
        await NavigateUpAsync();
    }
    private async Task NavigateUpAsync()
    {
        var departed = history.Current;
        if (departed == null) return;
        if (archiveView != null)
        {
            await NavigateAsync(Path.GetDirectoryName(departed));
            return;
        }
        int expectedNavigation = navigationVersion + 1;
        await NavigateAsync(Directory.GetParent(departed)?.FullName);
        if (closing || expectedNavigation != navigationVersion) return;
        var previous = Folders.Items.OfType<BrowserEntry>().FirstOrDefault(e => !e.IsParent && InteractionRules.SamePath(e.FullPath, departed));
        if (previous == null) return;
        suppressFolderSelection = true;
        try { Folders.SelectedItem = previous; Folders.ScrollIntoView(previous); }
        finally { suppressFolderSelection = false; }
        await LoadRightAsync(previous);
    }
    private async void Favorites_Click(object sender, RoutedEventArgs e) => await GoToFavoritesAsync();
    private async Task GoToFavoritesAsync()
    {
        if (Locations.SelectedItem is TreeViewItem selected) selected.IsSelected = false;
        activePane = Contents;
        int intent = navigationVersion;
        await RefreshQuickAccessAsync(false);
        if (intent == navigationVersion) await NavigateAsync(null);
    }
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAsync();
    private async Task RefreshAsync(bool refreshQuickAccess = true)
    {
        if (archiveView != null)
        {
            await NavigateAsync(history.Current);
            return;
        }
        if (rightPath != null) searchIndex?.InvalidateScope(rightPath, retryImmediately: true);
        if (refreshQuickAccess) await RefreshQuickAccessAsync(false);
        int revision = ++refreshVersion;
        var location = history.Current;
        var selectedFolder = Folders.SelectedItem as BrowserEntry;
        var selectedFiles = Contents.SelectedItems.OfType<BrowserEntry>().Select(e => e.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        int navigation = navigationVersion + 1;
        await NavigateAsync(location);
        if (closing || revision != refreshVersion || navigation != navigationVersion) return;
        if (selectedFolder != null)
        {
            var replacement = Folders.Items.OfType<BrowserEntry>().FirstOrDefault(x => x.FullPath.Equals(selectedFolder.FullPath, StringComparison.OrdinalIgnoreCase));
            suppressFolderSelection = true;
            try { Folders.SelectedItem = replacement; }
            finally { suppressFolderSelection = false; }
            if (replacement != null) await LoadRightAsync(replacement);
        }
        if (revision == refreshVersion && navigation == navigationVersion)
            foreach (var entry in Contents.Items.OfType<BrowserEntry>().Where(e => selectedFiles.Contains(e.FullPath))) Contents.SelectedItems.Add(entry);
    }
    internal bool HasRunningFileOperation => fileOperationBusy || archiveView?.IsBlockingHost == true;
    internal void OpenNewWindow() { if (!IsSearchTest) App.CurrentApp.OpenExplorer(); }
    internal void FocusFiles() => Contents.Focus();
    internal void ReportBusy() => Status.Text = "Bitte die laufende Dateiaktion abschliessen.";
    internal async void HandleWindowKey(KeyEventArgs e)
    {
        if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control) { OpenNewWindow(); e.Handled = true; return; }
        if (archiveView == null && e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { SearchInput.Focus(); SearchInput.SelectAll(); e.Handled = true; return; }
        if (e.Key == Key.Escape && SearchActive) { SearchInput.Clear(); e.Handled = true; return; }
        if (e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control) { Address.Focus(); Address.SelectAll(); e.Handled = true; }
        else if (e.Key == Key.F5) { e.Handled = true; await RefreshAsync(); }
        else if (Keyboard.Modifiers == ModifierKeys.Alt)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Left && history.CanBack) { e.Handled = true; await NavigateAsync(history.BackTarget, -1); }
            else if (key == Key.Right && history.CanForward) { e.Handled = true; await NavigateAsync(history.ForwardTarget, 1); }
            else if (key == Key.Up && history.Current != null) { e.Handled = true; await NavigateUpAsync(); }
        }
        if (archiveView == null && Host.IsSplit && !e.Handled && e.OriginalSource is DependencyObject source &&
            ClosestContainer<System.Windows.Controls.Primitives.TextBoxBase>(source) == null &&
            ClosestContainer<ItemsControl>(source) == null)
            await HandleFileKeyAsync(activePane ?? Contents, e);
    }

    private void SystemPreference_Changed(object sender, UserPreferenceChangedEventArgs e)
    {
        if (!closing) Dispatcher.BeginInvoke(() => { if (!closing) ApplyTheme(); });
    }
    internal void StopExplorer()
    {
        closing = true;
        StopWatchingVisibleFolders();
        CloseArchive();
        CancelRightSearch();
        searchNoticeTimer.Stop();
        ReleaseWindowIndex();
        middleFilterCancellation?.Cancel(); rightFilterCancellation?.Cancel();
        CancelFolderHover();
        navigationCancellation?.Cancel();
        previewCancellation?.Cancel();
        StopQuickAccessUpdates();
        SystemEvents.UserPreferenceChanged -= SystemPreference_Changed;
        SystemParameters.StaticPropertyChanged -= SystemMetrics_Changed;
    }

    private async Task RunWindowChecksAsync(Task? backgroundDiscovery = null)
    {
        var fixtureBase = Path.Combine(AppContext.BaseDirectory, "work");
        Directory.CreateDirectory(fixtureBase);
        var fixture = Path.Combine(fixtureBase, "pathwise-window-check-" + Guid.NewGuid().ToString("N"));
        var report = new List<string>();
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "window-checks.txt"), "");
        void Assert(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("FAILED: " + label);
            report.Add("PASS: " + label);
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "window-checks.txt"), "PASS: " + label + Environment.NewLine);
        }
        try
        {
            Assert(backgroundDiscovery is { IsCompleted: false }, "Window tests can run while slow storage discovery is pending");
            Assert(history.Current == null && MiddleTitle.Text == "Schnellzugriff", "Window starts at Favorites");
            Directory.CreateDirectory(Path.Combine(fixture, "Alpha", "Nested"));
            Directory.CreateDirectory(Path.Combine(fixture, "Beta"));
            File.WriteAllText(Path.Combine(fixture, "report.txt"), "root");
            File.WriteAllText(Path.Combine(fixture, "Alpha", "inside.txt"), "child");
            File.WriteAllText(Path.Combine(fixture, "secret.txt"), "hidden");
            File.SetAttributes(Path.Combine(fixture, "secret.txt"), FileAttributes.Hidden);
            if (Environment.GetCommandLineArgs().Contains("--inline-rename-only"))
            {
                await RunInlineRenameChecksAsync(fixture, Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--archives-only"))
            {
                await RunArchiveChecksAsync(fixture, Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--update-dialog-close-only"))
            {
                var app = App.CurrentApp;
                bool modalOpened = false;
                _ = Dispatcher.BeginInvoke(() =>
                {
                    modalOpened = app.SharedSettingsDialog is { IsVisible: true };
                    app.Shutdown();
                }, System.Windows.Threading.DispatcherPriority.Background);
                Host.OpenSettingsFromBackground();
                Assert(modalOpened && app.SharedSettingsDialog == null,
                    "Shutting down while Settings is modal releases the shared dialog without an exception");
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--new-menu-only"))
            {
                await CheckNewMenuAsync(fixture, Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--split-only"))
            {
                await RunSplitChecksAsync(fixture, Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--headers-only"))
            {
                CheckHeaderLayout(Assert);
                await RenderCompactHeadersAsync();
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--background-only"))
            {
                await RunBackgroundChecksAsync(Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--search-only"))
            {
                await RunSearchChecksAsync(fixture, Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--performance-only"))
            {
                RunPerformanceMeasurements(fixture, Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--display-settings-only"))
            {
                await RunDisplaySettingsChecksAsync(fixture, Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--filter-tips-only"))
            {
                await RunFilterTipChecksAsync(fixture, Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--navigation-help-only"))
            {
                await RunNavigationHelpChecksAsync(fixture, Assert);
                await RunFilterTipChecksAsync(fixture, Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            if (Environment.GetCommandLineArgs().Contains("--appearance-only"))
            {
                await RunAppearanceChecksAsync(fixture, Assert);
                await RunViewPolishChecksAsync(fixture, Assert);
                await RunNavigationHelpChecksAsync(fixture, Assert);
                await RunFilterTipChecksAsync(fixture, Assert);
                report.Add($"{report.Count} window checks passed.");
                return;
            }
            async Task<bool> ExpandForCheck(TreeViewItem node)
            {
                Locations.Items.Add(node);
                node.IsExpanded = true;
                var end = DateTime.UtcNow.AddSeconds(10);
                while (node.IsExpanded && node.Items.Count == 1 && node.Items[0] is TreeViewItem { Tag: "@placeholder" } && DateTime.UtcNow < end) await Task.Delay(25);
                return node.IsExpanded && !(node.Items.Count == 1 && node.Items[0] is TreeViewItem { Tag: "@placeholder" });
            }
            var treeRoot = CreateNode("Tree fixture", fixture);
            Assert(await ExpandForCheck(treeRoot) && treeRoot.Items.Count == 2, "Actual tree expansion loads children without crossing UI threads");
            var alphaNode = treeRoot.Items.OfType<TreeViewItem>().Single(n => (string)n.Header == "Alpha");
            alphaNode.IsExpanded = true;
            var nestedDeadline = DateTime.UtcNow.AddSeconds(10);
            while (alphaNode.Items.Count == 1 && alphaNode.Items[0] is TreeViewItem { Tag: "@placeholder" } && DateTime.UtcNow < nestedDeadline) await Task.Delay(25);
            Assert(alphaNode.Items.OfType<TreeViewItem>().Any(n => (string)n.Header == "Nested"), "Nested tree expansion loads the next level");
            treeRoot.IsExpanded = false;
            treeRoot.IsExpanded = true;
            Assert(treeRoot.Items.Count == 2, "Collapse and reopen keeps loaded children");
            var missingNode = CreateNode("Missing fixture", Path.Combine(fixture, "missing"));
            Assert(!await ExpandForCheck(missingNode) && !closing && Status.Text.StartsWith("Speicherort nicht erreichbar"), "Unavailable tree location reports error without closing the app");
            var driveNode = CreateNode("System drive check", Path.GetPathRoot(Environment.SystemDirectory)!);
            Assert(await ExpandForCheck(driveNode) && driveNode.Items.Count > 0, "Actual system drive tree expansion succeeds (read-only)");
            Locations.Items.Remove(treeRoot);
            Locations.Items.Remove(missingNode);
            Locations.Items.Remove(driveNode);
            await NavigateAsync(fixture);
            Assert(Folders.Items.Count == 3 && Contents.Items.Count == 3 && Folders.Items[0] is BrowserEntry { IsParent: true }, "Middle starts with parent and folders; right contains folders and files");
            Assert(Folders.Items.OfType<BrowserEntry>().All(x => x.IsDirectory), "Middle never shows files");
            var alpha = Folders.Items.OfType<BrowserEntry>().Single(x => x.Name == "Alpha");
            Folders.SelectedItem = alpha;
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (rightPath != alpha.FullPath && DateTime.UtcNow < deadline) await Task.Delay(25);
            Assert(rightPath == alpha.FullPath && Contents.Items.Count == 2 && Folders.Items.Count == 3 && Address.Text == fixture, "Single selection changes only the right content");
            await OpenEntryAsync(alpha);
            Assert(Address.Text == alpha.FullPath && Folders.Items.Count == 2 && Contents.Items.Count == 2, "Opening a folder navigates both panes");
            await NavigateAsync(history.BackTarget, -1);
            Assert(Address.Text == fixture && history.CanForward, "Back restores the previous location");
            await NavigateAsync(history.ForwardTarget, 1);
            Assert(Address.Text == alpha.FullPath, "Forward restores child location");
            await NavigateAsync(Path.Combine(fixture, "missing"));
            Assert(Address.Text == alpha.FullPath && Status.Text.StartsWith("Ordner konnte"), "Invalid path preserves current location and reports an error");
            foreach (var value in new[] { "Hell", "Dunkel", "Kontrastreich", "System übernehmen" })
            {
                theme = value; ApplyTheme();
                Assert(theme == value && Application.Current.Resources["TextBrush"] is SolidColorBrush, "Theme applies: " + value);
            }
            await RunInteractionChecksAsync(fixture, Assert);
            await RunQuickAccessChecksAsync(fixture, Assert);
            await RunReleaseChecksAsync(fixture, Assert);
            await RunRecycleBinChecksAsync(fixture, Assert);
            await RunAppearanceChecksAsync(fixture, Assert);
            await RunViewPolishChecksAsync(fixture, Assert);
            await RunNavigationHelpChecksAsync(fixture, Assert);
            await RunFilterTipChecksAsync(fixture, Assert);
            await RunDisplaySettingsChecksAsync(fixture, Assert);
            RunPerformanceMeasurements(fixture, Assert);
            await RunSearchChecksAsync(fixture, Assert);
            await RunBackgroundChecksAsync(Assert);
            await NavigateAsync(null);
            Assert(MiddleTitle.Text == "Schnellzugriff", "Favorites can be reopened");
            report.Add($"{report.Count} window checks passed.");
        }
        catch (Exception ex) { report.Add(ex.ToString()); Environment.ExitCode = 1; }
        finally
        {
            // This is exclusively the unique fixture created above, never user data.
            var resolved = Path.GetFullPath(fixture);
            if (resolved.StartsWith(Path.GetFullPath(fixtureBase) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && Path.GetFileName(resolved).StartsWith("pathwise-window-check-", StringComparison.Ordinal) && Directory.Exists(resolved))
            {
                foreach (var file in Directory.GetFiles(resolved, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(resolved, true);
            }
            File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "window-checks.txt"), report);
        }
    }
}
