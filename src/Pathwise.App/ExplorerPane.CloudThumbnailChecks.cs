using System.IO;
using System.Windows.Media.Imaging;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunCloudThumbnailCheckAsync(string fixture, Action<bool, string> check)
    {
        string? root = Environment.GetEnvironmentVariable("OneDriveConsumer");
        string? supplied = Environment.GetEnvironmentVariable("PATHWISE_CLOUD_TEST_COPY");
        if (string.IsNullOrWhiteSpace(root) || string.IsNullOrWhiteSpace(supplied)) throw new NotSupportedException("Dieser optionale Test benötigt eine eigene vorbereitete Online-Testkopie.");
        string copy = Path.GetFullPath(supplied);
        string folder = Path.GetDirectoryName(copy)!;
        string name = Path.GetFileName(folder);
        if (!InteractionRules.IsInsideOrSame(folder, root) || !System.Text.RegularExpressions.Regex.IsMatch(name, "^Pathwise-Thumbnail-Test-[0-9a-f]{32}$") || Path.GetFileName(copy) != "sample.jpg")
            throw new IOException("Nur die eigens erzeugte Cloud-Testkopie ist als Testziel erlaubt.");
        string original = Path.Combine(fixture, "cloud-source.jpg");
        WriteTestPicture(original);
        try
        {
            check(WindowsThumbnails.IsOnline(File.GetAttributes(copy)), "Own OneDrive test copy is online-only before thumbnail extraction");
            var info = new FileInfo(copy);
            var entry = new BrowserEntry("sample.jpg", copy, false, info.Length, info.LastWriteTime);
            System.Windows.Media.ImageSource? thumbnail = null;
            for (int attempt = 0; attempt < 12 && thumbnail == null; attempt++)
            {
                thumbnail = await WindowsThumbnails.GetAsync(entry, 96, true, CancellationToken.None, bypassCache: true);
                if (thumbnail == null) await Task.Delay(1000);
            }
            check(thumbnail is BitmapSource { PixelWidth: > 16 }, "Registered OneDrive handler supplies a cloud photo thumbnail: " + WindowsThumbnails.LastDiagnostic);
            check(WindowsThumbnails.IsOnline(File.GetAttributes(copy)), "Cloud photo remains online-only after requesting its thumbnail");
            check(File.Exists(original), "Cloud check preserves its original local test picture");
        }
        finally
        {
            if (File.Exists(copy)) File.Delete(copy);
            if (Directory.Exists(folder)) { File.SetAttributes(folder, FileAttributes.Normal); Directory.Delete(folder, false); }
        }
    }
}
