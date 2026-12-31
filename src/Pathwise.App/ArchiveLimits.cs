using System.IO;

namespace Pathwise.App;

internal sealed class ArchiveLimits(string destination, bool temporary)
{
    internal static readonly TimeSpan Duration = TimeSpan.FromMinutes(30);
    private const long GiB = 1024L * 1024 * 1024;
    private const long Reserve = 256L * 1024 * 1024;
    private long written;
    private long nextSpaceCheck;

    private long Maximum => (temporary ? 16 : 128) * GiB;

    internal void CheckFileSize(long? length)
    {
        if (length > Maximum - written) throw new IOException("Die entpackten Daten überschreiten das Grössenlimit.");
        CheckFreeSpace(length ?? 0);
    }

    internal void Consume(int bytes)
    {
        written += bytes;
        if (written > Maximum) throw new IOException("Die entpackten Daten überschreiten das Grössenlimit.");
        if (written < nextSpaceCheck) return;
        CheckFreeSpace(bytes);
        nextSpaceCheck = written + 8L * 1024 * 1024;
    }

    private void CheckFreeSpace(long bytes)
    {
        if (!GetDiskFreeSpaceEx(Path.EndsInDirectorySeparator(destination) ? destination : destination + Path.DirectorySeparatorChar, out ulong available, out _, out _))
            throw new IOException("Der freie Speicherplatz am Ziel konnte nicht ermittelt werden.",
                new System.ComponentModel.Win32Exception());
        if (available < (ulong)(bytes + Reserve))
            throw new IOException("Am Ziel ist zu wenig freier Speicherplatz für die Archivaktion verfügbar.");
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetDiskFreeSpaceEx(string path, out ulong available, out ulong total, out ulong free);
}
