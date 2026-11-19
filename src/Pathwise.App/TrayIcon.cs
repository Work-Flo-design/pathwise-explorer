using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;

namespace Pathwise.App;

// Uses Windows' notification-area API directly; no additional UI framework or package.
internal sealed class TrayIcon : IDisposable
{
    private const int Callback = 0x8000 + 44;
    private readonly HwndSource source;
    private readonly uint taskbarCreated;
    private readonly Action open, settings, pause, exit;
    private readonly Action? newWindow;
    private readonly Func<bool> isPaused;
    private readonly IntPtr icon;
    private bool visible, disposed, requested;
    private string tooltip = "PathWise Explorer";
    internal TrayIcon(Action open, Action settings, Action pause, Action exit, Func<bool> isPaused, Action? newWindow = null)
    {
        this.newWindow = newWindow;
        this.open = open; this.settings = settings; this.pause = pause; this.exit = exit; this.isPaused = isPaused;
        source = new(new HwndSourceParameters("PathWise background notification") { Width = 0, Height = 0, WindowStyle = 0 });
        source.AddHook(WndProc);
        taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        ExtractIconEx(Environment.ProcessPath!, 0, out var large, out var small, 1);
        icon = small != IntPtr.Zero ? small : large;
        if (large != IntPtr.Zero && large != icon) DestroyIcon(large);
        if (icon == IntPtr.Zero) throw new InvalidOperationException("Das Programmsymbol konnte nicht geladen werden.");
    }
    internal void Update(bool show, string text)
    {
        if (disposed) return;
        requested = show;
        tooltip = text.Length <= 127 ? text : text[..127];
        var data = Data();
        if (!show) { if (visible) ShellNotifyIcon(2, ref data); visible = false; return; }
        uint operation = visible ? 1u : 0u;
        visible = ShellNotifyIcon(operation, ref data);
        if (visible && operation == 0) { data.Version = 4; ShellNotifyIcon(4, ref data); }
    }
    private NotifyIconData Data() => new()
    {
        Size = (uint)Marshal.SizeOf<NotifyIconData>(), Window = source.Handle, Id = 1,
        Flags = 1 | 2 | 4, CallbackMessage = Callback, Icon = icon, Tip = tooltip, Info = "", InfoTitle = ""
    };
    private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if ((uint)message == taskbarCreated) { visible = false; Update(requested, tooltip); }
        if (message == Callback)
        {
            int notification = unchecked((int)lParam.ToInt64()) & 0xffff;
            if (notification is 0x202 or 0x203 or 0x400 or 0x401) open();
            else if (notification is 0x205 or 0x7B) ShowMenu();
            handled = true;
        }
        return IntPtr.Zero;
    }
    internal bool IsVisible => visible;
    internal ContextMenu CreateMenu()
    {
        var menu = new ContextMenu();
        void Add(string label, Action action) { var item = new MenuItem { Header = label }; item.Click += (_, _) => action(); menu.Items.Add(item); }
        Add("PathWise Explorer öffnen", open);
        if (newWindow != null) Add("Neues Fenster", newWindow);
        Add("Einstellungen", settings);
        Add(isPaused() ? "Indexierung fortsetzen" : "Indexierung pausieren", pause);
        menu.Items.Add(new Separator());
        Add("PathWise vollständig beenden", exit);
        return menu;
    }
    private void ShowMenu()
    {
        var menu = CreateMenu();
        SetForegroundWindow(source.Handle);
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
        menu.Closed += (_, _) => PostMessage(source.Handle, 0, IntPtr.Zero, IntPtr.Zero);
    }
    public void Dispose()
    {
        if (disposed) return;
        Update(false, tooltip); disposed = true;
        source.RemoveHook(WndProc); source.Dispose();
        if (icon != IntPtr.Zero) DestroyIcon(icon);
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint Size; public IntPtr Window; public uint Id, Flags, CallbackMessage; public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public uint InfoFlags; public Guid Guid; public IntPtr BalloonIcon;
    }
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)] private static extern bool ShellNotifyIcon(uint operation, ref NotifyIconData data);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("shell32.dll", EntryPoint = "ExtractIconExW", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(string path, int index, out IntPtr large, out IntPtr small, uint count);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool DestroyIcon(IntPtr icon);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string message);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool SetForegroundWindow(IntPtr window);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("user32.dll", EntryPoint = "PostMessageW")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
