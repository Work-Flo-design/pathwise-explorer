using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Pathwise.Core;

public enum FilePresence { Empty, ContainsFiles, Unknown }

public static class FolderFilePresence
{
    public static FilePresence Probe(string path, CancellationToken token = default, TimeSpan? budget = null, bool showHidden = false, bool showSystem = false)
    {
        var timer = Stopwatch.StartNew();
        var limit = budget ?? TimeSpan.MaxValue;
        var pending = new Stack<string>();
        pending.Push(path);
        bool unknown = false;
        var options = new EnumerationOptions { RecurseSubdirectories = false, IgnoreInaccessible = false, AttributesToSkip = 0 };
        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            if (timer.Elapsed >= limit) return FilePresence.Unknown;
            string current = pending.Pop();
            try
            {
                var attributes = File.GetAttributes(current);
                if ((attributes & FileAttributes.ReparsePoint) != 0 && !IsCloudDirectory(current))
                { unknown = true; continue; } // Never follow junctions, symlinks or unknown providers.
                foreach (var item in new DirectoryInfo(current).EnumerateFileSystemInfos("*", options))
                {
                    token.ThrowIfCancellationRequested();
                    if (timer.Elapsed >= limit) return FilePresence.Unknown;
                    try
                    {
                        var itemAttributes = item.Attributes;
                        if (!FileVisibility.Includes(itemAttributes, showHidden, showSystem)) continue;
                        if ((itemAttributes & FileAttributes.Directory) == 0) return FilePresence.ContainsFiles;
                        pending.Push(item.FullName);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { unknown = true; }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { unknown = true; }
        }
        return unknown ? FilePresence.Unknown : FilePresence.Empty;
    }

    // Read only the directory's reparse metadata. Opening the reparse point itself
    // does not follow its target or open any document contents.
    private static bool IsCloudDirectory(string path)
    {
        if (!OperatingSystem.IsWindows()) return false;
        using var handle = CreateFile(path, 0x80, 7, 0, 3, 0x02200000, 0); // READ_ATTRIBUTES, OPEN_REPARSE_POINT | BACKUP_SEMANTICS.
        return !handle.IsInvalid && GetFileInformationByHandleEx(handle, 9, out var info, 8)
            && IsCloudTag(info.Tag);
    }
    public static bool IsCloudTag(uint tag) => (tag & 0xFFFF0FFFu) == 0x9000001Au;
    [StructLayout(LayoutKind.Sequential)] private struct AttributeTag { public uint Attributes, Tag; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateFileW", SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, uint share, nint security, uint creation, uint flags, nint template);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle handle, int type, out AttributeTag info, uint size);
}