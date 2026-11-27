using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private const string SourceFormat = "Pathwise.SourceOrder.v1";
    private readonly string sourceDragSession = Guid.NewGuid().ToString("N");
    private readonly Dictionary<TreeViewItem, string> sourceKeys = [];
    private string[] sourceOrder = [];
    private TreeViewItem? sourceDragCandidate;

    private void AddSource(TreeViewItem node, string key, int? index = null)
    {
        node.Style = (Style)Application.Current.Resources[typeof(TreeViewItem)];
        sourceKeys[node] = key;
        if (index is int position) Locations.Items.Insert(position, node); else Locations.Items.Add(node);
        ApplySourceOrder();
    }
    private void ApplySourceOrder()
    {
        if (sourceOrder.Length == 0) return;
        var rank = sourceOrder.Select((key, index) => (key, index)).GroupBy(x => x.key, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().index, StringComparer.OrdinalIgnoreCase);
        var nodes = Locations.Items.OfType<TreeViewItem>().OrderBy(n => sourceKeys.TryGetValue(n, out var key) && rank.TryGetValue(key, out int order) ? order : int.MaxValue).ToArray();
        var selectedNode = Locations.SelectedItem as TreeViewItem;
        suppressTreeSelection = true;
        try
        {
            for (int index = 0; index < nodes.Length; index++)
            {
                var node = nodes[index];
                if (ReferenceEquals(Locations.Items[index], node)) continue;
                bool selected = node.IsSelected;
                Locations.Items.Remove(node); Locations.Items.Insert(index, node);
                if (selected) node.IsSelected = true;
            }
            if (selectedNode != null && !ReferenceEquals(Locations.SelectedItem, selectedNode)) { selectedNode.IsSelected = false; selectedNode.IsSelected = true; }
        }
        finally { suppressTreeSelection = false; }
    }
    private bool ReorderSource(TreeViewItem source, TreeViewItem target, bool after)
    {
        if (ReferenceEquals(source, target) || !sourceKeys.ContainsKey(source) || !sourceKeys.ContainsKey(target) || !Locations.Items.Contains(source) || !Locations.Items.Contains(target)) return false;
        var selectedNode = Locations.SelectedItem as TreeViewItem;
        suppressTreeSelection = true;
        try
        {
            Locations.Items.Remove(source);
            int index = Locations.Items.IndexOf(target) + (after ? 1 : 0);
            Locations.Items.Insert(index, source);
            if (selectedNode != null) { selectedNode.IsSelected = false; selectedNode.IsSelected = true; }
        }
        finally { suppressTreeSelection = false; }
        sourceOrder = Locations.Items.OfType<TreeViewItem>().Where(sourceKeys.ContainsKey).Select(n => sourceKeys[n]).ToArray();
        Status.Text = "Reihenfolge der Quellen geändert. Es wurden keine Dateien verändert.";
        return true;
    }
    private TreeViewItem? SourceFromData(IDataObject data)
    {
        try
        {
            if (!data.GetDataPresent(SourceFormat, false) || data.GetData(SourceFormat, false) is not string ticket || !ticket.StartsWith(sourceDragSession + "\n", StringComparison.Ordinal)) return null;
            string key = ticket[(sourceDragSession.Length + 1)..];
            return sourceKeys.FirstOrDefault(pair => pair.Value == key && Locations.Items.Contains(pair.Key)).Key;
        }
        catch (System.Runtime.InteropServices.ExternalException) { return null; }
    }
    private TreeViewItem? SourceDropTarget(DependencyObject? original)
    {
        var node = ClosestContainer<TreeViewItem>(original);
        while (node != null)
        {
            if (sourceKeys.ContainsKey(node) && Locations.Items.Contains(node)) return node;
            node = ItemsControl.ItemsControlFromItemContainer(node) as TreeViewItem;
        }
        return null;
    }
    private void SourceDragOver(DragEventArgs e)
    {
        var source = SourceFromData(e.Data);
        var target = SourceDropTarget(e.OriginalSource as DependencyObject);
        e.Effects = source != null && target != null && !ReferenceEquals(source, target) ? DragDropEffects.Move : DragDropEffects.None;
        if (e.Effects != DragDropEffects.None)
        {
            var header = target!.Template.FindName("PART_Header", target) as FrameworkElement;
            bool after = header != null && e.GetPosition(header).Y >= header.ActualHeight / 2;
            Status.Text = (after ? "Quelle nach „" : "Quelle vor „") + target.Header + "“ einordnen – keine Dateiaktion";
        }
    }
    private void SourceDrop(DragEventArgs e)
    {
        e.Effects = DragDropEffects.None;
        var source = SourceFromData(e.Data);
        var target = SourceDropTarget(e.OriginalSource as DependencyObject);
        if (source == null || target == null) return;
        var header = target.Template.FindName("PART_Header", target) as FrameworkElement;
        bool after = header != null && e.GetPosition(header).Y >= header.ActualHeight / 2;
        if (ReorderSource(source, target, after)) e.Effects = DragDropEffects.Move;
    }

    private void InitializeColumnMetrics()
    {
        if (Contents.View is not GridView view) return;
        void Update()
        {
            double width = view.Columns.Sum(column => double.IsNaN(column.Width) ? column.ActualWidth : column.Width) + 2;
            if (width > 2 && (double.IsNaN(ListMetrics.GetColumnsWidth(Contents)) || Math.Abs(ListMetrics.GetColumnsWidth(Contents) - width) > 0.1)) ListMetrics.SetColumnsWidth(Contents, width);
        }
        PropertyChangedEventHandler changed = (_, _) => Update();
        foreach (INotifyPropertyChanged column in view.Columns) column.PropertyChanged += changed;
        ((System.Collections.Specialized.INotifyCollectionChanged)view.Columns).CollectionChanged += (_, e) =>
        {
            if (e.OldItems != null) foreach (INotifyPropertyChanged column in e.OldItems) column.PropertyChanged -= changed;
            if (e.NewItems != null) foreach (INotifyPropertyChanged column in e.NewItems) column.PropertyChanged += changed;
            Update();
        };
        Contents.Loaded += (_, _) => Update();
        Update();
    }
    private async void SetNavigationIcon(TreeViewItem node, string? path, string? shellName = null, string? iconResource = null)
    {
        NavigationVisual.SetIcon(node, WindowsIcons.Fallback(true));
        var icon = await WindowsIcons.NavigationAsync(path, shellName, iconResource);
        if (!closing && icon != null) NavigationVisual.SetIcon(node, icon);
    }
}
