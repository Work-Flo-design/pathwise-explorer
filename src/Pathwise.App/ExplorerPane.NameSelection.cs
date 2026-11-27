using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private readonly Dictionary<FrameworkElement, NamePrefixSearch> nameSearches = [];

    private void InitializeNameSelection()
    {
        foreach (var pane in new FrameworkElement[] { Locations, Folders, Contents })
        {
            nameSearches[pane] = new();
            ((ItemsControl)pane).IsTextSearchEnabled = false;
            pane.PreviewTextInput += Pane_NameTextInput;
            pane.PreviewMouseDown += (_, _) => nameSearches[pane].Reset();
            pane.LostKeyboardFocus += (_, e) =>
            {
                if (e.NewFocus is not DependencyObject next || !pane.IsAncestorOf(next))
                    nameSearches[pane].Reset();
            };
            pane.PreviewKeyDown += (_, e) =>
            {
                if (e.Key is Key.Escape or Key.Enter or Key.Left or Key.Right or Key.Up or Key.Down
                    or Key.Home or Key.End or Key.PageUp or Key.PageDown)
                    nameSearches[pane].Reset();
            };
        }
    }

    private void Pane_NameTextInput(object sender, TextCompositionEventArgs e)
    {
        var pane = (FrameworkElement)sender;
        if (e.Handled || !pane.IsKeyboardFocusWithin
            || ClosestContainer<TextBoxBase>(e.OriginalSource as DependencyObject) != null) return;
        var modifiers = Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt);
        if (modifiers is ModifierKeys.Control or ModifierKeys.Alt) return; // AltGr text remains possible.
        if (string.IsNullOrEmpty(e.Text) || e.Text.Any(char.IsControl)) return;
        e.Handled = true;
        SelectNamePrefix(pane, e.Text, Environment.TickCount64);
    }

    private bool SelectNamePrefix(FrameworkElement pane, string text, long timestamp)
    {
        if (closing || fileOperationBusy || (pane == Contents && IsLoadingView)
            || (pane == Folders && navigationCancellation != null)) return false;
        if (pane is ListView list)
        {
            var entries = list.Items.OfType<BrowserEntry>().Where(e => !e.IsParent).ToArray();
            int index = nameSearches[pane].Type(entries.Select(e => e.Name).ToArray(), text, timestamp,
                pane == Contents ? rightPath : history.Current);
            if (index < 0) return false;
            var entry = entries[index];
            list.UnselectAll();
            list.SelectedItem = entry;
            list.ScrollIntoView(entry);
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
            {
                if (!closing && list.IsKeyboardFocusWithin && ReferenceEquals(list.SelectedItem, entry)
                    && list.ItemContainerGenerator.ContainerFromItem(entry) is ListViewItem row) row.Focus();
            });
            return true;
        }
        if (pane == Locations)
        {
            var nodes = VisibleTreeNodes(Locations.Items).ToArray();
            int index = nameSearches[pane].Type(nodes.Select(n => n.Header?.ToString() ?? "").ToArray(), text, timestamp, "@tree");
            if (index < 0) return false;
            var node = nodes[index];
            node.IsSelected = true;
            node.BringIntoView();
            if (Locations.IsKeyboardFocusWithin) node.Focus();
            return true;
        }
        return false;
    }

    private static IEnumerable<TreeViewItem> VisibleTreeNodes(ItemCollection items)
    {
        foreach (var node in items.OfType<TreeViewItem>())
        {
            if (node.Visibility != Visibility.Visible || node.Tag is "@placeholder") continue;
            yield return node;
            if (node.IsExpanded)
                foreach (var child in VisibleTreeNodes(node.Items)) yield return child;
        }
    }
}
