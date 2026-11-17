using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pathwise.Core;

namespace Pathwise.App;

internal static class WindowsThumbnails
{
    internal static string? LastDiagnostic { get; private set; }
    private static readonly SemaphoreSlim Slots = new(2);
    private static readonly BoundedCache<string, ImageSource> Cache = new(256, 32 * 1024 * 1024, StringComparer.OrdinalIgnoreCase);
    private static readonly Lazy<IReadOnlyList<CloudRoot>> CloudRoots = new(() => CloudRegistration.Discover().Where(r => Guid.TryParse(r.ThumbnailProvider, out _)).ToArray());

    internal static bool IsOnline(FileAttributes attributes) => ((uint)attributes & (0x1000u | 0x40000u | 0x400000u)) != 0;

    internal static async Task<ImageSource?> GetAsync(BrowserEntry entry, int pixels, bool thumbnail, CancellationToken cancellation, bool bypassCache = false)
    {
        cancellation.ThrowIfCancellationRequested();
        pixels = Math.Clamp(pixels, 16, 512);
        string key = entry.FullPath + "|" + pixels + "|" + thumbnail + "|" + entry.Modified?.Ticks + "|" + entry.Length;
        if (!bypassCache && Cache.TryGet(key, out var cached)) return cached;
        await Slots.WaitAsync(cancellation);
        try
        {
            cancellation.ThrowIfCancellationRequested();
            if (!bypassCache && Cache.TryGet(key, out cached)) return cached;
            var result = await OnStaAsync(() => LoadAsync(entry.FullPath, pixels, thumbnail && !entry.IsDirectory, bypassCache, cancellation));
            cancellation.ThrowIfCancellationRequested();
            if (result != null)
            {
                long bytes = result is BitmapSource bitmap ? (long)bitmap.PixelWidth * bitmap.PixelHeight * 4 : (long)pixels * pixels * 4;
                Cache.Set(key, result, Math.Max(1, bytes));
            }
            return result;
        }
        finally { Slots.Release(); }
    }

    private static async Task<ImageSource?> LoadAsync(string path, int pixels, bool thumbnail, bool bypassCache, CancellationToken cancellation)
    {
        object? shellItem = null, provider = null;
        nint bitmap = 0;
        try
        {
            var iid = typeof(IShellItem).GUID;
            if (SHCreateItemFromParsingName(path, 0, ref iid, out shellItem) < 0) return null;
            var factory = (IShellItemImageFactory)shellItem;
            if (!thumbnail)
            {
                if (factory.GetImage(new(pixels, pixels), 4, out bitmap) < 0) return null;
                return CopyBitmap(bitmap);
            }
            // Windows' cache can already contain a cloud thumbnail.
            if (!bypassCache && factory.GetImage(new(pixels, pixels), 0x18, out bitmap) >= 0 && bitmap != 0) return CopyBitmap(bitmap);
            if (bitmap != 0) { DeleteObject(bitmap); bitmap = 0; }
            bool online = IsOnline(File.GetAttributes(path));
            if (online)
            {
                var root = CloudRegistration.Match(path, CloudRoots.Value);
                if (!Guid.TryParse(root?.ThumbnailProvider, out var clsid)) { LastDiagnostic = "Kein registrierter Cloud-Miniaturanbieter"; return null; }
                provider = Activator.CreateInstance(Type.GetTypeFromCLSID(clsid)!);
                // Only the registered cloud handler, initialized with metadata.
                // Never open an online original as a file/stream to build a thumbnail.
                if (provider is not IInitializeWithItem initialize || provider is not IThumbnailProvider cloud) { LastDiagnostic = "Cloud-Miniaturanbieter ohne benötigte Item-Schnittstelle"; return null; }
                initialize.Initialize((IShellItem)shellItem, 0);
                for (int attempt = 0; ; attempt++)
                {
                    cancellation.ThrowIfCancellationRequested();
                    int hr = cloud.GetThumbnail((uint)pixels, out bitmap, out _);
                    LastDiagnostic = $"Cloud-HRESULT 0x{hr:X8}";
                    if (hr >= 0) break;
                    if (bitmap != 0) { DeleteObject(bitmap); bitmap = 0; }
                    if (attempt >= 5 || (hr != unchecked((int)0x8000000A) && hr != unchecked((int)0x8004B205))) return null;
                    // Preserve the handler and pump STA callbacks while OneDrive fetches
                    // its small thumbnail. Cancellation never downloads an original.
                    await Task.Delay(400 * (attempt + 1), cancellation);
                    // Some providers publish their asynchronous result into the
                    // shared Windows thumbnail cache instead of returning it directly.
                    if (factory.GetImage(new(pixels, pixels), 0x18, out bitmap) >= 0 && bitmap != 0)
                    {
                        LastDiagnostic = "Cloud-Antwort aus dem Windows-Miniaturcache";
                        return CopyBitmap(bitmap);
                    }
                    if (bitmap != 0) { DeleteObject(bitmap); bitmap = 0; }
                }
            }
            else if (factory.GetImage(new(pixels, pixels), 8, out bitmap) < 0) return null;
            return bitmap == 0 ? null : CopyBitmap(bitmap);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ExternalException or ArgumentException or InvalidCastException or System.Security.SecurityException) { LastDiagnostic = ex.GetType().Name + $" 0x{ex.HResult:X8}"; return null; }
        finally
        {
            if (bitmap != 0) DeleteObject(bitmap);
            if (provider != null && Marshal.IsComObject(provider)) Marshal.ReleaseComObject(provider);
            if (shellItem != null && Marshal.IsComObject(shellItem)) Marshal.ReleaseComObject(shellItem);
        }
    }

