using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunRecycleBinChecksAsync(string fixture, Action<bool, string> check)
    {
        var bin = Locations.Items.OfType<TreeViewItem>().Single(n => n.Tag is string tag && tag == RecycleBinTag);
        check(sourceKeys[bin] == "recyclebin" && !bin.HasItems, "Recycle Bin is an independent reorderable source without filesystem children");
        check(await WindowsIcons.NavigationAsync(null, RecycleBinNamespace) != null, "Windows supplies the native Recycle Bin icon");
        await NavigateAsync(fixture);
        var previous = new TreeViewItem { Header = "Recycle Bin fixture", Tag = fixture };
        Locations.Items.Insert(0, previous);
        suppressTreeSelection = true;
        try { previous.IsSelected = true; } finally { suppressTreeSelection = false; }
        var middle = Folders.ItemsSource;
        var right = Contents.ItemsSource;
        var opener = recycleBinOpener;
        var oldOrder = sourceOrder;
        var sources = Locations.Items.OfType<TreeViewItem>().Where(sourceKeys.ContainsKey).ToArray();
        int index = Array.IndexOf(sources, bin);
        var neighbor = sources[index > 0 ? index - 1 : index + 1];
        bool originallyAfter = index > 0;
        int opens = 0;
        void MouseEvent(RoutedEvent routedEvent) => bin.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = routedEvent, Source = bin });
        try
        {
            recycleBinOpener = _ => { opens++; return Task.CompletedTask; };
            bin.IsSelected = true;
            check(opens == 0 && ReferenceEquals(Locations.SelectedItem, bin) && history.Current == fixture && ReferenceEquals(middle, Folders.ItemsSource) && ReferenceEquals(right, Contents.ItemsSource), "Single Recycle Bin selection leaves the native window closed and preserves both panes");
            MouseEvent(Mouse.PreviewMouseDownEvent);
            check(opens == 0 && canStartDrag && ReferenceEquals(sourceDragCandidate, bin), "Pressing an already selected Recycle Bin permits source dragging without opening");
            check(ReorderSource(bin, neighbor, !originallyAfter) && opens == 0 && ReferenceEquals(Locations.SelectedItem, bin) && history.Current == fixture, "Reordering the selected Recycle Bin does not open a window or navigate");
            MouseEvent(Mouse.PreviewMouseUpEvent);
            check(opens == 0 && !canStartDrag, "Releasing the mouse after Recycle Bin reorder does not open the native window");
            MouseEvent(Control.MouseDoubleClickEvent);
            check(opens == 1 && ReferenceEquals(Locations.SelectedItem, previous), "Double-click opens the Recycle Bin and restores previous selection");
            bin.IsSelected = true;
            MouseEvent(Control.MouseDoubleClickEvent);
            check(opens == 2, "Recycle Bin double-click can be repeated");
            bin.IsSelected = true;
            var menu = BuildContextMenu(Locations);
            check(opens == 2 && menu.Items.Count == 1 && (string)((MenuItem)menu.Items[0]).Header == "Öffnen", "Recycle Bin context selection does not launch and offers only Open");
            check(SelectedEntries(Locations).Length == 0 && ContainerPath(Locations) == null && DropDestination(Locations, bin) == null, "Recycle Bin is excluded from filesystem commands and incoming file drops");
            ((MenuItem)menu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            check(opens == 3 && ReferenceEquals(Locations.SelectedItem, previous), "Recycle Bin context Open restores previous selection");
            bin.IsSelected = true;
            bin.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(this)!, Environment.TickCount, Key.Enter) { RoutedEvent = Keyboard.PreviewKeyDownEvent, Source = bin });
            check(opens == 4 && ReferenceEquals(Locations.SelectedItem, previous), "Enter still opens the selected Recycle Bin");
            recycleBinOpener = _ => throw new System.ComponentModel.Win32Exception(5);
            bin.IsSelected = true;
            MouseEvent(Control.MouseDoubleClickEvent);
            check(Status.Text.StartsWith("Windows-Papierkorb konnte nicht") && ReferenceEquals(Locations.SelectedItem, previous) && history.Current == fixture, "Recycle Bin launch failures are reported without closing or navigating the app");
        }
        finally
        {
            recycleBinOpener = opener;
            ReorderSource(bin, neighbor, originallyAfter);
            sourceOrder = oldOrder;
            sourceDragCandidate = null;
            canStartDrag = false;
            Locations.Items.Remove(previous);
        }
        if (Environment.GetCommandLineArgs().Contains("--test-recycle-bin-open"))
        {
            await ShellActions.OpenRecycleBinAsync(new System.Windows.Interop.WindowInteropHelper(Host).Handle);
            check(true, "Windows accepts the real native Recycle Bin open request");
        }
    }
}
