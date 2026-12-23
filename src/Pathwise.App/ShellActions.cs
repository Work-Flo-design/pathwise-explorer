using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using Pathwise.Core;

namespace Pathwise.App;

internal static partial class ShellActions
{
    public static Task<bool> TransferAsync(string[] sources, string destination, TransferAction action, nint owner, bool test = false) => StaAsync(() =>
    {
        if (action is not (TransferAction.Copy or TransferAction.Move or TransferAction.Link)) throw new ArgumentOutOfRangeException(nameof(action));
        ValidateMutablePaths(sources);
        destination = Path.GetFullPath(destination);
        foreach (var source in sources)
            if (action != TransferAction.Link && Directory.Exists(source) && InteractionRules.IsInsideOrSame(destination, source)) throw new IOException("Ein Ordner kann nicht in sich selbst oder einen eigenen Unterordner übertragen werden.");
        if (action == TransferAction.Link)
        {
            foreach (var source in sources) CreateShortcut(source, destination);
            return true;
        }
        if (action == TransferAction.Move)
        {
            sources = sources.Where(p => !InteractionRules.SamePath(Path.GetDirectoryName(Path.GetFullPath(p)), destination)).ToArray();
            if (sources.Length == 0) return true;
        }
        return Operate(sources, destination, action == TransferAction.Copy ? "copy" : "move", owner, test);
    });

    public static Task<bool> DeleteAsync(string[] paths, bool permanent, nint owner, bool test = false) => StaAsync(() => Operate(paths, null, permanent ? "delete-permanent" : "delete", owner, test));
    public static Task<bool> RenameAsync(string path, string newName, nint owner) => StaAsync(() => Operate([path], newName, "rename", owner));
    public static Task<bool> NewFolderAsync(string parent, string name, nint owner) => StaAsync(() => Operate([], Path.Combine(parent, name), "new", owner));

