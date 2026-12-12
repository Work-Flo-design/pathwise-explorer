using System.IO;

namespace Pathwise.App;

internal enum ArchiveConflict { Replace, Skip, Cancel }

internal static class ArchiveExport
{
    private static int clearedOldExports;

    internal static string NewScratchDirectory()
    {
        string root = Path.Combine(Path.GetTempPath(), "PathWise-Archives");
        Directory.CreateDirectory(root);
        RejectReparse(root);
        if (Interlocked.Exchange(ref clearedOldExports, 1) == 0)
            foreach (var folder in new DirectoryInfo(root).EnumerateDirectories())
            {
                if (!Guid.TryParseExact(folder.Name, "N", out _) || folder.LastWriteTimeUtc >= DateTime.UtcNow.AddDays(-1) ||
                    (folder.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                try { folder.Delete(recursive: true); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        string path = Path.Combine(root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    internal static ArchiveItem[] ExpandSelection(ArchiveReader archive, IReadOnlyCollection<ArchiveItem> selected) =>
        archive.Entries.Where(item => selected.Any(root => item.Path == root.Path
            || (root.IsDirectory && item.Path.StartsWith(root.Path + "/", StringComparison.Ordinal)))).ToArray();

    internal static async Task StoreAsync(ArchiveReader archive, IReadOnlyCollection<ArchiveItem> all, string destination,
        string relativeTo, Func<string, Task<ArchiveConflict>> conflict, CancellationToken token, string? origin = null)
    {
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        EnsureDirectory(root);
        foreach (var entry in all)
        {
            token.ThrowIfCancellationRequested();
            string relative = relativeTo.Length == 0 ? entry.Path : entry.Path[(relativeTo.Length + 1)..];
            string output = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
            if (!string.Equals(output, root, StringComparison.OrdinalIgnoreCase) &&
                !output.StartsWith(Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Ein Archiv-Eintrag liegt ausserhalb des gewählten Zielordners.");
            if (entry.IsDirectory) { EnsureDirectory(output); continue; }
            string outputVolume = ArchiveReader.FirstVolume(output);
            if (Pathwise.Core.InteractionRules.SamePath(outputVolume, archive.FilePath)
                || (origin != null && Pathwise.Core.InteractionRules.SamePath(outputVolume, ArchiveReader.FirstVolume(origin))))
                throw new IOException("Das Quellarchiv kann beim Extrahieren nicht ersetzt werden.");
            EnsureDirectory(Path.GetDirectoryName(output)!);

            bool replace = File.Exists(output);
            if (replace)
            {
                RejectReparse(output);
                switch (await conflict(output))
                {
                    case ArchiveConflict.Skip: continue;
                    case ArchiveConflict.Cancel: throw new OperationCanceledException();
                }
            }
            else if (Directory.Exists(output))
                throw new IOException($"Im Ziel gibt es bereits einen Ordner namens «{Path.GetFileName(output)}».");

            string temporary = Path.Combine(Path.GetDirectoryName(output)!, ".pathwise-archive-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    65536, FileOptions.Asynchronous | FileOptions.SequentialScan))
                    await archive.ExtractAsync(entry, stream, token);
                token.ThrowIfCancellationRequested();
                EnsureDirectory(Path.GetDirectoryName(output)!);
                if (replace) RejectReparse(output);
                File.Move(temporary, output, overwrite: replace);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }

    private static void EnsureDirectory(string path)
    {
        var directory = new DirectoryInfo(path);
        if (directory.Parent is { } parent) EnsureDirectory(parent.FullName);
        if (!directory.Exists) directory.Create();
        RejectReparse(directory.FullName);
    }

    private static void RejectReparse(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Der Zielpfad enthält einen verknüpften oder umgeleiteten Eintrag.");
    }
}
