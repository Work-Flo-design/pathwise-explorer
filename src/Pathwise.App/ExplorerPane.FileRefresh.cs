using System.IO;
using System.Windows.Threading;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private readonly Dictionary<string, FileSystemWatcher> visibleFolderWatchers = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> foldersChanged = new(StringComparer.OrdinalIgnoreCase);
    private DispatcherTimer? folderRefreshTimer;

    private void WatchVisibleFolders()
    {
        var paths = new[] { history.Current, rightPath }.OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string old in visibleFolderWatchers.Keys.Where(path => !paths.Contains(path)).ToArray())
        {
            visibleFolderWatchers[old].Dispose();
            visibleFolderWatchers.Remove(old);
            foldersChanged.Remove(old);
        }
        foreach (string path in paths.Where(path => !visibleFolderWatchers.ContainsKey(path)))
        {
            FileSystemWatcher? watcher = null;
            try
            {
                watcher = new FileSystemWatcher(path) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName };
                var source = watcher;
                void Changed(object sender, EventArgs args) => Dispatcher.BeginInvoke(() => QueueFolderRefresh(path, source));
                watcher.Created += Changed;
                watcher.Deleted += Changed;
                watcher.Renamed += Changed;
                watcher.Error += Changed;
                watcher.EnableRaisingEvents = true;
                visibleFolderWatchers.Add(path, watcher);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
                or System.ComponentModel.Win32Exception or PlatformNotSupportedException)
            {
                watcher?.Dispose(); // File operations still refresh explicitly on providers without notifications.
            }
        }
    }

    private void QueueFolderRefresh(string path, FileSystemWatcher source)
    {
        if (closing || archiveView != null || !visibleFolderWatchers.TryGetValue(path, out var current)
            || !ReferenceEquals(source, current)) return;
        foldersChanged.Add(path);
        folderRefreshTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background,
            RefreshChangedFolders, Dispatcher);
        folderRefreshTimer.Stop();
        folderRefreshTimer.Start();
    }

    private async void RefreshChangedFolders(object? sender, EventArgs e)
    {
        if (IsLoadingView || Host.HasRunningFileOperation) return;
        folderRefreshTimer!.Stop();
        if (SearchActive) return;
        var parents = new HashSet<string>(foldersChanged, StringComparer.OrdinalIgnoreCase);
        foldersChanged.Clear();
        if (parents.Count > 0) await RefreshAffectedLocationsAsync(parents);
    }

    private void StopWatchingVisibleFolders()
    {
        folderRefreshTimer?.Stop();
        foreach (var watcher in visibleFolderWatchers.Values) watcher.Dispose();
        visibleFolderWatchers.Clear();
        foldersChanged.Clear();
    }

    private async Task RefreshAfterExtractionAsync(string destination)
    {
        if (!Directory.Exists(destination)) return;
        string path = Path.GetFullPath(destination);
        var affected = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { path };
        if (Path.GetDirectoryName(path) is { } parent) affected.Add(parent);
        await RefreshAffectedLocationsAsync(affected);
        await Host.RefreshSiblingAsync(this, affected);
    }
}