    internal static Task<T> OnStaAsync<T>(Func<Task<T>> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext(dispatcher));
            dispatcher.BeginInvoke(async () =>
            {
                try { completion.TrySetResult(await action()); }
                catch (OperationCanceledException) { completion.TrySetCanceled(); }
                catch (Exception ex) { completion.TrySetException(ex); }
                finally { dispatcher.BeginInvokeShutdown(System.Windows.Threading.DispatcherPriority.Background); }
            });
            System.Windows.Threading.Dispatcher.Run();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
    private static ImageSource? CopyBitmap(nint bitmap)
    {
        if (GetObject(bitmap, Marshal.SizeOf<BitmapInfo>(), out var source) == 0 || source.Width <= 0 || source.Height == 0 || source.Width > 4096 || Math.Abs(source.Height) > 4096) return null;
        int height = Math.Abs(source.Height), stride = checked(source.Width * 4);
        var data = new byte[checked(stride * height)];
        var info = new DibInfo { Size = 40, Width = source.Width, Height = -height, Planes = 1, BitCount = 32, SizeImage = (uint)data.Length };
        nint dc = CreateCompatibleDC(0);
        try
        {
            if (GetDIBits(dc, bitmap, 0, (uint)height, data, ref info, 0) == 0) return null;
            bool alpha = false;
            for (int i = 3; i < data.Length; i += 4) if (data[i] != 0) { alpha = true; break; }
            if (!alpha) for (int i = 3; i < data.Length; i += 4) data[i] = 255;
            var image = BitmapSource.Create(source.Width, height, 96, 96, PixelFormats.Pbgra32, null, data, stride);
            image.Freeze();
            return image;
        }
        finally { if (dc != 0) DeleteDC(dc); }
    }

    [StructLayout(LayoutKind.Sequential)] private struct NativeSize(int width, int height) { public int Width = width, Height = height; }
    [StructLayout(LayoutKind.Sequential)] private struct BitmapInfo { public int Type, Width, Height, WidthBytes; public ushort Planes, BitsPixel; public nint Bits; }
    [StructLayout(LayoutKind.Sequential)] private struct DibInfo { public uint Size; public int Width, Height; public ushort Planes, BitCount; public uint Compression, SizeImage; public int XPels, YPels; public uint Used, Important; }
    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(nint context, ref Guid handler, ref Guid iid, out nint result);
        void GetParent(out IShellItem parent);
        void GetDisplayName(uint type, out nint name);
        void GetAttributes(uint mask, out uint attributes);
        void Compare(IShellItem other, uint hint, out int order);
    }
    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory { [PreserveSig] int GetImage(NativeSize size, uint flags, out nint bitmap); }
    [ComImport, Guid("7F73BE3F-FB79-493C-A6C7-7EE14E245841"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IInitializeWithItem { void Initialize(IShellItem item, uint mode); }
    [ComImport, Guid("E357FCCD-A995-4576-B01F-234630154E96"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IThumbnailProvider { [PreserveSig] int GetThumbnail(uint size, out nint bitmap, out uint alpha); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHCreateItemFromParsingName(string path, nint context, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object item);
    [DllImport("gdi32.dll", EntryPoint = "GetObjectW")] private static extern int GetObject(nint bitmap, int size, out BitmapInfo info);
    [DllImport("gdi32.dll")] private static extern int GetDIBits(nint dc, nint bitmap, uint start, uint lines, byte[] bits, ref DibInfo info, uint usage);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint value);
}
