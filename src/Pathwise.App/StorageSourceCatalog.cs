using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Pathwise.Core;

namespace Pathwise.App;

internal enum StorageStage { Profile, SystemDrive, Internal, External, NetworkDrive, NetworkAddress, SharePoint, BusinessOneDrive, PersonalOneDrive }
internal sealed record CloudSource(string Path, StorageStage Stage, string Identity);

internal sealed class StorageSourceCatalog
{
    internal CloudSource[] Cloud { get; }
    internal IReadOnlyDictionary<string, string> NetworkMappings { get; }
    internal StorageSourceCatalog(CloudSource[] cloud, IReadOnlyDictionary<string, string> networkMappings)
    {
        Cloud = cloud.OrderByDescending(source => source.Path.Length).ToArray();
        NetworkMappings = networkMappings;
    }
    internal static StorageSourceCatalog Current { get; private set; } = new([], new Dictionary<string, string>());
    internal static StorageSourceCatalog Discover()
    {
        var results = new Dictionary<string, CloudSource>(StringComparer.OrdinalIgnoreCase);
        void Add(string? path, StorageStage stage, string? identity = null)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            path = Environment.ExpandEnvironmentVariables(path);
            if (!Path.IsPathFullyQualified(path)) return;
            path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            results.TryAdd(path, new(path, stage, identity ?? path));
        }

        try
        {
            using var accounts = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\OneDrive\Accounts");
            foreach (string name in accounts?.GetSubKeyNames() ?? [])
            {
                using var account = accounts!.OpenSubKey(name);
                string? userFolder = account?.GetValue("UserFolder") as string;
                Add(userFolder, name.Equals("Personal", StringComparison.OrdinalIgnoreCase) ? StorageStage.PersonalOneDrive : StorageStage.BusinessOneDrive);
                using var mounts = account?.OpenSubKey("ScopeIdToMountPointPathCache");
                using var urls = account?.OpenSubKey("ScopeIdToWebUrlCache");
                foreach (string scope in mounts?.GetValueNames() ?? [])
                {
                    string? path = mounts!.GetValue(scope) as string;
                    if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)) continue;
                    string? site = null;
                    if (Uri.TryCreate(urls?.GetValue(scope) as string, UriKind.Absolute, out var url)
                        && url.Scheme == Uri.UriSchemeHttps)
                    {
                        var segments = url.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                        if (segments.Length >= 2 && (segments[0].Equals("sites", StringComparison.OrdinalIgnoreCase)
                            || segments[0].Equals("teams", StringComparison.OrdinalIgnoreCase)))
                            site = url.Authority + "/" + segments[0] + "/" + segments[1];
                    }
                    if (site == null && !string.IsNullOrWhiteSpace(userFolder) && Path.IsPathFullyQualified(userFolder) &&
                        InteractionRules.IsInsideOrSame(path, userFolder)) continue;
                    Add(path, StorageStage.SharePoint, site == null ? null : "sharepoint:" + site);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException) { }

        Add(Environment.GetEnvironmentVariable("OneDriveCommercial"), StorageStage.BusinessOneDrive);
        Add(Environment.GetEnvironmentVariable("OneDriveConsumer"), StorageStage.PersonalOneDrive);
        Add(Environment.GetEnvironmentVariable("OneDrive"), StorageStage.PersonalOneDrive);
        foreach (var root in CloudRegistration.Discover())
            if (root.ProviderId?.StartsWith("OneDrive!", StringComparison.OrdinalIgnoreCase) == true &&
                !results.Keys.Any(path => InteractionRules.IsInsideOrSame(root.Path, path) || InteractionRules.IsInsideOrSame(path, root.Path)))
                Add(root.Path, StorageStage.SharePoint);

        Current = new StorageSourceCatalog(results.Values.ToArray(), Current.NetworkMappings);
        var mappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var drive in Directory.GetLogicalDrives())
            if (new DriveInfo(drive).DriveType == DriveType.Network)
            {
                var remote = new StringBuilder(32768);
                int count = remote.Capacity;
                if (WNetGetConnection(drive[..2], remote, ref count) == 0 && Path.IsPathFullyQualified(remote.ToString()))
                    mappings[drive] = remote.ToString();
            }
        var catalog = new StorageSourceCatalog(results.Values.ToArray(), mappings);
        Current = catalog;
        return catalog;
    }

    internal CloudSource? CloudFor(string path) => Cloud.FirstOrDefault(root => InteractionRules.IsInsideOrSame(path, root.Path));

    internal string? Identity(string path)
    {
        var cloud = CloudFor(path);
        if (cloud != null) return cloud.Identity;
        string? root = Path.GetPathRoot(path);
        if (root != null && NetworkMappings.TryGetValue(root, out var remote)) root = Path.GetPathRoot(remote);
        return root == null ? null : Path.TrimEndingDirectorySeparator(root);
    }

    internal static bool IsExternal(string root, DriveType type)
    {
        if (type is DriveType.Removable or DriveType.CDRom) return true;
        if (type != DriveType.Fixed || root.Length < 2) return false;
        using var device = CreateFile(@"\\.\" + root[..2], 0, 7, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (device.IsInvalid) return false;
        var descriptor = new byte[1024];
        const int busTypeOffset = 28;
        return DeviceIoControl(device, 0x002D1400, new byte[12], 12, descriptor, descriptor.Length, out int count, IntPtr.Zero)
            && count >= busTypeOffset + sizeof(int)
            && BitConverter.ToInt32(descriptor, busTypeOffset) is 4 or 7 or 12; // IEEE 1394, USB, SD
    }

    internal static bool UsesRemovableIcon(string root)
    {
        var type = new DriveInfo(root).DriveType;
        return type is DriveType.Removable || (type == DriveType.Fixed && IsExternal(root, type));
    }

    [DllImport("mpr.dll", EntryPoint = "WNetGetConnectionW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int WNetGetConnection(string drive, StringBuilder remote, ref int count);
    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input, int inputLength, [Out] byte[] output, int outputLength, out int returned, IntPtr overlapped);
}
