using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private TreeViewItem? quickAccessRoot;
    private readonly DispatcherTimer quickAccessTimer = new() { Interval = TimeSpan.FromSeconds(5) };
    private Task? quickAccessRefreshTask;
    private Func<Task<IReadOnlyList<BrowserEntry>>> quickAccessReader = WindowsQuickAccess.ReadAsync;
    private Func<string, bool, Task<IReadOnlyList<BrowserEntry>>> quickAccessWriter = WindowsQuickAccess.SetPinnedAsync;
    private bool quickAccessBusy;
    private int quickAccessVersion;
    private string? quickAccessError;
    private bool quickAccessViewDirty;

    private void StartQuickAccessUpdates()
    {
        if (Environment.GetCommandLineArgs().Any(a => a is "--self-test" or "--smoke-test")) return;
        quickAccessTimer.Tick += QuickAccess_Changed;
        Host.Activated += QuickAccess_Changed;
        quickAccessTimer.Start();
    }

    private void StopQuickAccessUpdates()
    {
        quickAccessTimer.Stop();
        quickAccessTimer.Tick -= QuickAccess_Changed;
        Host.Activated -= QuickAccess_Changed;
    }

    private async void QuickAccess_Changed(object? sender, EventArgs e)
    {
        if (!ready || closing || !Host.IsActive || quickAccessBusy || quickAccessRefreshTask is { IsCompleted: false }) return;
        await RefreshQuickAccessAsync(true);
    }

    private Task RefreshQuickAccessAsync(bool refreshView)
    {
        int revision = ++quickAccessVersion;
        return quickAccessRefreshTask = ReloadQuickAccessAsync(refreshView, revision);
    }

    private async Task ReloadQuickAccessAsync(bool refreshView, int revision)
    {
        try
        {
            var entries = await quickAccessReader();
            if (closing || revision != quickAccessVersion) return;
            quickAccessError = null;
            ApplyQuickAccess(entries);
            if (refreshView && quickAccessViewDirty && history.Current == null && archiveView == null && !IsLoadingView && !fileOperationBusy) await RefreshAsync(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException or NotSupportedException or ArgumentException or System.Security.SecurityException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            if (!closing && revision == quickAccessVersion)
            {
                quickAccessError = "Windows-Schnellzugriff konnte nicht aktualisiert werden: " + ex.Message;
                Status.Text = quickAccessError;
            }
        }
    }

    private bool ApplyQuickAccess(IReadOnlyList<BrowserEntry> entries)
    {
        if (favorites.Select(e => (e.FullPath, e.Name)).SequenceEqual(entries.Select(e => (e.FullPath, e.Name)))) return false;
        quickAccessViewDirty = true;
        favorites.Clear();
        favorites.AddRange(entries);
        if (quickAccessRoot == null) return true;
        var existing = quickAccessRoot.Items.OfType<TreeViewItem>().Where(n => n.Tag is string).ToDictionary(n => (string)n.Tag, StringComparer.OrdinalIgnoreCase);
        var desired = entries.Select(entry =>
        {
            if (!existing.TryGetValue(entry.FullPath, out var node)) return CreateNode(entry.Name, entry.FullPath);
            node.Header = entry.Name;
            return node;
        }).ToArray();
        bool previousSuppression = suppressTreeSelection;
        suppressTreeSelection = true;
        try
        {
            foreach (var old in quickAccessRoot.Items.OfType<TreeViewItem>().Where(n => !desired.Contains(n)).ToArray()) quickAccessRoot.Items.Remove(old);
            for (int i = 0; i < desired.Length; i++)
            {
                var node = desired[i];
                if (i < quickAccessRoot.Items.Count && ReferenceEquals(quickAccessRoot.Items[i], node)) continue;
                bool selected = node.IsSelected;
                quickAccessRoot.Items.Remove(node);
                quickAccessRoot.Items.Insert(i, node);
                if (selected) node.IsSelected = true;
            }
        }
        finally { suppressTreeSelection = previousSuppression; }
        return true;
    }

    private bool IsQuickAccessPinned(string path) => favorites.Any(e => InteractionRules.SamePath(e.FullPath, path));

    private async Task SetQuickAccessPinnedAsync(BrowserEntry entry, bool pinned)
    {
        if (!entry.IsDirectory || entry.IsParent || !Path.IsPathFullyQualified(entry.FullPath) || quickAccessBusy) return;
        quickAccessBusy = true;
        int revision = ++quickAccessVersion;
        try
        {
            var entries = await quickAccessWriter(entry.FullPath, pinned);
            if (closing || revision != quickAccessVersion) return;
            quickAccessError = null;
            ApplyQuickAccess(entries);
            if (history.Current == null && !IsLoadingView && !fileOperationBusy) await RefreshAsync(false);
            Status.Text = pinned ? "Ordner im Windows-Schnellzugriff angeheftet." : "Ordner aus den Windows-Anheftungen gelöst.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException or NotSupportedException or ArgumentException or System.Security.SecurityException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            if (!closing) Status.Text = "Schnellzugriff-Aktion nicht abgeschlossen: " + ex.Message;
        }
        finally { quickAccessBusy = false; }
    }
}
