using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pathwise.Core;

namespace Pathwise.App;

public sealed class ShellIcon : Image
{
    public static readonly DependencyProperty EntryProperty = DependencyProperty.Register(nameof(Entry), typeof(BrowserEntry), typeof(ShellIcon), new PropertyMetadata(null, EntryChanged));
    public BrowserEntry? Entry { get => GetValue(EntryProperty) as BrowserEntry; set => SetValue(EntryProperty, value); }
    private int revision;
    private static void EntryChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var control = (ShellIcon)sender;
        if (args.NewValue is BrowserEntry entry) control.Load(entry);
    }
    private async void Load(BrowserEntry entry)
    {
        int request = ++revision;
        Source = WindowsIcons.Fallback(entry.IsDirectory);
        var image = await WindowsIcons.GetAsync(entry);
        if (request == revision && image != null) Source = image;
    }
}

internal static partial class WindowsIcons
{
    private static readonly ConcurrentDictionary<string, Lazy<Task<ImageSource?>>> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly SemaphoreSlim NavigationSlots = new(4);
    private static readonly Lazy<ImageSource?> shield = new(() => LoadStockIcon(77));
    private static readonly Lazy<ImageSource?> removableDrive = new(() => LoadStockIcon(7));

    internal static ImageSource? ElevationShield => shield.Value;
    internal static ImageSource? RemovableDrive => removableDrive.Value;

