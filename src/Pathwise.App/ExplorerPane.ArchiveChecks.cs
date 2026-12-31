using System.Diagnostics;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunArchiveChecksAsync(string fixture, Action<bool, string> check)
    {
        string sevenZip = ArchiveReader.FindEngine() ?? throw new InvalidOperationException("7-Zip is required for the archive checks.");
        string root = Path.Combine(fixture, "archive-fixtures");
        Directory.CreateDirectory(root);
        string input = Path.Combine(root, "source");
        Directory.CreateDirectory(input);
        string sample = Path.Combine(input, "sample.txt");
        File.WriteAllText(sample, "Archivprüfung");

        static async Task RunTool(string file, string workingDirectory, params string[] args)
        {
            var options = new ProcessStartInfo(file)
            {
                WorkingDirectory = workingDirectory, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (string arg in args) options.ArgumentList.Add(arg);
            using var process = Process.Start(options)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            if (process.ExitCode != 0) throw new InvalidOperationException((await errors) + (await output));
        }

        static async Task<string> ReadText(ArchiveReader archive, ArchiveItem item)
        {
            using var result = new MemoryStream();
            await archive.ExtractAsync(item, result, new ArchiveLimits(Path.GetTempPath(), temporary: true), CancellationToken.None);
            return Encoding.UTF8.GetString(result.ToArray());
        }

        string archivePath = Path.Combine(root, "ordinary.zip");
        string innerPath = Path.Combine(root, "inner.zip");
        using (var inner = ZipFile.Open(innerPath, ZipArchiveMode.Create)) inner.CreateEntryFromFile(sample, "inner.txt");
        using (var zip = ZipFile.Open(archivePath, ZipArchiveMode.Create))
        {
            zip.CreateEntry("Ordner/");
            zip.CreateEntryFromFile(sample, "Ordner/note [1].txt");
            zip.CreateEntryFromFile(innerPath, "inner.zip");
            zip.CreateEntry("leer.txt");
        }
        var zone = Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n");
        ArchiveOrigin.Write(archivePath, zone);
        var zipReader = await ArchiveReader.OpenAsync(archivePath, null, CancellationToken.None);
        var note = zipReader.Entries.Single(item => item.Name == "note [1].txt");
        check(zipReader.Entries.Any(item => item.Name == "Ordner" && item.IsDirectory) && await ReadText(zipReader, note) == "Archivprüfung",
            "ZIP folders are reconstructed and literal names extract correctly");
        check(await ReadText(zipReader, zipReader.Entries.Single(item => item.Name == "leer.txt")) == "", "Empty ZIP entries extract successfully");
        var scratchBudget = new ArchiveLimits(root, temporary: true);
        try
        {
            scratchBudget.CheckFileSize(16L * 1024 * 1024 * 1024 + 1);
            check(false, "Temporary TAR streams are limited before writing");
        }
        catch (IOException error) when (error.Message.Contains("Grössenlimit"))
        {
            check(true, "Temporary TAR streams are limited before writing");
        }

        string destination = Path.Combine(root, "extracted");
        await ArchiveExport.StoreAsync(zipReader, zipReader.Entries, destination, "", _ => Task.FromResult(ArchiveConflict.Cancel), CancellationToken.None);
        var extracted = Path.Combine(destination, "Ordner", note.Name);
        check(ArchiveOrigin.Read(extracted)?.SequenceEqual(zone) == true, "Extracting preserves the archive Internet zone");
        File.WriteAllText(extracted, "existing");
        await ArchiveExport.StoreAsync(zipReader, [note], destination, "", _ => Task.FromResult(ArchiveConflict.Skip), CancellationToken.None);
        check(File.ReadAllText(extracted) == "existing", "Skipping a conflict preserves the existing file");
        await ArchiveExport.StoreAsync(zipReader, [note], destination, "", _ => Task.FromResult(ArchiveConflict.Replace), CancellationToken.None);
        check(File.ReadAllText(extracted) == "Archivprüfung", "Replacing a conflict commits the complete extracted file");
        using (var cancel = new CancellationTokenSource())
        {
            try
            {
                await ArchiveExport.StoreAsync(zipReader, [note], destination, "", _ =>
                {
                    cancel.Cancel();
                    return Task.FromResult(ArchiveConflict.Replace);
                }, cancel.Token);
                check(false, "Cancelling an export preserves existing files and removes partial files");
            }
            catch (OperationCanceledException)
            {
                check(File.ReadAllText(extracted) == "Archivprüfung" &&
                    !Directory.EnumerateFiles(Path.GetDirectoryName(extracted)!, ".pathwise-archive-*.tmp").Any(),
                    "Cancelling an export preserves existing files and removes partial files");
            }
        }
        string windowsDestination = Path.Combine(root, "windows-zip-paste");
        Directory.CreateDirectory(windowsDestination);
        check(await ShellActions.CopyFixtureShellSelectionAsync(Path.Combine(archivePath, "Ordner"), windowsDestination),
            "Windows accepts a native ZIP folder object for copying");
        string windowsExtracted = Path.Combine(windowsDestination, "Ordner", note.Name);
        for (int attempt = 0; attempt < 40 && !File.Exists(windowsExtracted); attempt++) await Task.Delay(100);
        check(File.Exists(windowsExtracted) && File.ReadAllText(windowsExtracted) == "Archivprüfung",
            "Pasting the Windows ZIP object preserves the folder and its files");
        check(!ShellActions.CanFormatDrive(root) && !ShellActions.CanFormatDrive(Path.GetPathRoot(Environment.SystemDirectory)!)
            && !ShellActions.CanFormatDrive(@"\\server\share\"), "Folders, the Windows system drive and network paths offer no format command");

        string enclosingArchive = Path.Combine(root, "leer.txt");
        File.Copy(archivePath, enclosingArchive);
        byte[] originalArchive = File.ReadAllBytes(enclosingArchive);
        bool refusedReplacement = false;
        try
        {
            var sameName = zipReader.Entries.Single(item => item.Name == "leer.txt");
            await ArchiveExport.StoreAsync(zipReader, [sameName], root, "",
                _ => Task.FromResult(ArchiveConflict.Replace), CancellationToken.None, enclosingArchive);
        }
        catch (IOException ex) when (ex.Message.Contains("Quellarchiv", StringComparison.Ordinal))
        {
            refusedReplacement = true;
        }
        check(refusedReplacement && File.ReadAllBytes(enclosingArchive).SequenceEqual(originalArchive),
            "Extracting from an inner archive cannot replace the enclosing source file");

        string encrypted = Path.Combine(root, "password.7z");
        const string password = "archive-check-password";
        await RunTool(sevenZip, input, "a", "-p" + password, "-mhe=on", encrypted, "sample.txt");
        try
        {
            await ArchiveReader.OpenAsync(encrypted, null, CancellationToken.None);
            check(false, "A header-encrypted 7z file requires a password");
        }
        catch (ArchivePasswordRequiredException) { check(true, "A header-encrypted 7z file requires a password"); }
        var encryptedReader = await ArchiveReader.OpenAsync(encrypted, password, CancellationToken.None);
        check(await ReadText(encryptedReader, encryptedReader.Entries.Single()) == "Archivprüfung", "An encrypted 7z file opens and extracts with its password");

        string large = Path.Combine(input, "large.txt");
        File.WriteAllText(large, new string('x', 4096));
        string split = Path.Combine(root, "split.7z");
        await RunTool(sevenZip, input, "a", "-mx=0", "-v1k", split, "large.txt");
        var multipart = await ArchiveReader.OpenAsync(split + ".002", null, CancellationToken.None);
        check((await ReadText(multipart, multipart.Entries.Single())).Length == 4096, "Selecting a subsequent volume resolves the first volume and reads the complete file");

        string cab = Path.Combine(root, "archive.cab");
        await RunTool(Path.Combine(Environment.SystemDirectory, "makecab.exe"), root, sample, cab);
        var cabinet = await ArchiveReader.OpenAsync(cab, null, CancellationToken.None);
        check(await ReadText(cabinet, cabinet.Entries.Single()) == "Archivprüfung", "CAB lists and extracts the embedded file");

        string tar = Path.Combine(root, "archive.tar");
        TarFile.CreateFromDirectory(input, tar, includeBaseDirectory: false);
        var tarReader = await ArchiveReader.OpenAsync(tar, null, CancellationToken.None);
        check(await ReadText(tarReader, tarReader.Entries.Single(item => item.Name == "sample.txt")) == "Archivprüfung", "TAR lists and extracts files");
        string gzip = tar + ".gz";
        await using (var gzipFile = File.Create(gzip))
        await using (var compression = new GZipStream(gzipFile, CompressionLevel.Fastest))
        await using (var tarFile = File.OpenRead(tar))
            await tarFile.CopyToAsync(compression);

        await NavigateAsync(root);
        Contents.SelectedItem = Contents.Items.OfType<BrowserEntry>().Single(entry => entry.FullPath == archivePath);
        check(BuildContextMenu(Contents).Items.OfType<MenuItem>().Any(item => Equals(item.Header, "Alle extrahieren …")),
            "The ordinary archive context menu offers Extract All");
        check(Folders.Items.OfType<BrowserEntry>().Any(entry => entry.FullPath == archivePath && !entry.IsDirectory),
            "The middle folder list shows the ZIP without changing its file type or icon");
        await OpenEntryAsync((BrowserEntry)Contents.SelectedItem);
        var view = archiveView ?? throw new InvalidOperationException("The archive view did not open.");
        check(view.ArchiveFolders.Items.Count == 3 && view.ArchiveContents.Items.Count == 3
            && Locations.Visibility == Visibility.Visible, "An ordinary archive opens inside the existing three-pane Explorer");
        string folderPath = Path.Combine(archivePath, "Ordner");
        check(Address.Text == archivePath && view.ArchiveFolders.Items.OfType<ArchiveItem>().Single(item => item.Name == "Ordner").DisplayEntry.Size == "",
            "The archive keeps its full filesystem path and folder size is blank");
        await NavigateAsync(folderPath);
        check(Address.Text == folderPath && view.ArchiveContents.Items.OfType<ArchiveItem>().Single().Name == note.Name,
            "A full path enters the folder inside the archive");
        await NavigateAsync(history.BackTarget, -1);
        check(Address.Text == archivePath && ForwardButton.IsEnabled, "Back restores the archive root and enables Forward");
        await NavigateAsync(history.ForwardTarget, 1);
        check(Address.Text == folderPath, "Forward restores the previous path inside the archive");
        await NavigateUpAsync();
        await NavigateUpAsync();
        check(archiveView == null && Address.Text == root, "Going up from the archive returns to its filesystem folder");
        await NavigateAsync(history.BackTarget, -1);
        view = archiveView ?? throw new InvalidOperationException("Back did not reopen the archive.");
        view.ArchiveContents.SelectedItem = view.ArchiveContents.Items.OfType<ArchiveItem>().Single(item => item.Name == "Ordner");
        DataObject? exported = null;
        await view.ExportSelectionAsync(data =>
        {
            string[] paths = (string[])data.GetData(DataFormats.FileDrop)!;
            check(data.GetDataPresent(ArchiveBrowser.DragFormat) && paths.Length == 1
                && File.ReadAllText(Path.Combine(paths[0], "note [1].txt")) == "Archivprüfung",
                "Clipboard and drag supply a Windows copy payload for the selected folder and its files");
            exported = data;
            return true;
        });
        string splitDestination = Path.Combine(root, "split-paste");
        Directory.CreateDirectory(splitDestination);
        Host.SetSplit(true);
        try
        {
            var lower = Host.LowerPane ?? throw new InvalidOperationException("The lower pane did not open.");
            for (int attempt = 0; attempt < 100 && !lower.HasNavigated; attempt++) await Task.Delay(20);
            await lower.NavigateAsync(splitDestination);
            await lower.PasteAsync(splitDestination, exported, 0);
            check(File.Exists(Path.Combine(splitDestination, "Ordner", note.Name)) && ReferenceEquals(archiveView, view),
                "Pasting an exported ZIP folder into the lower pane preserves its files and keeps the upper archive open");
            check(ArchiveOrigin.Read(Path.Combine(splitDestination, "Ordner", note.Name))?.SequenceEqual(zone) == true,
                "Pasting in split mode preserves the Internet zone");

            if (Environment.GetCommandLineArgs().Contains("--archive-clipboard-check"))
            {
                var previous = Clipboard.GetDataObject();
                string clipboardTarget = Path.Combine(root, "real-clipboard-paste");
                Directory.CreateDirectory(clipboardTarget);
                await lower.NavigateAsync(clipboardTarget);
                uint testSequence = 0;
                try
                {
                    await view.CopyAsync();
                    testSequence = ClipboardSequenceNumber();
                    await lower.PasteFromClipboardAsync(clipboardTarget, 0);
                    string pasted = Path.Combine(clipboardTarget, "Ordner", note.Name);
                    check(File.Exists(pasted) && ArchiveOrigin.Read(pasted)?.SequenceEqual(zone) == true,
                        "Actual Windows clipboard round-trip works across the split and preserves the Internet zone");
                }
                finally
                {
                    if (testSequence != 0 && ClipboardSequenceNumber() == testSequence)
                    {
                        if (previous == null) Clipboard.Clear();
                        else Clipboard.SetDataObject(previous, copy: false);
                    }
                }
            }
        }
        finally { Host.SetSplit(false); }
        await view.OpenChildAsync(view.ArchiveContents.Items.OfType<ArchiveItem>().Single(item => item.Name == "inner.zip"));
        check(view.ArchiveContents.Items.OfType<ArchiveItem>().Single().Name == "inner.txt", "A nested archive opens inside the archive view");
        view.ArchiveContents.SelectedIndex = 0;
        await view.ExportSelectionAsync(data =>
        {
            var paths = (string[])data.GetData(DataFormats.FileDrop)!;
            check(ArchiveOrigin.Read(paths.Single())?.SequenceEqual(zone) == true,
                "Files exported from a nested archive inherit the outer archive Internet zone");
            return false;
        });
        await view.UpAsync();
        check(view.ArchiveContents.Items.Count == 3, "Leaving the nested archive restores its parent");
        CloseArchive();
        await OpenArchiveAsync(gzip);
        check(archiveView?.ArchiveContents.Items.OfType<ArchiveItem>().Any(item => item.Name == "sample.txt") == true,
            "TAR.GZ directly shows the entries of the enclosed TAR");
        CloseArchive();

        foreach (var (extension, format) in new[] { ("bz2", "-j"), ("xz", "-J"), ("zst", "--zstd"), ("lzma", "--lzma") })
        {
            string wrapped = tar + "." + extension;
            await RunTool(Path.Combine(Environment.SystemDirectory, "tar.exe"), input, format, "-cf", wrapped, "sample.txt");
            await OpenArchiveAsync(wrapped);
            check(archiveView?.ArchiveContents.Items.OfType<ArchiveItem>().SingleOrDefault()?.Name == "sample.txt",
                $"TAR.{extension} directly shows the entries of the enclosed TAR");
            CloseArchive();
        }

        string document = Path.Combine(root, "example.docx");
        File.Copy(innerPath, document);
        await NavigateAsync(root);
        Contents.SelectedItem = Contents.Items.OfType<BrowserEntry>().Single(entry => entry.FullPath == document);
        check(BuildContextMenu(Contents).Items.OfType<MenuItem>().Any(item => Equals(item.Header, "Inhalt anzeigen")),
            "A technical ZIP-based document has a separate Inspect command");
        await InspectContainerAsync(document);
        var inspector = Host.OwnedWindows.OfType<Window>().Single(window => window.Content is ArchiveBrowser);
        check(inspector.Content is ArchiveBrowser tool && tool.ArchiveFolders.Visibility == Visibility.Collapsed
            && tool.ArchiveContents.Items.Count == 1, "The technical inspector displays a single archive pane");
        inspector.Close();

        string? rar = Environment.GetCommandLineArgs().FirstOrDefault(arg => arg.StartsWith("--archive-rar=", StringComparison.Ordinal));
        if (rar != null)
        {
            var rarReader = await ArchiveReader.OpenAsync(rar["--archive-rar=".Length..], null, CancellationToken.None);
            check(await ReadText(rarReader, rarReader.Entries.Single(item => item.Name == "helloworld.txt")) == "hello libarchive test suite!\n",
                "The public libarchive RAR5 reference archive lists and extracts correctly");
        }
    }
}

internal static partial class ShellActions
{
    internal static Task<bool> CopyFixtureShellSelectionAsync(string virtualPath, string destination) =>
        PasteShellObjectsAsync(destination, 0, () => OpenShellUiObject<System.Runtime.InteropServices.ComTypes.IDataObject>(virtualPath));
}
