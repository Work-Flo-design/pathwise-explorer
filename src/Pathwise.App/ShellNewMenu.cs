using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace Pathwise.App;

internal sealed class ShellNewMenu : IDisposable
{
    private static readonly Guid newHandler = new("D969A300-E7FF-11D0-A93B-00A0C90F2719");
    private const uint firstCommand = 1;
    private readonly string destination;
    private readonly object handler;
    private readonly nint menu;
    private readonly nint folder;
    internal IReadOnlyList<Item> Items { get; }
    internal sealed record Item(uint Id, string Label, bool Enabled);

    internal ShellNewMenu(string destination)
    {
        using var identity = WindowsIdentity.GetCurrent();
        if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            throw new UnauthorizedAccessException("Öffne PathWise mit normalen Benutzerrechten, um das Windows-Menü «Neu» zu verwenden.");
        this.destination = destination;
        Marshal.ThrowExceptionForHR(SHParseDisplayName(destination, 0, out folder, 0, out _));
        try
        {
            handler = Activator.CreateInstance(Type.GetTypeFromCLSID(newHandler, throwOnError: true)!)!;
            Marshal.ThrowExceptionForHR(((IShellExtInit)handler).Initialize(folder, 0, 0));
            menu = CreatePopupMenu();
            if (menu == 0) throw new Win32Exception();
            var context = (IContextMenu2)handler;
            Marshal.ThrowExceptionForHR(context.QueryContextMenu(menu, 0, firstCommand, 0x7FFF, 0));
            nint submenu = GetSubMenu(menu, 0);
            if (submenu == 0) throw new InvalidOperationException("Windows hat kein Untermenü «Neu» geliefert.");
            Marshal.ThrowExceptionForHR(context.HandleMenuMsg(0x0117, submenu, 0)); // WM_INITMENUPOPUP
            var items = new List<Item>();
            var label = new StringBuilder(1024);
            int count = GetMenuItemCount(submenu);
            for (uint i = 0; i < count; i++)
            {
                uint command = GetMenuItemID(submenu, (int)i);
                if (command < firstCommand || command > 0x7FFF ||
                    GetMenuString(submenu, i, label, label.Capacity, 0x0400) == 0) continue;
                uint state = GetMenuState(submenu, i, 0x0400);
                items.Add(new(command, label.ToString().Replace("&&", "\0").Replace("&", "").Replace("\0", "&"), (state & 3) == 0));
            }
            Items = items;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    internal void Invoke(Item item, nint owner)
    {
        if (!item.Enabled || !Items.Contains(item)) throw new InvalidOperationException("Der Windows-Menüeintrag ist nicht verfügbar.");
        var command = new InvokeCommandInfo
        {
            Size = Marshal.SizeOf<InvokeCommandInfo>(), Mask = 0x4000, // CMIC_MASK_UNICODE
            Owner = owner, Verb = (nint)(item.Id - firstCommand),
            Directory = destination, Show = 1, VerbW = (nint)(item.Id - firstCommand), DirectoryW = destination
        };
        Marshal.ThrowExceptionForHR(((IContextMenu2)handler).InvokeCommand(ref command));
    }

    public void Dispose()
    {
        if (menu != 0) DestroyMenu(menu);
        if (handler != null) Marshal.ReleaseComObject(handler);
        if (folder != 0) Marshal.FreeCoTaskMem(folder);
    }

    [ComImport, Guid("000214E8-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellExtInit
    {
        [PreserveSig] int Initialize(nint folder, nint data, nint registry);
    }

    [ComImport, Guid("000214F4-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IContextMenu2
    {
        [PreserveSig] int QueryContextMenu(nint menu, uint index, uint first, uint last, uint flags);
        [PreserveSig] int InvokeCommand(ref InvokeCommandInfo info);
        [PreserveSig] int GetCommandString(nint id, uint type, nint reserved, nint name, uint size);
        [PreserveSig] int HandleMenuMsg(uint message, nint wParam, nint lParam);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct InvokeCommandInfo
    {
        public int Size;
        public uint Mask;
        public nint Owner, Verb, Parameters;
        [MarshalAs(UnmanagedType.LPStr)] public string Directory;
        public int Show;
        public uint HotKey;
        public nint Icon, Title, VerbW, ParametersW;
        [MarshalAs(UnmanagedType.LPWStr)] public string DirectoryW;
        public nint TitleW;
        public int X, Y;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHParseDisplayName(string name, nint context, out nint item, uint attributes, out uint foundAttributes);
    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern nint CreatePopupMenu();
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern bool DestroyMenu(nint menu);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetSubMenu(nint menu, int index);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int GetMenuItemCount(nint menu);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetMenuItemID(nint menu, int index);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetMenuState(nint menu, uint item, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMenuStringW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetMenuString(nint menu, uint item, StringBuilder label, int capacity, uint flags);
}