    internal static Task<T> StaAsync<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = new Thread(() => { try { completion.SetResult(action()); } catch (Exception ex) { completion.SetException(ex); } }) { IsBackground = true };
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
        return completion.Task;
    }

    private static bool Operate(string[] sources, string? destination, string action, nint owner, bool test = false)
    {
        ValidateMutablePaths(sources);
        var operation = (IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new("3AD05575-8857-4850-9277-11B85BDB8E09"))!)!;
        var items = new List<object>();
        IShellItem Item(string path)
        {
            var iid = typeof(IShellItem).GUID;
            Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(Path.GetFullPath(path), 0, ref iid, out var item));
            items.Add(item);
            return item;
        }
        try
        {
            uint flags = action == "delete-permanent" ? 0 : 0x40u | 0x20000000u;
            if (action == "delete") flags |= 0x80000u | 0x4000u; // recycle; warn if destruction is necessary
            if (test) flags |= 0x4u | 0x10u | 0x400u | 0x100000u; // isolated, collision-free test fixtures only
            operation.SetOperationFlags(flags);
            if (owner != 0) operation.SetOwnerWindow(owner);
            IShellItem? target = action is "copy" or "move" ? Item(destination!) : null;
            var reservedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var source in sources)
            {
                var item = Item(source);
                switch (action)
                {
                    case "copy":
                        string? copyName = null;
                        if (InteractionRules.SamePath(Path.GetDirectoryName(Path.GetFullPath(source)), destination))
                        {
                            string leaf = Path.GetFileName(Path.TrimEndingDirectorySeparator(source));
                            string extension = Directory.Exists(source) ? "" : Path.GetExtension(leaf);
                            string stem = extension.Length == 0 ? leaf : leaf[..^extension.Length];
                            for (int suffix = 1; ; suffix++)
                            {
                                string candidate = $"{stem} ({suffix}){extension}";
                                string candidatePath = Path.Combine(destination!, candidate);
                                if (!File.Exists(candidatePath) && !Directory.Exists(candidatePath) && reservedNames.Add(candidate)) { copyName = candidate; break; }
                            }
                        }
                        operation.CopyItem(item, target!, copyName, 0);
                        break;
                    case "move": operation.MoveItem(item, target!, null, 0); break;
                    case "rename": operation.RenameItem(item, destination!, 0); break;
                    case "delete": case "delete-permanent": operation.DeleteItem(item, 0); break;
                    default: throw new ArgumentException("Unbekannte Dateiaktion.");
                }
            }
            if (action == "new") operation.NewItem(Item(Path.GetDirectoryName(destination!)!), 0x10, Path.GetFileName(destination!), null, 0);
            operation.PerformOperations();
            operation.GetAnyOperationsAborted(out bool aborted);
            return !aborted;
        }
        finally
        {
            foreach (var item in items) Marshal.ReleaseComObject(item);
            Marshal.ReleaseComObject(operation);
        }
    }

    internal static void ValidateMutablePaths(IEnumerable<string> sources)
    {
        if (sources.Any(InteractionRules.IsRoot)) throw new IOException("Dateiaktionen auf ganzen Laufwerks- und Freigabewurzeln sind gesperrt. Bitte einzelne Dateien oder Ordner auswählen.");
    }

    private static void CreateShortcut(string source, string destination)
    {
        source = Path.GetFullPath(source);
        var link = (IShellLink)Activator.CreateInstance(Type.GetTypeFromCLSID(new("00021401-0000-0000-C000-000000000046"))!)!;
        var temporary = Path.Combine(destination, ".pathwise-" + Guid.NewGuid().ToString("N") + ".lnk");
        try
        {
            link.SetPath(source);
            link.SetWorkingDirectory(Path.GetDirectoryName(source)!);
            ((IPersistFile)link).Save(temporary, true);
            string stem = Path.GetFileName(Path.TrimEndingDirectorySeparator(source)) + " - Verknüpfung";
            string path = Path.Combine(destination, stem + ".lnk");
            int suffix = 2;
            while (File.Exists(path) || Directory.Exists(path)) path = Path.Combine(destination, stem + $" ({suffix++}).lnk");
            File.Move(temporary, path, false); // never overwrite a concurrent destination
        }
        finally
        {
            Marshal.ReleaseComObject(link);
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    internal static Task<string> ReadShortcutTargetAsync(string path) => StaAsync(() =>
    {
        var link = (IShellLink)Activator.CreateInstance(Type.GetTypeFromCLSID(new("00021401-0000-0000-C000-000000000046"))!)!;
        try
        {
            ((IPersistFile)link).Load(path, 0);
            var buffer = new StringBuilder(32768);
            link.GetPath(buffer, buffer.Capacity, 0, 4);
            return buffer.ToString();
        }
        finally { Marshal.ReleaseComObject(link); }
    });

    public static Task OpenRecycleBinAsync(nint owner) => StaAsync(() =>
    {
        // FOLDERID_RecycleBinFolder is a virtual Shell folder, not a filesystem path.
        var folder = new Guid("B7534046-3ECB-4C18-BE4E-64CD4CB7D6AC");
        nint pidl = 0;
        try
        {
            Marshal.ThrowExceptionForHR(SHGetKnownFolderIDList(ref folder, 0, 0, out pidl));
            var info = new ShellExecuteInfo
            {
                Size = Marshal.SizeOf<ShellExecuteInfo>(), Mask = 0x4u | 0x400u,
                Owner = owner, Verb = "open", IdList = pidl, Show = 1
            };
            if (!ShellExecuteEx(ref info)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            return true;
        }
        finally { if (pidl != 0) ILFree(pidl); }
    });

    [DllImport("shell32.dll")] private static extern int SHGetKnownFolderIDList(ref Guid folder, uint flags, nint token, out nint pidl);
    [DllImport("shell32.dll")] private static extern void ILFree(nint pidl);
    public static void Properties(string path, nint owner)
    {
        var info = new ShellExecuteInfo { Size = Marshal.SizeOf<ShellExecuteInfo>(), Mask = 0xC, Owner = owner, Verb = "properties", File = path, Show = 1 };
        if (!ShellExecuteEx(ref info)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
    public static void OpenWith(string path, nint owner)
    {
        var info = new OpenAsInfo { File = path, Flags = 4 }; // execute chosen app, do not change registration
        int result = SHOpenWithDialog(owner, ref info);
        if (result != unchecked((int)0x800704C7)) Marshal.ThrowExceptionForHR(result);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHCreateItemFromParsingName(string path, nint context, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItem item);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHOpenWithDialog(nint owner, ref OpenAsInfo info);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool ShellExecuteEx(ref ShellExecuteInfo info);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct OpenAsInfo { [MarshalAs(UnmanagedType.LPWStr)] public string File; public nint Class; public uint Flags; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct ShellExecuteInfo
    {
        public int Size; public uint Mask; public nint Owner;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Verb;
        [MarshalAs(UnmanagedType.LPWStr)] public string? File;
        public nint Parameters, Directory; public int Show; public nint Instance, IdList, Class, ClassKey; public uint HotKey; public nint Icon, Process;
    }
    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface IShellItem
    {
        void BindToHandler(nint bind, ref Guid handler, ref Guid iid, out nint result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint type, out nint name);
        void GetAttributes(uint mask, out uint attributes);
        void Compare(IShellItem other, uint hint, out int result);
    }
    [ComImport, Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface IFileOperation
    {
        void Advise(nint sink, out uint cookie); void Unadvise(uint cookie); void SetOperationFlags(uint flags);
        void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string message); void SetProgressDialog(nint dialog); void SetProperties(nint properties); void SetOwnerWindow(nint owner);
        void ApplyPropertiesToItem(IShellItem item); void ApplyPropertiesToItems(nint items);
        void RenameItem(IShellItem item, [MarshalAs(UnmanagedType.LPWStr)] string name, nint sink); void RenameItems(nint items, [MarshalAs(UnmanagedType.LPWStr)] string name);
        void MoveItem(IShellItem item, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? name, nint sink); void MoveItems(nint items, IShellItem destination);
        void CopyItem(IShellItem item, IShellItem destination, [MarshalAs(UnmanagedType.LPWStr)] string? name, nint sink); void CopyItems(nint items, IShellItem destination);
        void DeleteItem(IShellItem item, nint sink); void DeleteItems(nint items);
        void NewItem(IShellItem destination, uint attributes, [MarshalAs(UnmanagedType.LPWStr)] string name, [MarshalAs(UnmanagedType.LPWStr)] string? template, nint sink);
        void PerformOperations(); void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
    }
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface IShellLink
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int capacity, nint data, uint flags); void GetIDList(out nint list); void SetIDList(nint list);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int capacity); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string value);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int capacity); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string value);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int capacity); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string value);
        void GetHotkey(out short key); void SetHotkey(short key); void GetShowCmd(out int show); void SetShowCmd(int show);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int capacity, out int index); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string value, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string value, uint reserved); void Resolve(nint owner, uint flags); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
    }
}
