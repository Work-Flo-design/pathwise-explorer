using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pathwise.Core;

namespace Pathwise.App;

internal sealed class FileDragFeedback : IDisposable
{
    private readonly UIElement source;
    private readonly Task<ImageSource?> iconTask;
    private readonly Dictionary<DragDropEffects, Cursor> cursors = [];
    private readonly List<Cursor> oldCursors = [];
    private ImageSource icon;

    internal FileDragFeedback(UIElement source, BrowserEntry entry)
    {
        this.source = source;
        icon = WindowsIcons.Fallback(entry.IsDirectory);
        iconTask = WindowsIcons.GetAsync(entry, 16);
        source.GiveFeedback += OnFeedback;
    }

    private void OnFeedback(object sender, GiveFeedbackEventArgs e)
    {
        if (iconTask.IsCompletedSuccessfully && iconTask.Result is { } actual && !ReferenceEquals(icon, actual))
        {
            icon = actual;
            oldCursors.AddRange(cursors.Values);
            cursors.Clear();
        }

        var effect = e.Effects & (DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link);
        if (!cursors.TryGetValue(effect, out var cursor))
        {
            try { cursors[effect] = cursor = CreateCursor(effect); }
            catch (Exception ex) when (ex is IOException or ArgumentException or InvalidOperationException)
            {
                source.GiveFeedback -= OnFeedback;
                return; // The platform's feedback remains available.
            }
        }
        Mouse.SetCursor(cursor);
        e.UseDefaultCursors = false;
        e.Handled = true;
    }

    internal Cursor CreateCursor(DragDropEffects effect)
    {
        const int size = 48;
        const int badgeSize = 18;
        var ink = SystemColors.WindowTextBrush;
        var paper = SystemColors.WindowBrush;
        var outline = new Pen(ink, 1);
        var mark = new Pen(ink, 1.7);
        var drawing = new DrawingVisual();
        using (var dc = drawing.RenderOpen())
        {
            dc.DrawGeometry(paper, outline, Geometry.Parse("M1,1 L1,19 L6,14 L10,22 L13,20 L9,12 L16,12 Z"));
            dc.DrawImage(icon, new Rect(19, 2, 16, 16));
            dc.DrawRectangle(paper, outline, new Rect(18.5, 20.5, badgeSize, badgeSize));
            string glyph = effect switch
            {
                DragDropEffects.Copy => "M22,29.5 L33,29.5 M27.5,24 L27.5,35",
                DragDropEffects.Move => "M22,29.5 L33,29.5 M29,25.5 L33,29.5 L29,33.5",
                DragDropEffects.Link => "M22,34 L22,28 L32,28 M28,24 L32,28 L28,32",
                _ => "M23,25 L32,34 M32,25 L23,34"
            };
            dc.DrawGeometry(null, mark, Geometry.Parse(glyph));
        }

        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        var pixels = new byte[size * size * 4];
        new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, size * 4, 0);
        // A 32-bit Windows cursor DIB stores pixels bottom-up, followed by a 1-bit mask.
        int maskStride = ((size + 31) / 32) * 4;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0); writer.Write((ushort)2); writer.Write((ushort)1);
        writer.Write((byte)size); writer.Write((byte)size); writer.Write((ushort)0);
        writer.Write((ushort)1); writer.Write((ushort)1);
        writer.Write(40 + pixels.Length + maskStride * size); writer.Write(22);
        writer.Write(40); writer.Write(size); writer.Write(size * 2);
        writer.Write((ushort)1); writer.Write((ushort)32);
        writer.Write(0); writer.Write(pixels.Length);
        for (int i = 0; i < 4; i++) writer.Write(0);
        for (int y = size - 1; y >= 0; y--) writer.Write(pixels, y * size * 4, size * 4);
        var mask = new byte[maskStride * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (pixels[((size - 1 - y) * size + x) * 4 + 3] == 0)
                    mask[y * maskStride + x / 8] |= (byte)(0x80 >> (x % 8));
        writer.Write(mask); writer.Flush();
        stream.Position = 0;
        return new Cursor(stream, scaleWithDpi: true);
    }

    public void Dispose()
    {
        source.GiveFeedback -= OnFeedback;
        Mouse.SetCursor(Cursors.Arrow);
        foreach (var cursor in cursors.Values.Concat(oldCursors)) cursor.Dispose();
    }
}
