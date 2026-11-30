using System.IO;
using Pathwise.Core;

namespace Pathwise.App;

internal static class IndexSources
{
    internal static async Task<IEnumerable<SearchRoot>> DiscoverAsync()
    {
        var catalog = StorageSourceCatalog.Discover();
        var paths = new List<string>(catalog.Cloud.Select(source => source.Path));
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.DoNotVerify);
        var drives = Directory.GetLogicalDrives().ToDictionary(root => root, root => new DriveInfo(root).DriveType, StringComparer.OrdinalIgnoreCase);
        var external = drives.Where(pair => StorageSourceCatalog.IsExternal(pair.Key, pair.Value)).Select(pair => pair.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        paths.AddRange(drives.Keys);
        paths.Add(profile);
        paths.AddRange(ExplorerPane.KnownStoragePaths());

        bool CoveredByMapping(string path) => path.StartsWith(@"\\") && catalog.NetworkMappings.Values.Any(remote => InteractionRules.IsInsideOrSame(path, remote));
        StorageStage Stage(string path)
        {
            if (catalog.CloudFor(path) is { } cloud) return cloud.Stage;
            if (path.StartsWith(@"\\")) return StorageStage.NetworkAddress;
            string root = Path.GetPathRoot(path)!;
            if (drives.GetValueOrDefault(root) == DriveType.Network) return StorageStage.NetworkDrive;
            if (root.Equals(@"C:\", StringComparison.OrdinalIgnoreCase))
                return Path.IsPathFullyQualified(profile) && InteractionRules.IsInsideOrSame(path, profile) ? StorageStage.Profile : StorageStage.SystemDrive;
            return external.Contains(root) ? StorageStage.External : StorageStage.Internal;
        }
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
        SearchRoot ToRoot(string path)
        {
            var stage = Stage(path);
            if (catalog.CloudFor(path) is { } cloud)
            {
                string label = Path.GetFileName(Path.TrimEndingDirectorySeparator(cloud.Path));
                if (string.IsNullOrWhiteSpace(label)) label = cloud.Path;
                if (cloud.Stage == StorageStage.SharePoint && !label.StartsWith("SharePoint", StringComparison.OrdinalIgnoreCase))
                    label = "SharePoint · " + label;
                return new(path, (int)stage, cloud.Path, label);
            }
            string root = Path.GetPathRoot(path) ?? path;
            return new(path, (int)stage, root, root);
        }
        return paths.Where(Path.IsPathFullyQualified).Where(path => !CoveredByMapping(path)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(ToRoot).ToArray();
    }
}
