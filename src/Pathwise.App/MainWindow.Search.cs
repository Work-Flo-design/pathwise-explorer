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
    private CancellationTokenSource? searchCancellation;
    private int searchVersion;
    private bool searchRunning;
    private DirectorySnapshot? searchOriginal;
    private GridViewColumn searchLocationColumn = null!;
    private int indexLimitMb = 1024;
    private bool indexPaused;
    private string[] indexedRoots = [];
    private bool SearchActive => rightPath != null && !string.IsNullOrWhiteSpace(SearchInput.Text);
    private bool IsSearchTest => Environment.GetCommandLineArgs().Any(a => a is "--self-test" or "--smoke-test" or "--preview");
    private void InitializeSearch()
    {
        searchLocationColumn = new GridViewColumn { Header = "Speicherort", Width = 320, DisplayMemberBinding = new Binding(nameof(BrowserEntry.SearchLocation)) };
    }
    private readonly object searchIndexGate = new();
    private SearchIndex EnsureSearchIndex()
    {
        lock (searchIndexGate) return CreateSearchIndex();
    }
    private SearchIndex CreateSearchIndex()
    {
        if (searchIndex != null) return searchIndex;
        string path = IsSearchTest ? Path.Combine(AppContext.BaseDirectory, "work", "search-index-" + Guid.NewGuid().ToString("N"))
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PathwiseExplorer", "SearchIndex");
        searchIndex = new(path, indexLimitMb * 1024L * 1024);
        searchIndex.Configure(indexLimitMb * 1024L * 1024, indexPaused);
        searchIndex.Changed += path =>
        {
            if (closing) return;
            Dispatcher.BeginInvoke(() =>
            {
                if (!closing && SearchActive && rightPath != null && (InteractionRules.IsInsideOrSame(path, rightPath)
                    || InteractionRules.IsInsideOrSame(rightPath, path)) && !searchRunning) QueueRightSearch();
            });
        };
        return searchIndex;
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
            if (!closing) index.Start(sources, indexPaused);
        });
    }
    private void CancelRightSearch()
    {
        searchVersion++;
        searchCancellation?.Cancel();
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
        bool hidden = showHidden, system = showSystem;
        searchRunning = true;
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
            bool queued = false;
            void Publish(SearchBatch batch)
            {
                lock (publishGate)
                {
                    latest = batch;
                    if (queued) return;
                    queued = true;
                }
                Dispatcher.BeginInvoke(() =>
                {
                    SearchBatch current;
                    lock (publishGate) { current = latest!; latest = null; queued = false; }
                    if (closing || token.IsCancellationRequested || version != searchVersion || rightPath != scope) return;
                    ApplySearchBatch(current);
                });
            }
            await index.SearchAsync(scope, text, hidden, system, Publish, token);
            await Dispatcher.InvokeAsync(() => { });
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
    private void ApplySearchBatch(SearchBatch batch)
    {
        rightEntries = batch.Entries;
        skippedRightEntries = batch.Unavailable;
        ApplySort();
        string count = $"{batch.Entries.Length:N0} Treffer · {batch.Directories:N0} Ordner";
        SearchStatus.Text = batch.Finished
            ? count + (batch.Unavailable > 0 ? $" · {batch.Unavailable:N0} Bereiche ungeprüft / nicht erreichbar" : " · Suche abgeschlossen")
            : count + (batch.Verifying ? " · Indexdaten, Aktualität wird geprüft …" : " · Weitere Bereiche werden durchsucht …");
        RightEmpty.Text = batch.Finished ? batch.Unavailable > 0 ? "Keine Treffer in den erreichbaren Bereichen" : "Keine Treffer" : "Suche läuft …";
        RightEmpty.Visibility = Contents.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateSearchColumn()
    {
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
    private void ClearSearch_Click(object sender, RoutedEventArgs e) => SearchInput.Clear();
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
        var index = await Task.Run(EnsureSearchIndex);
        indexPaused = true;
        index.Configure(indexLimitMb * 1024L * 1024, true);
        await Task.Run(index.Clear);
        if (closing) return;
        if (rebuild)
        {
            await Task.Run(index.Dispose);
            searchIndex = null;
            indexPaused = false;
            StartSearchIndexing();
        }
        SaveSettings();
        if (rebuild && SearchActive) QueueRightSearch();
        else if (SearchActive) SearchStatus.Text = "Indexcache gelöscht. Die nächste Suche erfasst benötigte Bereiche erneut.";
    }
}
