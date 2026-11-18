using System.IO;
using Pathwise.Core;

namespace Pathwise.App;

internal static class IndexSources
{
    internal static async Task<SearchRoot[]> DiscoverAsync(Action<SearchRoot[]>? publish = null)
    {
        var paths = new List<string>();
        string[] cloud;
        try { cloud = CloudRegistration.Discover().Select(r => r.Path).ToArray(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { cloud = []; }
        paths.AddRange(cloud);
        paths.AddRange(Directory.GetLogicalDrives());
        paths.Add(MainWindow.DownloadPath());
        foreach (var folder in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments,
            Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos })
        {
            string path = Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);
            if (!string.IsNullOrEmpty(path)) paths.Add(path);
        }
        SearchRoot[] Snapshot() => paths.Where(Path.IsPathFullyQualified).Distinct(StringComparer.OrdinalIgnoreCase).Select(path =>
        {
            int priority = path.StartsWith(@"\\") ? 20 : cloud.Any(root => InteractionRules.IsInsideOrSame(path, root)) ? 10 : 0;
            if (priority == 0)
                try { if (new DriveInfo(Path.GetPathRoot(path)!).DriveType == DriveType.Network) priority = 20; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { priority = 20; }
            return new SearchRoot(path, priority);
        }).ToArray();
        publish?.Invoke(Snapshot()); // Begin local/cloud roots before potentially slow shell or network targets.
        // Pinned paths may point outside local drives (explicitly attached shares).
        try { paths.AddRange((await WindowsQuickAccess.ReadAsync()).Select(e => e.FullPath)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Runtime.InteropServices.COMException) { }
        string shortcuts = Environment.GetFolderPath(Environment.SpecialFolder.NetworkShortcuts, Environment.SpecialFolderOption.DoNotVerify);
        if (!string.IsNullOrEmpty(shortcuts))
        {
            paths.Add(shortcuts);
            try
            {
                if (Directory.Exists(shortcuts))
                    foreach (var link in Directory.EnumerateFiles(shortcuts, "*.lnk", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true }))
                    {
                        try
                        {
                            string target = await ShellActions.ReadShortcutTargetAsync(link);
                            if (target.StartsWith(@"\\") && Path.IsPathFullyQualified(target)) paths.Add(target);
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException) { }
                    }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return Snapshot();
    }
}
