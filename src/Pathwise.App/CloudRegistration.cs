using System.IO;
using System.Security;
using Microsoft.Win32;
using Pathwise.Core;
namespace Pathwise.App;
internal sealed record CloudRoot(string Path, string? ShellName, string? IconResource, string? ThumbnailProvider = null, string? ProviderId = null);
internal static class CloudRegistration
{
    internal static CloudRoot? Match(string path, IEnumerable<CloudRoot> roots) => roots.Where(r => InteractionRules.IsInsideOrSame(path, r.Path)).OrderByDescending(r => System.IO.Path.GetFullPath(r.Path).Length).FirstOrDefault();
    internal static IReadOnlyList<CloudRoot> Discover()
    {
        var roots = new List<CloudRoot>();
        var clsids = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "{018D5C66-4533-4307-9B53-224DE2ED1FE6}" };
        void ReadNamespace(RegistryKey hive)
        {
            using var names = hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace");
            if (names != null) foreach (var name in names.GetSubKeyNames()) if (Guid.TryParse(name, out _)) clsids.Add(name);
        }
        try { ReadNamespace(Registry.CurrentUser); ReadNamespace(Registry.LocalMachine); }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException) { }
        try
        {
            using var accounts = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\OneDrive\Accounts");
            if (accounts != null) foreach (var name in accounts.GetSubKeyNames())
            {
                using var account = accounts.OpenSubKey(name);
                if (account?.GetValue("NamespaceClsid") is string clsid && Guid.TryParse(clsid, out _)) clsids.Add(clsid);
            }
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException) { }
        foreach (var clsid in clsids)
        {
            try
            {
                using var item = Registry.ClassesRoot.OpenSubKey(@"CLSID\" + clsid);
                using var bag = item?.OpenSubKey(@"Instance\InitPropertyBag");
                using var icon = item?.OpenSubKey("DefaultIcon");
                if (bag?.GetValue("TargetFolderPath") is string path && !string.IsNullOrWhiteSpace(path))
                {
                    path = Environment.ExpandEnvironmentVariables(path);
                    if (System.IO.Path.IsPathFullyQualified(path)) roots.Add(new(path, "::" + clsid, icon?.GetValue(null) as string));
                }
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException or ArgumentException) { }
        }
        void ReadSyncRoots(RegistryKey hive)
        {
            using var manager = hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\SyncRootManager");
            if (manager == null) return;
            foreach (var name in manager.GetSubKeyNames())
            {
                using var registration = manager.OpenSubKey(name);
                using var users = registration?.OpenSubKey("UserSyncRoots");
                if (users == null) continue;
                string? resource = registration?.GetValue("IconResource") as string;
                foreach (var user in users.GetValueNames()) if (users.GetValue(user) is string path && !string.IsNullOrWhiteSpace(path))
                {
                    path = Environment.ExpandEnvironmentVariables(path);
                    if (System.IO.Path.IsPathFullyQualified(path)) roots.Add(new(path, null, resource, registration?.GetValue("ThumbnailProvider") as string, name));
                }
            }
        }
        try { ReadSyncRoots(Registry.CurrentUser); ReadSyncRoots(Registry.LocalMachine); }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException or ArgumentException) { }
        return roots;
    }
}
