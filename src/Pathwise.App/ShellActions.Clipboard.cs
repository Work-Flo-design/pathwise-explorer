using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace Pathwise.App;

internal static partial class ShellActions
{
    private static readonly Guid shellUiObject = new("3981E225-F559-11D3-8E3A-00C04F6837D5");

    internal static Task<bool> PasteShellObjectsAsync(string destination, nint owner) => PasteShellObjectsAsync(destination, owner, () =>
    {
        Marshal.ThrowExceptionForHR(OleGetClipboard(out var data));
        return data;
    });

    private static Task<bool> PasteShellObjectsAsync(string destination, nint owner, Func<IDataObject> getData) => StaAsync(() =>
    {
        Marshal.ThrowExceptionForHR(OleInitialize(0));
        IDataObject? clipboard = null;
        IShellItem? folder = null;
        IFileOperation? operation = null;
        try
        {
            clipboard = getData();
            var itemId = typeof(IShellItem).GUID;
            Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(destination, 0, ref itemId, out folder));
            operation = (IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09"), true)!)!;
            if (owner != 0) operation.SetOwnerWindow(owner);
            operation.SetOperationFlags(0x40u | 0x20000000u);
            nint source = Marshal.GetIUnknownForObject(clipboard);
            try
            {
                operation.CopyItems(source, folder);
                operation.PerformOperations();
                operation.GetAnyOperationsAborted(out bool aborted);
                return !aborted;
            }
            finally { Marshal.Release(source); }
        }
        finally
        {
            if (operation != null) Marshal.ReleaseComObject(operation);
            if (folder != null) Marshal.ReleaseComObject(folder);
            if (clipboard != null) Marshal.ReleaseComObject(clipboard);
            OleUninitialize();
        }
    });

    private static T OpenShellUiObject<T>(string path) where T : class
    {
        var itemId = typeof(IShellItem).GUID;
        Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(path, 0, ref itemId, out var item));
        try
        {
            var handler = shellUiObject;
            var objectId = typeof(T).GUID;
            item.BindToHandler(0, ref handler, ref objectId, out nint pointer);
            try { return (T)Marshal.GetObjectForIUnknown(pointer); }
            finally { Marshal.Release(pointer); }
        }
        finally { Marshal.ReleaseComObject(item); }
    }

    [DllImport("ole32.dll", ExactSpelling = true)]
    private static extern int OleGetClipboard(out IDataObject data);

    [DllImport("ole32.dll", ExactSpelling = true)]
    private static extern int OleInitialize(nint reserved);

    [DllImport("ole32.dll", ExactSpelling = true)]
    private static extern void OleUninitialize();

}
