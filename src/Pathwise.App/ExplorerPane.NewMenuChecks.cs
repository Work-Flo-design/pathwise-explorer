using System.IO;
using System.Net.Http;
using System.Security.Authentication;
using System.Windows.Controls;
using System.Windows.Interop;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task CheckNewMenuAsync(string fixture, Action<bool, string> check)
    {
        string destination = Path.Combine(fixture, "shell-new-menu");
        Directory.CreateDirectory(destination);
        await NavigateAsync(destination);
        var menu = BuildContextMenu(Contents);
        check(menu.Items.OfType<MenuItem>().Any(item => Equals(item.Header, "Neu")),
            "The folder background provides a New submenu");
        using var entries = new ShellNewMenu(destination);
        check(entries.Items.Count >= 2, "The Windows shell returns New menu entries: " +
            string.Join(", ", entries.Items.Select(item => item.Label)));
        var folder = entries.Items.First(item => item.Enabled && item.Label is "Ordner" or "Folder");
        await RunFileOperation(() =>
        {
            entries.Invoke(folder, new WindowInteropHelper(Host).Handle);
            return Task.FromResult(true);
        }, [destination]);
        check(Directory.GetDirectories(destination).Length == 1 && Contents.Items.Count == 1,
            "The native New menu creates a folder and refreshes the destination");
        string added = Path.Combine(destination, "clipboard-fixture.txt");
        File.WriteAllText(added, "Nur für die Aktualisierungsprüfung");
        for (int attempt = 0; attempt < 100 && Contents.Items.Count != 2; attempt++) await Task.Delay(30);
        check(Contents.Items.Count == 2, "A file created by another operation appears without manual refresh");

        var error = new HttpRequestException(HttpRequestError.SecureConnectionError,
            "Failed https://github.com/example?token=fixture-secret", new AuthenticationException("RevocationStatusUnknown"));
        var diagnostic = UpdateFailureLog.Describe("GitHub-Prüfung", error, new Version(0, 8, 3), "TLS: OfflineRevocation");
        check(diagnostic.Contains("GitHub-Prüfung") && diagnostic.Contains("AuthenticationException")
            && diagnostic.Contains("RevocationStatusUnknown") && diagnostic.Contains("OfflineRevocation")
            && !diagnostic.Contains("fixture-secret"), "Update failures record the inner TLS error without URL parameters");
    }
}
