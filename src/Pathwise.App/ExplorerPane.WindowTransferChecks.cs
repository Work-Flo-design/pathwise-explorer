using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private static DataObject FileDragData(IEnumerable<BrowserEntry> entries) =>
        new(DataFormats.FileDrop, entries.Select(e => e.FullPath).ToArray());

    internal static Task CheckWindowTransfersAsync(ExplorerPane source, ExplorerPane target)
    {
        if (!App.IsSessionProbe) throw new InvalidOperationException();
        return CheckTransfersAsync(source, target, Path.Combine(App.ProbeData, "window-transfer-fixture"));
    }

    private static async Task CheckTransfersAsync(ExplorerPane source, ExplorerPane target, string root)
    {
        string from = Path.Combine(root, "from"), to = Path.Combine(root, "to");
        Directory.CreateDirectory(from); Directory.CreateDirectory(to);
        foreach (string name in new[] { "copy.txt", "move.txt", "move-default.txt", "link.txt" }) File.WriteAllText(Path.Combine(from, name), name);
        source.SearchInput.Clear(); target.SearchInput.Clear();
        await source.NavigateAsync(from);
        await target.NavigateAsync(to);
        if (source.rightPath == target.rightPath) throw new InvalidOperationException("Window navigation is not independent.");
        foreach (var (name, key, effect) in new[]
        {
            ("copy.txt", DragDropKeyStates.ControlKey, DragDropEffects.Copy),
            ("move.txt", DragDropKeyStates.ShiftKey, DragDropEffects.Move),
            ("move-default.txt", (DragDropKeyStates)0, DragDropEffects.Move),
            ("link.txt", DragDropKeyStates.AltKey, DragDropEffects.Link)
        })
        {
            var selected = source.Contents.Items.OfType<BrowserEntry>().Single(e => e.Name == name);
            source.Contents.SelectedItem = selected;
            var data = FileDragData(source.SelectedEntries(source.Contents));
            CheckShellFileList(data, selected.FullPath);
            using (var feedback = new FileDragFeedback(source.Contents, selected))
            using (feedback.CreateCursor(effect)) { }
            DragEventArgs Args(RoutedEvent routed) => (DragEventArgs)Activator.CreateInstance(typeof(DragEventArgs),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
                new object[] { data, key | DragDropKeyStates.LeftMouseButton, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link, target.Contents, new Point(8, 8) }, null)!;
            var over = Args(DragDrop.DragOverEvent); over.RoutedEvent = DragDrop.DragOverEvent;
            target.Contents.RaiseEvent(over);
            if (over.Effects != effect) throw new InvalidOperationException("Wrong cross-window modifier effect: " + name + " " + over.Effects);
            var drop = Args(DragDrop.DropEvent); drop.RoutedEvent = DragDrop.DropEvent;
            target.Contents.RaiseEvent(drop);
            string destination = Path.Combine(to, name);
            if (effect == DragDropEffects.Link)
            {
                string shortcut = Directory.EnumerateFiles(to, "*.lnk").Single();
                if (!File.Exists(shortcut) || !InteractionRules.SamePath(await ShellActions.ReadShortcutTargetAsync(shortcut), selected.FullPath))
                    throw new InvalidOperationException("Cross-window shortcut target is incorrect.");
            }
            else if (!File.Exists(destination) || File.ReadAllText(destination) != name)
                throw new InvalidOperationException("Cross-window transfer failed: " + name);
            if (effect == DragDropEffects.Move)
            {
                if (File.Exists(selected.FullPath)) throw new InvalidOperationException("Move retained the source.");
                if (source.Host == target.Host && source.Contents.Items.OfType<BrowserEntry>().Any(e => e.Name == name))
                    throw new InvalidOperationException("The source half still shows the moved file.");
                var logical = data.GetData("Logical Performed DropEffect") as MemoryStream;
                var performed = data.GetData("Performed DropEffect") as MemoryStream;
                if (logical == null || performed == null || BitConverter.ToInt32(logical.ToArray()) != 2 || BitConverter.ToInt32(performed.ToArray()) != 0)
                    throw new InvalidOperationException("Shell optimized-move acknowledgement is incorrect.");
            }
            else if (!File.Exists(selected.FullPath)) throw new InvalidOperationException("Copy/link removed the source.");
            await source.RefreshAsync(false);
        }
    }
    private static void CheckShellFileList(DataObject data, string expected)
    {
        // Verify the actual OLE CF_HDROP payload that Windows Explorer exchanges.
        var format = new FORMATETC { cfFormat = 15, dwAspect = DVASPECT.DVASPECT_CONTENT, lindex = -1, tymed = TYMED.TYMED_HGLOBAL };
        var native = (System.Runtime.InteropServices.ComTypes.IDataObject)data;
        if (native.QueryGetData(ref format) != 0) throw new InvalidOperationException("CF_HDROP unavailable.");
        native.GetData(ref format, out var medium);
        try
        {
            uint length = DragQueryFile(medium.unionmember, 0, null, 0);
            var text = new StringBuilder(checked((int)length + 1));
            DragQueryFile(medium.unionmember, 0, text, (uint)text.Capacity);
            if (!InteractionRules.SamePath(text.ToString(), expected)) throw new InvalidOperationException("Native file list changed its path.");
        }
        finally { ReleaseStgMedium(ref medium); }
    }
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("shell32.dll", EntryPoint = "DragQueryFileW", CharSet = CharSet.Unicode)]
    private static extern uint DragQueryFile(IntPtr drop, uint index, StringBuilder? name, uint capacity);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("ole32.dll")]
    private static extern void ReleaseStgMedium(ref STGMEDIUM medium);
}
