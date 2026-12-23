using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Pathwise.App;

internal static partial class ShellActions
{
    internal static bool CanFormatDrive(string path)
    {
        if (path.Length != 3 || !char.IsAsciiLetter(path[0]) || path[1] != ':' || path[2] != '\\' ||
            path.Equals(Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase))
            return false;
        var drive = new DriveInfo(path);
        if (drive.DriveType is not (DriveType.Fixed or DriveType.Removable)) return false;
        var device = new StringBuilder(1024);
        if (QueryDosDevice(path[..2], device, (uint)device.Capacity) == 0
            || !device.ToString().StartsWith(@"\Device\", StringComparison.OrdinalIgnoreCase)) return false;
        const uint readOnlyVolume = 0x00080000;
        const int unrecognizedVolume = 1005;
        return GetVolumeInformation(path, 0, 0, 0, 0, out uint flags, 0, 0)
            ? (flags & readOnlyVolume) == 0
            : Marshal.GetLastPInvokeError() == unrecognizedVolume;
    }

    internal static bool FormatDrive(string path, nint owner)
    {
        if (owner == 0 || !CanFormatDrive(path)) throw new IOException("Dieses Laufwerk kann hier nicht formatiert werden.");
        const uint defaultFormat = 0xFFFF, error = 0xFFFFFFFF, cancelled = 0xFFFFFFFE, unsupported = 0xFFFFFFFD;
        uint result = SHFormatDrive(owner, (uint)(char.ToUpperInvariant(path[0]) - 'A'), defaultFormat, 0);
        if (result == unsupported) throw new IOException("Windows kann dieses Laufwerk nicht formatieren.");
        if (result == error) throw new IOException("Windows konnte die Formatierung nicht abschliessen.");
        return result != cancelled;
    }

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern uint SHFormatDrive(nint owner, uint drive, uint format, uint options);

    [DllImport("kernel32.dll", EntryPoint = "QueryDosDeviceW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint QueryDosDevice(string name, StringBuilder target, uint capacity);

    [DllImport("kernel32.dll", EntryPoint = "GetVolumeInformationW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeInformation(string root, nint name, uint nameLength, nint serial,
        nint maximumComponentLength, out uint flags, nint filesystem, uint filesystemLength);
}
