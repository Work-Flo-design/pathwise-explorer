using System.IO;
using System.IO.Compression;
using System.Windows.Controls;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunInteractionChecksAsync(string fixture, Action<bool, string> check)
    {
        var tree = CreateNode("Interaction fixture", fixture);
        Locations.Items.Add(tree);
        tree.IsSelected = true;
        await GoToFavoritesAsync();
        check(Locations.SelectedItem == null && Address.Text == "Schnellzugriff", "Favorites button clears tree selection without selecting another node");
        tree.IsSelected = true;
        var end = DateTime.UtcNow.AddSeconds(10);
        while ((Address.Text != fixture || !Folders.IsEnabled) && DateTime.UtcNow < end) await Task.Delay(25);
        check(Address.Text == fixture, "Previously selected tree node navigates again after Favorites");
        await NavigateAsync(Path.Combine(fixture, "Alpha"));
        check(Folders.Items[0] is BrowserEntry { Name: "..", IsParent: true }, "Parent entry is always first in the middle pane");
        await OpenEntryAsync((BrowserEntry)Folders.Items[0]);
        check(history.Current == fixture, "Opening parent entry navigates one directory up");
        check(Folders.SelectedItem is BrowserEntry { Name: "Alpha" } && rightPath == Path.Combine(fixture, "Alpha"), "Going up selects the departed folder and previews its contents");
        await RefreshAsync();
        await RefreshAsync();
        check(Folders.SelectedItem is BrowserEntry { Name: "Alpha" } && rightPath == Path.Combine(fixture, "Alpha") && Contents.Items.Count == 2, "Repeated refresh preserves the middle selection and right preview");
        var previousSelection = Folders.SelectedItem;
        var previousRightPath = rightPath;
        await ParentMouseActivationAsync(1);
        check(ReferenceEquals(previousSelection, Folders.SelectedItem) && rightPath == previousRightPath, "Single parent activation preserves the existing middle selection and right contents");
        await ClearFolderPreviewAsync();
        check(Folders.SelectedItem == null && history.Current == fixture && rightPath == fixture && Contents.Items.Count == 3, "Clearing the middle selection shows current-folder contents on the right without navigating");
        await NavigateAsync(fixture);
        Contents.SelectedItem = Contents.Items.OfType<BrowserEntry>().Single(x => x.Name == "report.txt");
        check(Summary.Text.Contains("1 Datei") && Summary.Text.EndsWith("ausgewählt") && Summary.Text.Contains("gesamt"), "Right selection updates status with total and selected sizes");
        Contents.UnselectAll();
        check(!Summary.Text.Contains("ausgewählt") && Summary.Text.Contains("gesamt"), "Clearing file selection preserves the total size summary");
        Contents.SelectedItem = Contents.Items.OfType<BrowserEntry>().Single(x => x.Name == "report.txt");
        Folders.UpdateLayout(); Contents.UpdateLayout();
        var middleRow = Folders.ItemContainerGenerator.ContainerFromIndex(0) as ListViewItem;
        var rightRow = Contents.ItemContainerGenerator.ContainerFromIndex(0) as ListViewItem;
        middleRow?.ApplyTemplate(); rightRow?.ApplyTemplate();
        check(middleRow?.Template.FindName("Plain", middleRow) is ContentPresenter { Visibility: System.Windows.Visibility.Visible } && rightRow?.Template.FindName("Details", rightRow) is GridViewRowPresenter { Visibility: System.Windows.Visibility.Visible }, "Shared row template preserves plain middle rows and detailed right rows");
        var menu = BuildContextMenu(Contents);
        var labels = menu.Items.OfType<MenuItem>().Select(x => x.Header as string).ToArray();
        check(new[] { "Öffnen", "Öffnen mit …", "Ausschneiden", "Kopieren", "Einfügen", "Löschen", "Umbenennen", "Als ZIP komprimieren …", "Pfad kopieren", "Eigenschaften" }.All(labels.Contains), "File context menu includes all requested standard actions");
        SortPicker.SelectedIndex = (int)SortField.Created;
        check(sortField == SortField.Created && Contents.Items.Count == 3, "Creation-date sorting applies to the right list");
        sortField = SortField.Name; sortDescending = false; SortPicker.SelectedIndex = 0; ApplySort();
        Locations.Items.Remove(tree);

        var operations = Path.Combine(fixture, "operations");
        var copies = Path.Combine(operations, "copies");
        var moved = Path.Combine(operations, "moved");
        Directory.CreateDirectory(copies); Directory.CreateDirectory(moved);
        var dropParent = CreateNode("Parent target", operations);
        dropParent.Items.Clear();
        var dropChild = CreateNode("Nested drop target", copies);
        dropParent.Items.Add(dropChild);
        Locations.Items.Add(dropParent);
        check(DropDestination(Locations, dropChild) == null, "Left tree never resolves a file-drop destination");
        Locations.Items.Remove(dropParent);
        var original = Path.Combine(operations, "original.txt");
        File.WriteAllText(original, "Keep this original unchanged.");
        check(await ShellActions.TransferAsync([original], operations, TransferAction.Move, 0, true) && File.ReadAllText(original) == "Keep this original unchanged.", "Moving into the same parent is a no-op without a native overwrite dialog");
        check(await ShellActions.TransferAsync([original], operations, TransferAction.Copy, 0, true) && File.Exists(Path.Combine(operations, "original (1).txt")), "Copying in place creates numbered duplicate (1)");
        check(await ShellActions.TransferAsync([original], operations, TransferAction.Copy, 0, true) && File.Exists(Path.Combine(operations, "original (2).txt")) && File.ReadAllText(Path.Combine(operations, "original (1).txt")) == "Keep this original unchanged.", "Copying in place again creates (2) without overwriting (1)");
        check(await ShellActions.TransferAsync([original], copies, TransferAction.Copy, 0, true), "Native Windows copy completes");
        var duplicate = Path.Combine(copies, "original.txt");
        check(File.Exists(original) && File.ReadAllText(duplicate) == File.ReadAllText(original), "Copy retains original and identical contents");
        check(await ShellActions.TransferAsync([duplicate], moved, TransferAction.Move, 0, true), "Native Windows move completes for a copy");
        var movedCopy = Path.Combine(moved, "original.txt");
        check(!File.Exists(duplicate) && File.Exists(movedCopy) && File.Exists(original), "Move changes only the copy location");
        check(await ShellActions.TransferAsync([original], copies, TransferAction.Link, 0, true), "Native .lnk shortcut creation completes");
        var shortcut = Directory.GetFiles(copies, "*.lnk").Single();
        var shortcutTarget = await ShellActions.ReadShortcutTargetAsync(shortcut);
        check(shortcutTarget.Equals(original, StringComparison.OrdinalIgnoreCase), "Shortcut resolves to its original target");
        check(await ShellActions.TransferAsync([operations], copies, TransferAction.Link, 0, true), "Linking a parent folder inside a child is allowed without recursive copying");
        bool rejected = false;
        try { await ShellActions.TransferAsync([operations], copies, TransferAction.Copy, 0, true); } catch (IOException) { rejected = true; }
        check(rejected, "Copying a directory into itself is rejected");
        bool rootProtected = false;
        try { ShellActions.ValidateMutablePaths([Path.GetPathRoot(operations)!]); } catch (IOException) { rootProtected = true; }
        check(rootProtected, "Drive-root guard rejects the path without requesting any file operation");
        check(await ShellActions.RenameAsync(movedCopy, "renamed.txt", 0) && File.Exists(Path.Combine(moved, "renamed.txt")), "Native rename changes a test copy");
        check(await ShellActions.NewFolderAsync(moved, "New folder", 0) && Directory.Exists(Path.Combine(moved, "New folder")), "Native new-folder action completes");
        var zip = Path.Combine(operations, "sample.zip");
        CreateArchive([new("original.txt", original, false, null, null)], zip);
        using (var archive = ZipFile.OpenRead(zip))
        using (var reader = new StreamReader(archive.GetEntry("original.txt")!.Open())) check(reader.ReadToEnd() == File.ReadAllText(original), "ZIP contains the selected test file contents");
        var deleteCopy = Path.Combine(moved, "renamed.txt");
        check(await ShellActions.DeleteAsync([deleteCopy], true, 0, true), "Native permanent delete completes on a previously copied test file only");
        check(!File.Exists(deleteCopy) && File.ReadAllText(original) == "Keep this original unchanged.", "Deletion preserves the original test file");
        var transferData = new System.Windows.DataObject();
        SetTransferOutcome(transferData, TransferAction.Move);
        check(transferData.GetData("Performed DropEffect") is MemoryStream performed && BitConverter.ToInt32(performed.ToArray()) == 0 && transferData.GetData("Logical Performed DropEffect") is MemoryStream logical && BitConverter.ToInt32(logical.ToArray()) == 2, "Optimized move protocol prevents a second source deletion");
        var subtarget = Path.Combine(copies, "Subtarget");
        Directory.CreateDirectory(subtarget);
        var dragCopy = Path.Combine(copies, "drag-copy.txt");
        File.Copy(original, dragCopy);
        var liveTree = CreateNode("Live operation tree", operations);
        Locations.Items.Add(liveTree);
        liveTree.IsExpanded = true;
        var treeDeadline = DateTime.UtcNow.AddSeconds(10);
        while (liveTree.Items.Count == 1 && liveTree.Items[0] is TreeViewItem { Tag: "@placeholder" } && DateTime.UtcNow < treeDeadline) await Task.Delay(25);
        var copyNode = liveTree.Items.OfType<TreeViewItem>().Single(n => InteractionRules.SamePath((string)n.Tag, copies));
        copyNode.IsExpanded = true;
        treeDeadline = DateTime.UtcNow.AddSeconds(10);
        while (copyNode.Items.Count == 1 && copyNode.Items[0] is TreeViewItem { Tag: "@placeholder" } && DateTime.UtcNow < treeDeadline) await Task.Delay(25);
        await NavigateAsync(operations);
        var selectedCopyFolder = Folders.Items.OfType<BrowserEntry>().Single(e => InteractionRules.SamePath(e.FullPath, copies));
        suppressFolderSelection = true;
        try { Folders.SelectedItem = selectedCopyFolder; }
        finally { suppressFolderSelection = false; }
        await LoadRightAsync(selectedCopyFolder);
        check(await TransferAsync([dragCopy], subtarget, TransferAction.Move) && File.Exists(Path.Combine(subtarget, "drag-copy.txt")), "Actual UI transfer pipeline moves a test copy into a subfolder");
        check(Folders.SelectedItem is BrowserEntry selection && InteractionRules.SamePath(selection.FullPath, copies) && InteractionRules.SamePath(rightPath, copies) && copyNode.IsExpanded, "File-operation refresh preserves the middle selection, right preview and expanded tree");
        Locations.Items.Remove(liveTree);
        var iconEntry = new BrowserEntry("sample.txt", "unused.txt", false, null, null);
        var fileIcon = await WindowsIcons.GetAsync(iconEntry);
        var folderIcon = await WindowsIcons.GetAsync(new("Folder", "unused", true, null, null));
        check(fileIcon != null && fileIcon.IsFrozen && folderIcon != null && folderIcon.IsFrozen, "Windows supplies file-type and folder icons without document access");
        check(ReferenceEquals(fileIcon, await WindowsIcons.GetAsync(iconEntry)), "File-type icons are cached by extension");
        await RunLayoutChecksAsync(fixture, check);
    }
}
