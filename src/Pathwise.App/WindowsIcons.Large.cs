using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Pathwise.App;

internal static partial class WindowsIcons
{
    private static ImageSource? LoadLargeTypeIcon(string type, int pixels)
    {
        IImageList? list = null;
        nint icon = 0;
        try
        {
            bool folder = type == "@directory";
            // Query by a synthetic name + attributes: never open the original,
            // including online-only documents, executables and shortcuts.
            nint result = SHGetFileInfo(folder ? "folder" : type.Length == 0 ? "file" : "file" + type,
                folder ? 0x10u : 0x80u, out var info, (uint)Marshal.SizeOf<FileInfo>(), 0x4000u | 0x10u);
            if (result == 0) return null;
            var iid = typeof(IImageList).GUID;
            int kind = pixels <= 32 ? 0 : pixels <= 48 ? 2 : 4;
            if (SHGetImageList(kind, ref iid, out list) < 0 || list == null
                || list.GetIcon(info.Index, 1, out icon) < 0 || icon == 0) return null;
            var image = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        finally
        {
            if (icon != 0) DestroyIcon(icon);
            if (list != null && Marshal.IsComObject(list)) Marshal.ReleaseComObject(list);
        }
    }

    // Required vtable prefix; only GetIcon is called. System image lists are read-only.
    [ComImport, Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IImageList
    {
        [PreserveSig] int Add(nint image, nint mask, out int index);
        [PreserveSig] int ReplaceIcon(int index, nint icon, out int replaced);
        [PreserveSig] int SetOverlayImage(int image, int overlay);
        [PreserveSig] int Replace(int index, nint image, nint mask);
        [PreserveSig] int AddMasked(nint image, uint mask, out int index);
        [PreserveSig] int Draw(nint parameters);
        [PreserveSig] int Remove(int index);
        [PreserveSig] int GetIcon(int index, uint flags, out nint icon);
    }
    [DllImport("shell32.dll")]
    private static extern int SHGetImageList(int kind, ref Guid iid, out IImageList list);
}