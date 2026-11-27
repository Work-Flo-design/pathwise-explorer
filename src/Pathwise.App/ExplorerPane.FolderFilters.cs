using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private CancellationTokenSource? middleFilterCancellation, rightFilterCancellation;
    private readonly SemaphoreSlim folderFilterSlots = new(2);
    private readonly HashSet<string> middleEmptyPaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> rightEmptyPaths = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<BrowserEntry>? rightFilterSnapshot;
    private bool rightFilterEnabled;
    internal Task MiddleFilterTask { get; private set; } = Task.CompletedTask;
    internal Task RightFilterTask { get; private set; } = Task.CompletedTask;

    private static void SetFilterCaption(CheckBox filter, int count, bool pending)
    {
        PaneHeaderPanel.SetHiddenCount(filter, count);
        PaneHeaderPanel.SetFilterPending(filter, pending);
        (filter.Parent as PaneHeaderPanel)?.InvalidateMeasure();
    }

    private void FolderFilter_Changed(object sender, RoutedEventArgs e)
    {
        if (!ready) return;
        if (ReferenceEquals(sender, MiddleFileFilter)) StartMiddleFilter();
        else ApplySort();
    }

    private static (HashSet<string> Empty, int Unknown) FindEmptyBranches(IEnumerable<BrowserEntry> entries, CancellationToken token, bool hidden, bool system)
    {
        var empty = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int unknown = 0;
        foreach (var entry in entries.Where(e => e.IsDirectory && !e.IsParent))
        {
            token.ThrowIfCancellationRequested();
            switch (FolderFilePresence.Probe(entry.FullPath, token, showHidden: hidden, showSystem: system))
            {
                case FilePresence.Empty: empty.Add(entry.FullPath); break;
                case FilePresence.Unknown: unknown++; break;
            }
        }
        return (empty, unknown);
    }

    private async Task<(HashSet<string> Empty, int Unknown)> ScanBranchesAsync(IEnumerable<BrowserEntry> entries, CancellationToken token)
    {
        bool hidden = showHidden, system = showSystem;
        await folderFilterSlots.WaitAsync(token);
        try { return await Task.Run(() => FindEmptyBranches(entries, token, hidden, system), token); }
        finally { folderFilterSlots.Release(); }
    }

    private static string FilterResult(int count, int unknown) =>
        $"{count:N0} leere Zweige ausgeblendet" + (unknown > 0 ? $" · {unknown:N0} nicht prüfbar" : "");

    private void StartMiddleFilter()
    {
        middleFilterCancellation?.Cancel();
        middleEmptyPaths.Clear();
        var source = Folders.ItemsSource;
        SetFilterCaption(MiddleFileFilter, 0, source != null && MiddleFileFilter.IsChecked == true);
        if (source == null) return;
        var view = CollectionViewSource.GetDefaultView(source);
        bool enabled = MiddleFileFilter.IsChecked == true;
        suppressFolderSelection = true;
        try { view.Filter = enabled ? item => item is not BrowserEntry entry || entry.IsParent || !middleEmptyPaths.Contains(entry.FullPath) : null; }
        finally { suppressFolderSelection = false; }
        MiddleFilterStatus.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        if (!enabled) { MiddleFilterTask = Task.CompletedTask; return; }
        MiddleFilterStatus.Text = "Ordner werden geprüft …";
        var cancellation = new CancellationTokenSource();
        middleFilterCancellation = cancellation;
        MiddleFilterTask = RunMiddleFilterAsync(source, ((IEnumerable)source).OfType<BrowserEntry>().ToArray(), cancellation);
    }

    private async Task RunMiddleFilterAsync(IEnumerable source, BrowserEntry[] entries, CancellationTokenSource cancellation)
    {
        try
        {
            var result = await ScanBranchesAsync(entries, cancellation.Token);
            if (closing || cancellation.IsCancellationRequested || !ReferenceEquals(source, Folders.ItemsSource)) return;
            string? selected = (Folders.SelectedItem as BrowserEntry)?.FullPath;
            middleEmptyPaths.UnionWith(result.Empty);
            suppressFolderSelection = true;
            try { CollectionViewSource.GetDefaultView(source).Refresh(); }
            finally { suppressFolderSelection = false; }
            MiddleFilterStatus.Text = FilterResult(result.Empty.Count, result.Unknown);
            SetFilterCaption(MiddleFileFilter, result.Empty.Count, false);
            if (selected != null && result.Empty.Contains(selected)) await ClearFolderPreviewAsync();
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(middleFilterCancellation, cancellation)) middleFilterCancellation = null;
            cancellation.Dispose();
        }
    }

    private void EnsureRightFilter()
    {
        bool enabled = RightFileFilter.IsChecked == true;
        if (ReferenceEquals(rightFilterSnapshot, rightEntries) && rightFilterEnabled == enabled) return;
        rightFilterCancellation?.Cancel();
        rightEmptyPaths.Clear();
        rightFilterSnapshot = rightEntries;
        rightFilterEnabled = enabled;
        SetFilterCaption(RightFileFilter, 0, enabled);
        RightEmpty.Text = enabled ? "Keine Einträge für diesen Filter" : rightPath == null ? "Noch keine Ordner im Schnellzugriff angeheftet." : "Dieser Ordner ist leer";
        RightFilterStatus.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        if (!enabled) { RightFilterTask = Task.CompletedTask; return; }
        RightFilterStatus.Text = "Ordner werden geprüft …";
        var cancellation = new CancellationTokenSource();
        rightFilterCancellation = cancellation;
        RightFilterTask = RunRightFilterAsync(rightEntries, cancellation);
    }

    private async Task RunRightFilterAsync(IReadOnlyList<BrowserEntry> snapshot, CancellationTokenSource cancellation)
    {
        try
        {
            var result = await ScanBranchesAsync(snapshot, cancellation.Token);
            if (closing || cancellation.IsCancellationRequested || !ReferenceEquals(snapshot, rightEntries)) return;
            rightEmptyPaths.UnionWith(result.Empty);
            SetFilterCaption(RightFileFilter, result.Empty.Count, false);
            ApplySort();
            UpdateSummary();
            RightFilterStatus.Text = FilterResult(result.Empty.Count, result.Unknown);
            RightEmpty.Text = "Keine Einträge für diesen Filter";
            RightEmpty.Visibility = Contents.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(rightFilterCancellation, cancellation)) rightFilterCancellation = null;
            cancellation.Dispose();
        }
    }
}
