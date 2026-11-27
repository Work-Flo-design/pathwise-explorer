using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private const string RecycleBinTag = "@recyclebin";
    private const string RecycleBinNamespace = "::{645FF040-5081-101B-9F08-00AA002F954E}";
    private TreeViewItem? recycleBinPreviousSelection;
    private bool recycleBinOpening;
    private Func<nint, Task> recycleBinOpener = ShellActions.OpenRecycleBinAsync;

    private void AddRecycleBinSource()
    {
        var node = new TreeViewItem
        {
            Header = "Papierkorb", Tag = RecycleBinTag,
            ToolTip = "Doppelklick oder Enter: Windows-Papierkorb öffnen. Ziehen: Reihenfolge ändern."
        };
        node.MouseDoubleClick += async (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left || dragInProgress || ClosestContainer<TreeViewItem>(e.OriginalSource as DependencyObject) != node) return;
            e.Handled = true;
            await OpenRecycleBinAsync();
        };
        node.PreviewKeyDown += async (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            await OpenRecycleBinAsync();
        };
        SetNavigationIcon(node, null, RecycleBinNamespace);
        AddSource(node, "recyclebin");
    }

    private async Task OpenRecycleBinAsync()
    {
        if (recycleBinOpening) return;
        recycleBinOpening = true;
        try
        {
            await recycleBinOpener(new WindowInteropHelper(Host).Handle);
            if (!closing) Status.Text = "Windows-Papierkorb geöffnet.";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or System.Runtime.InteropServices.ExternalException or IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            if (!closing) Status.Text = "Windows-Papierkorb konnte nicht geöffnet werden: " + ex.Message;
        }
        finally
        {
            recycleBinOpening = false;
            if (!closing && Locations.SelectedItem is TreeViewItem { Tag: RecycleBinTag } node)
            {
                suppressTreeSelection = true;
                try
                {
                    node.IsSelected = false;
                    if (recycleBinPreviousSelection != null) recycleBinPreviousSelection.IsSelected = true;
                }
                finally { suppressTreeSelection = false; }
            }
        }
    }
}
