using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Pathwise.Core;

namespace Pathwise.App;

public partial class MainWindow
{
    private SearchIndex? searchIndex;
    private Action<string>? indexChangedHandler;
    private CancellationTokenSource? searchCancellation;
    private int searchVersion;
    private bool searchRunning;
    private Func<string, string, bool, bool, Action<SearchBatch>, CancellationToken, Task>? searchTestSource;
    private DirectorySnapshot? searchOriginal;
    private GridViewColumn searchLocationColumn = null!;
    private int indexLimitMb = 1024;
    private bool indexPaused;
    private string[] indexedRoots = [];
    private bool SearchActive => rightPath != null && !string.IsNullOrWhiteSpace(SearchInput.Text);
    private bool IsSearchTest => Environment.GetCommandLineArgs().Any(a => a is "--self-test" or "--smoke-test" or "--preview");
    private string? watchedSearchScope;
    private int searchDirty;
    private bool searchChangesShown;
    private readonly System.Windows.Threading.DispatcherTimer searchNoticeTimer = new(System.Windows.Threading.DispatcherPriority.Background)
        { Interval = TimeSpan.FromMilliseconds(500) };
    private void InitializeSearch()
    {
        searchNoticeTimer.Tick += (_, _) =>
        {
            if (!SearchActive || searchRunning || searchChangesShown || Interlocked.Exchange(ref searchDirty, 0) == 0) return;
            searchChangesShown = true;
            SearchInput.ToolTip = "Inhalt geändert – F5 aktualisiert die Suchergebnisse.";
        };
        void BindFilterTip(CheckBox filter, TextBlock status)
        {
            var text = new TextBlock { Text = "Blendet vollständig dateilose Ordnerzweige aus. Nicht prüfbare Zweige bleiben sichtbar.", TextWrapping = TextWrapping.Wrap, MaxWidth = 350 };
            var result = new TextBlock();
            result.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { Source = status });
            var content = new StackPanel(); content.Children.Add(text); content.Children.Add(result);
            filter.ToolTip = new ToolTip { Content = content };
        }
        BindFilterTip(MiddleFileFilter, MiddleFilterStatus);
        BindFilterTip(RightFileFilter, RightFilterStatus);
        searchNoticeTimer.Start();
        searchLocationColumn = new GridViewColumn { Header = "Speicherort", Width = 320, DisplayMemberBinding = new Binding(nameof(BrowserEntry.SearchLocation)) };
    }
    private readonly object searchIndexGate = new();
    private SearchIndex EnsureSearchIndex()
    {
        lock (searchIndexGate) return CreateSearchIndex();
    }
    private readonly object indexSubscriptionGate = new();
    private SearchIndex CreateSearchIndex()
    {
        if (IsSearchTest && searchIndex != null) return searchIndex;
        string path = IsSearchTest ? Path.Combine(AppContext.BaseDirectory, "work", "search-index-" + Guid.NewGuid().ToString("N"))
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PathwiseExplorer", "SearchIndex");
        var candidate = !IsSearchTest && App.CurrentApp.IndexHost is { } shared ? shared.GetIndex() : new(path, indexLimitMb * 1024L * 1024);
        if (IsSearchTest) candidate.Configure(indexLimitMb * 1024L * 1024, indexPaused);
        lock (indexSubscriptionGate)
        {
            if (closing) { if (IsSearchTest) candidate.Dispose(); return candidate; }
            if (ReferenceEquals(searchIndex, candidate)) return candidate;
            if (searchIndex != null && indexChangedHandler != null) searchIndex.Changed -= indexChangedHandler;
            searchIndex = candidate;
            indexChangedHandler = path =>
            {
                string? scope = Volatile.Read(ref watchedSearchScope);
                if (scope != null && (InteractionRules.IsInsideOrSame(path, scope) || InteractionRules.IsInsideOrSame(scope, path)))
                    Interlocked.Exchange(ref searchDirty, 1);
            };
            searchIndex.Changed += indexChangedHandler;
            return candidate;
        }
    }
    private void ReleaseWindowIndex()
    {
        SearchIndex? previous;
        lock (indexSubscriptionGate)
        {
            previous = searchIndex;
            if (previous != null && indexChangedHandler != null) previous.Changed -= indexChangedHandler;
            searchIndex = null; indexChangedHandler = null;
        }
        if (IsSearchTest) previous?.Dispose();
    }
    private void StartSearchIndexing()
    {
        if (IsSearchTest || closing) return;
        var paths = new List<string>();
        void Collect(TreeViewItem node)
        {
            if (node.Tag is string path && !path.StartsWith('@') && Path.IsPathFullyQualified(path)) paths.Add(path);
            foreach (var child in node.Items.OfType<TreeViewItem>()) Collect(child);
        }
        foreach (var node in Locations.Items.OfType<TreeViewItem>()) Collect(node);
        paths.AddRange(favorites.Select(e => e.FullPath).Where(Path.IsPathFullyQualified));
        indexedRoots = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        // Drive type lookup and watcher creation may touch disconnected providers.
        _ = Task.Run(async () =>
        {
            if (closing) return;
            var index = EnsureSearchIndex();
            string[] cloud;
            try { cloud = CloudRegistration.Discover().Select(r => r.Path).ToArray(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { cloud = []; }
            var configured = new List<string>(indexedRoots);
            string shortcuts = Environment.GetFolderPath(Environment.SpecialFolder.NetworkShortcuts);
            try
            {
                if (Directory.Exists(shortcuts))
                    foreach (var link in Directory.EnumerateFiles(shortcuts, "*.lnk", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true }))
                    {
                        try
                        {
                            string target = await ShellActions.ReadShortcutTargetAsync(link);
                            if (target.StartsWith(@"\\\\") && Path.IsPathFullyQualified(target)) configured.Add(target);
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException) { }
                    }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }

            var sources = configured.Distinct(StringComparer.OrdinalIgnoreCase).Select(path =>
            {
                int priority = path.StartsWith(@"\\") ? 20 : cloud.Any(root => InteractionRules.IsInsideOrSame(path, root)) ? 10 : 0;
                if (priority == 0)
                    try { if (new DriveInfo(Path.GetPathRoot(path)!).DriveType == DriveType.Network) priority = 20; }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { priority = 20; }
                return new SearchRoot(path, priority);
            }).ToArray();
            if (!closing) App.CurrentApp.IndexHost?.AddSources(sources);
        });
    }
    private void CancelRightSearch()
    {
        searchVersion++;
        searchCancellation?.Cancel();
        searchResortCancellation?.Cancel();
        Volatile.Write(ref watchedSearchScope, null);
        Interlocked.Exchange(ref searchDirty, 0);
        searchCancellation = null;
        searchRunning = false;
    }
    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!ready) return;
        if (SearchActive) QueueRightSearch();
        else RestoreSearchView();
    }
    private void QueueRightSearch()
    {
        if (SearchActive) _ = RunRightSearchAsync(250);
    }
    private async Task RunRightSearchAsync(int delay)
    {
        CancelRightSearch();
        if (!SearchActive || rightPath == null) return;
        var owner = new CancellationTokenSource();
        searchCancellation = owner;
        var token = owner.Token;
        int version = searchVersion;
        string scope = rightPath, text = SearchInput.Text;
        Volatile.Write(ref watchedSearchScope, scope);
        searchChangesShown = false;
        bool hidden = showHidden, system = showSystem;
        searchRunning = true;
        SearchInput.ToolTip = "Namenssuche im aktuellen Ordner und seinen Unterordnern. Indexdaten werden im Hintergrund aktualisiert.";
        SearchStatus.Text = "Suche wird vorbereitet …";
        SearchStatus.Visibility = Visibility.Visible;
        UpdateSearchColumn();
        try
        {
            await Task.Delay(delay, token);
            var index = await Task.Run(EnsureSearchIndex);
            token.ThrowIfCancellationRequested();
            object publishGate = new();
            SearchBatch? latest = null;
            bool presenting = false;
            Task presentation = Task.CompletedTask;
            async Task PresentAsync()
            {
                try
                {
                    while (true)
                    {
                        SearchBatch current;
                        lock (publishGate)
                        {
                            if (latest == null) { presenting = false; return; }
                            current = latest; latest = null;
                        }
                        token.ThrowIfCancellationRequested();
                        var order = await Dispatcher.InvokeAsync(() => (Field: sortField, Descending: sortDescending, Source: sortedSnapshot, Sorted: sortedEntries, CachedField: cachedSortField, CachedDescending: cachedSortDescending),
                            System.Windows.Threading.DispatcherPriority.Background, token);
                        var prepared = await Task.Run(() =>
                        {
                            var sorted = ReferenceEquals(order.Source, current.Entries) && order.Field == order.CachedField && order.Descending == order.CachedDescending
                                ? order.Sorted : SearchOrdering.Sort(current.Entries, order.Field, order.Descending, token);
                            return (Sorted: sorted, Totals: EntryTotals.From(sorted));
                        }, token);
                        await Dispatcher.InvokeAsync(() =>
                        {
                            if (closing || version != searchVersion || rightPath != scope) return;
                            if (order.Field != sortField || order.Descending != sortDescending)
                            { lock (publishGate) latest ??= current; return; }
                            ApplySearchBatch(current, prepared.Sorted, prepared.Totals);
                        }, System.Windows.Threading.DispatcherPriority.Background, token);
                    }
                }
                catch (OperationCanceledException) { lock (publishGate) { latest = null; presenting = false; } }
            }
            void Publish(SearchBatch batch)
            {
                lock (publishGate)
                {
                    latest = batch;
                    if (presenting) return;
                    presenting = true;
                    presentation = PresentAsync();
                }
            }
            if (searchTestSource != null) await searchTestSource(scope, text, hidden, system, Publish, token);
            else await index.SearchIndexedAsync(scope, text, hidden, system, Publish, token);
            Task lastPresentation;
            lock (publishGate) lastPresentation = presentation;
            await lastPresentation;
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
        {
            if (version == searchVersion) SearchStatus.Text = "Suche konnte nicht vollständig ausgeführt werden: " + ex.Message;
        }
        finally
        {
            if (ReferenceEquals(searchCancellation, owner)) { searchCancellation = null; searchRunning = false; }
            owner.Dispose();
        }
    }
    private void ApplySearchBatch(SearchBatch batch, BrowserEntry[] prepared, EntryTotals totals)
    {
        rightEntries = batch.Entries;
        skippedRightEntries = batch.Unavailable;
        sortedEntries = prepared; sortedSnapshot = rightEntries;
        cachedSortField = sortField; cachedSortDescending = sortDescending;
        applyingSearchPresentation = true;
        try { ApplySort(totals); }
        finally { applyingSearchPresentation = false; }
        SearchStatus.Text = $"{totals.Folders:N0} Ordner · {totals.Files:N0} Dateien · " + (batch.Finished ? "Suche abgeschlossen" : "Suche läuft …");
        RightEmpty.Text = batch.Finished ? batch.Unavailable > 0 ? "Keine Treffer in den erreichbaren Bereichen" : "Keine Treffer" : "Suche läuft …";
        RightEmpty.Visibility = Contents.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }


    private bool applyingSearchPresentation;
    private CancellationTokenSource? searchResortCancellation;
    private async Task ResortSearchAsync()
    {
        searchResortCancellation?.Cancel();
        var owner = new CancellationTokenSource();
        searchResortCancellation = owner;
        var token = owner.Token;
        var source = rightEntries;
        var field = sortField; bool descending = sortDescending;
        int version = searchVersion;
        try
        {
            var prepared = await Task.Run(() =>
            {
                var sorted = SearchOrdering.Sort(source, field, descending, token);
                return (Sorted: sorted, Totals: EntryTotals.From(sorted));
            }, token);
            if (closing || token.IsCancellationRequested || !SearchActive || version != searchVersion
                || !ReferenceEquals(source, rightEntries) || field != sortField || descending != sortDescending) return;
            sortedEntries = prepared.Sorted; sortedSnapshot = source;
            cachedSortField = field; cachedSortDescending = descending;
            applyingSearchPresentation = true;
            try { ApplySort(prepared.Totals); }
            finally { applyingSearchPresentation = false; }
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(searchResortCancellation, owner)) searchResortCancellation = null;
            owner.Dispose();
        }
    }

    private void UpdateSearchColumn()
    {
        Status.Visibility = SearchActive ? Visibility.Collapsed : Visibility.Visible;
        Summary.Visibility = SearchActive ? Visibility.Collapsed : Visibility.Visible;
        bool attached = detailsView.Columns.Contains(searchLocationColumn);
        if (SearchActive && !attached) detailsView.Columns.Add(searchLocationColumn);
        else if (!SearchActive && attached) detailsView.Columns.Remove(searchLocationColumn);
    }
    private void RestoreSearchView()
    {
        CancelRightSearch();
        if (searchLocationColumn == null) return;
        UpdateSearchColumn();
        SearchStatus.Visibility = Visibility.Collapsed;
        if (searchOriginal == null) return;
        rightEntries = searchOriginal.Entries;
        skippedRightEntries = searchOriginal.Skipped;
        ApplySort();
        RightEmpty.Text = "Dieser Ordner ist leer";
    }
    private void ClearSearch_Click(object sender, RoutedEventArgs e) { SearchInput.Clear(); SearchInput.Focus(); }
    private void SearchNow_Click(object sender, RoutedEventArgs e) { _ = RunRightSearchAsync(0); SearchInput.Focus(); }
    private void Search_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { SearchInput.Clear(); e.Handled = true; }
        else if (e.Key == Key.Enter) { _ = RunRightSearchAsync(0); e.Handled = true; }
    }
    private async Task OpenSearchParentAsync(BrowserEntry entry)
    {
        var parent = Path.GetDirectoryName(entry.FullPath);
        if (parent == null) return;
        SearchInput.Clear();
        await NavigateAsync(parent);
        var found = Contents.Items.OfType<BrowserEntry>().FirstOrDefault(e => InteractionRules.SamePath(e.FullPath, entry.FullPath));
        if (found != null) { Contents.SelectedItem = found; Contents.ScrollIntoView(found); }
    }
    private async Task ResetSearchIndexAsync(bool rebuild)
    {
        CancelRightSearch();
        if (!IsSearchTest && App.CurrentApp.IndexHost is { } shared)
        {
            ReleaseWindowIndex();
            await Task.Run(() => shared.Reset(rebuild));
            ReleaseWindowIndex();
            indexPaused = !rebuild;
        }
        else
        {
            var index = await Task.Run(EnsureSearchIndex);
            indexPaused = true;
            index.Configure(indexLimitMb * 1024L * 1024, true);
            await Task.Run(index.Clear);
            if (closing) return;
            if (rebuild) { ReleaseWindowIndex(); indexPaused = false; StartSearchIndexing(); }
        }
        if (closing) return;
        SaveSettings();
        if (rebuild && SearchActive) QueueRightSearch();
        else if (SearchActive) SearchStatus.Text = "Indexcache gelöscht. Die nächste Suche erfasst benötigte Bereiche erneut.";
    }
}
