using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using Pathwise.Core;

namespace Pathwise.App;

internal static class WindowsImageProperties
{
    internal readonly record struct Dimensions(uint Width, uint Height);
    private static readonly SemaphoreSlim Slots = new(2);
    private static readonly ConcurrentDictionary<string, Dimensions> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Lazy<IReadOnlyList<CloudRoot>> CloudRoots = new(CloudRegistration.Discover);
    private static readonly HashSet<string> ImageTypes = new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".jfif", ".gif", ".bmp", ".tif", ".tiff", ".webp", ".heic", ".avif", ".ico" };
    internal static uint StoreFlags(bool cloud) => cloud ? 0x48u : 0x40u; // FASTPROPERTIESONLY | BESTEFFORT for cloud.

    internal static async Task<Dimensions?> GetAsync(BrowserEntry entry, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (entry.IsDirectory || !ImageTypes.Contains(Path.GetExtension(entry.Name))) return null;
        string key = entry.FullPath + "|" + entry.Modified?.Ticks + "|" + entry.Length;
        if (Cache.TryGetValue(key, out var saved)) return saved;
        await Slots.WaitAsync(token);
        try
        {
            token.ThrowIfCancellationRequested();
            var result = await WindowsThumbnails.OnStaAsync(() => Task.FromResult(Read(entry.FullPath)));
            token.ThrowIfCancellationRequested();
            if (result is { } value)
            {
                if (Cache.Count >= 128) Cache.Clear();
                Cache[key] = value;
            }
            return result;
        }
        finally { Slots.Release(); }
    }

    private static Dimensions? Read(string path)
    {
        IPropertyStore? store = null;
        try
        {
            bool cloud = WindowsThumbnails.IsOnline(File.GetAttributes(path))
                || CloudRegistration.Match(path, CloudRoots.Value) != null;
            var iid = typeof(IPropertyStore).GUID;
            // Never request OPENSLOWITEM. For cloud paths use only fast metadata;
            // no property handler, document stream, network read or hydration.
            if (SHGetPropertyStoreFromParsingName(path, 0, StoreFlags(cloud), ref iid, out store) < 0 || store == null) return null;
            uint width = ReadSize(store, 3), height = ReadSize(store, 4);
            return width > 0 && height > 0 ? new(width, height) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ExternalException or ArgumentException or System.Security.SecurityException) { return null; }
        finally { if (store != null && Marshal.IsComObject(store)) Marshal.ReleaseComObject(store); }
    }

    private static uint ReadSize(IPropertyStore store, uint id)
    {
        var key = new PropertyKey { Format = new("6444048F-4C8B-11D1-8B70-080036B11A03"), Id = id };
        var value = new PropVariant();
        try { return store.GetValue(ref key, out value) >= 0 && value.Type == 19 ? value.Number : 0; } // VT_UI4.
        finally { PropVariantClear(ref value); }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct PropertyKey { public Guid Format; public uint Id; }
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropVariant { [FieldOffset(0)] public ushort Type; [FieldOffset(8)] public uint Number; }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        [PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
        [PreserveSig] int Commit();
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetPropertyStoreFromParsingName(string path, nint context, uint flags, ref Guid iid, out IPropertyStore store);
    [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PropVariant value);
}