    private static ImageSource? LoadStockIcon(uint id)
    {
        const uint icon = 0x100, smallIcon = 0x1;
        var info = new StockIconInfo { Size = (uint)Marshal.SizeOf<StockIconInfo>() };
        if (SHGetStockIconInfo(id, icon | smallIcon, ref info) < 0 || info.Icon == 0) return null;
        try
        {
            var image = Imaging.CreateBitmapSourceFromHIcon(info.Icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        finally { DestroyIcon(info.Icon); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StockIconInfo
    {
        public uint Size;
        public nint Icon;
        public int SystemIndex, IconIndex;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Path;
    }
    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHGetStockIconInfo(uint id, uint flags, ref StockIconInfo info);

    internal static Task<ImageSource?> NavigationAsync(string? path, string? shellName, string? iconResource = null)
    {
        if (Cache.Count > 512) Cache.Clear();
        return Cache.GetOrAdd("nav:" + (iconResource ?? "") + ":" + (shellName ?? path ?? ""), _ => new Lazy<Task<ImageSource?>>(async () =>
        {
            await NavigationSlots.WaitAsync();
            try { return await Task.Run(() => LoadRegisteredIcon(iconResource) ?? LoadNavigation(path, shellName) ?? (shellName == null ? null : LoadNavigation(path, null))); }
            finally { NavigationSlots.Release(); }
        })).Value;
    }
    private static ImageSource? LoadRegisteredIcon(string? resource)
    {
        if (string.IsNullOrWhiteSpace(resource)) return null;
        string value = Environment.ExpandEnvironmentVariables(resource.Trim().TrimStart('@'));
        int split = value.LastIndexOf(',');
        int index = 0;
        if (split >= 0 && !int.TryParse(value[(split + 1)..].Trim(), out index)) return null;
        string path = (split < 0 ? value : value[..split]).Trim().Trim('"');
        if (!Path.IsPathFullyQualified(path)) return null;
        nint large = 0, small = 0;
        try
        {
            if (SHDefExtractIcon(path, index, 0, out large, out small, (16u << 16) | 32u) < 0) return null;
            nint icon = small != 0 ? small : large;
            if (icon == 0) return null;
            var image = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException or System.ComponentModel.Win32Exception) { return null; }
        finally
        {
            if (small != 0) DestroyIcon(small);
            if (large != 0 && large != small) DestroyIcon(large);
        }
    }

    private static ImageSource? LoadNavigation(string? path, string? shellName)
    {
        int apartment = CoInitializeEx(0, 0);
        nint icon = 0, pidl = 0;
        try
        {
            FileInfo info;
            nint result;
            if (shellName != null)
            {
                if (SHParseDisplayName(shellName, 0, out pidl, 0, out _) < 0) return null;
                result = SHGetFileInfoPidl(pidl, 0, out info, (uint)Marshal.SizeOf<FileInfo>(), 0x100u | 0x1u | 0x8u);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(path)) return null;
                result = SHGetFileInfo(path, 0, out info, (uint)Marshal.SizeOf<FileInfo>(), 0x100u | 0x1u);
            }
            icon = info.Icon;
            if (result == 0 || icon == 0) return null;
            var source = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch (Exception error) when (error is ArgumentException or System.ComponentModel.Win32Exception or ExternalException) { return null; }
        finally
        {
            if (icon != 0) DestroyIcon(icon);
            if (pidl != 0) Marshal.FreeCoTaskMem(pidl);
            if (apartment >= 0) CoUninitialize();
        }
    }

    internal static Task<ImageSource?> GetAsync(BrowserEntry entry, int pixels = 16)
    {
        string type = entry.IsDirectory ? "@directory" : Path.GetExtension(entry.Name);
        int resolution = pixels <= 16 ? 16 : pixels <= 32 ? 32 : pixels <= 48 ? 48 : 256;
        string key = "type:" + type + ":" + resolution;
        if (Cache.Count > 512) Cache.Clear();
        return Cache.GetOrAdd(key, name => new Lazy<Task<ImageSource?>>(() => Task.Run(() => Load(type, resolution)))).Value;
    }

    private static ImageSource? Load(string key, int pixels)
    {
        int apartment = CoInitializeEx(0, 0);
        nint icon = 0;
        try
        {
            // USEFILEATTRIBUTES asks for the locally registered type icon, without
            // opening the user's document, running an executable or hydrating cloud files.
            bool folder = key == "@directory";
            if (pixels > 16 && LoadLargeTypeIcon(key, pixels) is { } large) return large;
            var result = SHGetFileInfo(folder ? "folder" : key.Length == 0 ? "file" : "file" + key, folder ? 0x10u : 0x80u, out var info, (uint)Marshal.SizeOf<FileInfo>(), 0x100u | (pixels <= 16 ? 0x1u : 0u) | 0x10u);
            icon = info.Icon;
            if (result == 0 || icon == 0) return null;
            var source = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch (Exception error) when (error is ArgumentException or System.ComponentModel.Win32Exception or ExternalException) { return null; }
        finally
        {
            if (icon != 0) DestroyIcon(icon);
            if (apartment >= 0) CoUninitialize();
        }
    }

    internal static ImageSource Fallback(bool folder)
    {
        var drawing = new GeometryDrawing(folder ? Brushes.Goldenrod : Brushes.SlateGray, null, Geometry.Parse(folder ? "M1,4 L7,4 9,6 17,6 17,16 1,16 Z" : "M3,1 L11,1 16,6 16,17 3,17 Z"));
        var image = new DrawingImage(drawing);
        image.Freeze();
        return image;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct FileInfo
    {
        public nint Icon; public int Index; public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string TypeName;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern nint SHGetFileInfo(string path, uint attributes, out FileInfo info, uint size, uint flags);
    [DllImport("shell32.dll", EntryPoint = "SHGetFileInfoW", CharSet = CharSet.Unicode)] private static extern nint SHGetFileInfoPidl(nint pidl, uint attributes, out FileInfo info, uint size, uint flags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHParseDisplayName(string name, nint context, out nint pidl, uint mask, out uint attributes);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHDefExtractIcon(string file, int index, uint flags, out nint large, out nint small, uint size);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool DestroyIcon(nint icon);
    [DllImport("ole32.dll")] private static extern int CoInitializeEx(nint reserved, uint flags);
    [DllImport("ole32.dll")] private static extern void CoUninitialize();
}
