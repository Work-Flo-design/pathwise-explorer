using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Pathwise.App;

public partial class MainWindow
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
        int opens = 0;
        try
        {
            recycleBinOpener = _ => { opens++; return Task.CompletedTask; };
            bin.IsSelected = true;
            check(opens == 1 && ReferenceEquals(Locations.SelectedItem, previous) && history.Current == fixture && ReferenceEquals(middle, Folders.ItemsSource) && ReferenceEquals(right, Contents.ItemsSource), "Recycle Bin selection dispatches a native-window request without changing panes or navigation");
            bin.IsSelected = true;
            check(opens == 2, "Recycle Bin can be activated repeatedly");
            suppressRecycleBinOpen = true;
            try { bin.IsSelected = true; } finally { suppressRecycleBinOpen = false; }
            var menu = BuildContextMenu(Locations);
            check(opens == 2 && menu.Items.Count == 1 && (string)((MenuItem)menu.Items[0]).Header == "Öffnen", "Recycle Bin context selection does not launch and offers only Open");
            check(SelectedEntries(Locations).Length == 0 && ContainerPath(Locations) == null && DropDestination(Locations, bin) == null, "Recycle Bin is excluded from filesystem commands and incoming file drops");
            ((MenuItem)menu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            check(opens == 3 && ReferenceEquals(Locations.SelectedItem, previous), "Recycle Bin context Open restores previous selection");
            recycleBinOpener = _ => throw new System.ComponentModel.Win32Exception(5);
            bin.IsSelected = true;
            check(Status.Text.StartsWith("Windows-Papierkorb konnte nicht") && ReferenceEquals(Locations.SelectedItem, previous) && history.Current == fixture, "Recycle Bin launch failures are reported without closing or navigating the app");
        }
        finally
        {
            recycleBinOpener = opener;
            Locations.Items.Remove(previous);
        }
        if (Environment.GetCommandLineArgs().Contains("--test-recycle-bin-open"))
        {
            await ShellActions.OpenRecycleBinAsync(new System.Windows.Interop.WindowInteropHelper(this).Handle);
            check(true, "Windows accepts the real native Recycle Bin open request");
        }
    }
}
