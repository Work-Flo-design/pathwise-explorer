using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private IReadOnlyList<BrowserEntry> rightEntries = Array.Empty<BrowserEntry>();
    private SortField sortField;
    private bool sortDescending;
    private bool fileOperationBusy;
    private bool readingClipboard;
    private FrameworkElement? activePane;
    private Point dragStart;
    private bool canStartDrag;
    private bool dragInProgress;
    private ListViewItem? deferredSelection;

    private void UpdateSortDirectionButton()
    {
        SortDirection.Content = sortDescending ? "Absteigend" : "Aufsteigend";
        ActionIcon.SetGlyph(SortDirection, sortDescending ? ActionIcon.Down : ActionIcon.Up);
    }

    private void InitializeInteractions()
    {
        bool wasApplying = applyingPreferences;
        applyingPreferences = true;
        try { SortPicker.SelectedIndex = (int)sortField; }
        finally { applyingPreferences = wasApplying; }
        UpdateSortDirectionButton();
        foreach (var pane in new FrameworkElement[] { Folders, Contents, Locations })
        {
            pane.AllowDrop = true;
            pane.ContextMenu = new ContextMenu();
            pane.ContextMenuOpening += Pane_ContextMenuOpening;
            pane.PreviewMouseRightButtonDown += Pane_RightClick;
            pane.PreviewMouseLeftButtonDown += Pane_MouseDown;
            pane.PreviewMouseLeftButtonUp += Pane_MouseUp;
            pane.PreviewMouseMove += Pane_MouseMove;
            pane.PreviewKeyDown += Pane_ActionKey;
            pane.DragOver += Pane_DragOver;
            pane.Drop += Pane_Drop;
            pane.GotKeyboardFocus += (_, _) => activePane = pane;
        }
        activePane = Contents;
        Contents.SelectionChanged += Contents_SelectionChanged;
        Folders.MouseMove += FolderHover_Move;
        Folders.MouseLeave += (_, _) => CancelFolderHover();
        InitializeColumnMetrics();
        InitializeNameSelection();
    }

    private IReadOnlyList<BrowserEntry>? sortedSnapshot;
    private BrowserEntry[] sortedEntries = [];
    private SortField cachedSortField;
    private bool cachedSortDescending;
    private bool suppressSummary;
    private object? summarySource;
    private EntryTotals visibleTotals, selectedTotals;

    private void ApplySort(EntryTotals? preparedTotals = null)
    {
        if (SearchActive && !applyingSearchPresentation
            && (!ReferenceEquals(sortedSnapshot, rightEntries) || cachedSortField != sortField || cachedSortDescending != sortDescending))
        { _ = ResortSearchAsync(); return; }
        EnsureRightFilter();
        if (!ReferenceEquals(sortedSnapshot, rightEntries) || cachedSortField != sortField || cachedSortDescending != sortDescending)
        {
            sortedEntries = InteractionRules.Sort(rightEntries, sortField, sortDescending);
            sortedSnapshot = rightEntries;
            cachedSortField = sortField;
            cachedSortDescending = sortDescending;
        }
        var next = rightEmptyPaths.Count == 0 ? sortedEntries
            : sortedEntries.Where(e => !e.IsDirectory || !rightEmptyPaths.Contains(e.FullPath)).ToArray();
        if (!ReferenceEquals(Contents.ItemsSource, next))
        {
            var selected = Contents.SelectedItems.OfType<BrowserEntry>().Select(x => x.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
            suppressSummary = true;
            try
            {
                Contents.ItemsSource = next;
                if (preparedTotals.HasValue && rightEmptyPaths.Count == 0)
                { summarySource = next; visibleTotals = preparedTotals.Value; }
                if (selected.Count > 0) Contents.RestoreSelection(next.Where(e => selected.Contains(e.FullPath)));
            }
            finally { suppressSummary = false; }
        }
        RightEmpty.Visibility = Contents.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateSummary();
    }

    private void Contents_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        foreach (var entry in e.RemovedItems.OfType<BrowserEntry>()) selectedTotals = selectedTotals.Add(entry, -1);
        foreach (var entry in e.AddedItems.OfType<BrowserEntry>()) selectedTotals = selectedTotals.Add(entry);
        UpdateSummary();
    }
    private void Sort_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (SortPicker.SelectedIndex < 0 || applyingPreferences) return;
        sortField = (SortField)SortPicker.SelectedIndex;
        if (ready) { RememberFolderSort(); ApplySort(); }
    }
    private void SortDirection_Click(object sender, RoutedEventArgs e)
    {
        sortDescending = !sortDescending;
        UpdateSortDirectionButton();
        RememberFolderSort();
        ApplySort();
    }
    private void Column_Click(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not GridViewColumnHeader { Column: not null } header) return;
        var field = (header.Column.Header as string) switch { "Typ" => SortField.Kind, "Grösse" => SortField.Size, "Erstellt" => SortField.Created, "Geändert" => SortField.Modified, _ => SortField.Name };
        if (sortField == field) sortDescending = !sortDescending;
        else { sortField = field; sortDescending = false; }
        bool wasApplying = applyingPreferences;
        applyingPreferences = true;
        try { SortPicker.SelectedIndex = (int)sortField; }
        finally { applyingPreferences = wasApplying; }
        UpdateSortDirectionButton();
        RememberFolderSort();
        ApplySort();
    }

    private BrowserEntry[] SelectedEntries(FrameworkElement pane)
    {
        if (pane is ListView list) return list.SelectedItems.OfType<BrowserEntry>().Where(e => !e.IsParent).ToArray();
        if (pane == Locations && Locations.SelectedItem is TreeViewItem { Tag: string path } node && !path.StartsWith('@')) return [new((string)node.Header, path, true, null, null)];
        return [];
    }
    private static T? ClosestContainer<T>(DependencyObject? source) where T : DependencyObject
    {
        for (var node = source; node != null; node = node is Visual or Visual3D ? VisualTreeHelper.GetParent(node) : node is FrameworkContentElement content ? content.Parent : LogicalTreeHelper.GetParent(node))
            if (node is T match) return match;
        return null;
    }
    private string? ContainerPath(FrameworkElement pane) => pane == Contents ? rightPath : pane == Folders ? history.Current : Locations.SelectedItem is TreeViewItem { Tag: string path } && !path.StartsWith('@') ? path : null;
    private void Pane_RightClick(object sender, MouseButtonEventArgs e)
    {
        activePane = (FrameworkElement)sender;
        if (sender is ListView list)
        {
            var item = ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) as ListViewItem;
            if (item == null) list.UnselectAll();
            else if (!item.IsSelected) { list.UnselectAll(); item.IsSelected = true; }
        }
        else if (sender == Locations && ClosestContainer<TreeViewItem>(e.OriginalSource as DependencyObject) is { } node) node.IsSelected = true;
    }
    private void Pane_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        var pane = (FrameworkElement)sender;
        pane.ContextMenu = BuildContextMenu(pane, pane.ContextMenu);
    }
    private ContextMenu BuildContextMenu(FrameworkElement pane, ContextMenu? existing = null)
    {
        if (pane == Locations && Locations.SelectedItem is TreeViewItem { Tag: RecycleBinTag })
        {
            var recycleMenu = existing ?? new ContextMenu();
            recycleMenu.Items.Clear();
            var open = new MenuItem { Header = "Öffnen" };
            open.Click += async (_, _) => await OpenRecycleBinAsync();
            recycleMenu.Items.Add(open);
            return recycleMenu;
        }
        var selected = SelectedEntries(pane);
        var destination = selected is [{ IsDirectory: true } folder] ? folder.FullPath : ContainerPath(pane);
        var menu = existing ?? new ContextMenu();
        menu.Items.Clear();
        void Add(string label, string command, bool enabled)
        {
            var item = new MenuItem { Header = label, IsEnabled = enabled && !fileOperationBusy };
            item.Click += async (_, _) => await ExecuteCommandAsync(command, selected, destination);
            menu.Items.Add(item);
        }
        bool any = selected.Length > 0;
        bool one = selected.Length == 1;
        bool mutable = any && selected.All(x => !InteractionRules.IsRoot(x.FullPath));
        Add("Öffnen", "open", any);
        if (pane == Contents && SearchActive) Add("Übergeordneten Ordner öffnen", "search-parent", one);
        if (selected is [{ IsDirectory: true } pinFolder])
        {
            bool pinned = IsQuickAccessPinned(pinFolder.FullPath);
            Add(pinned ? "Von Schnellzugriff lösen" : "An Schnellzugriff anheften", pinned ? "quick-unpin" : "quick-pin", !quickAccessBusy);
        }
        Add("Öffnen mit …", "openwith", one && !selected[0].IsDirectory);
        if (selected is [{ IsDirectory: false } archiveEntry])
        {
            if (ArchiveReader.IsArchive(archiveEntry.Name)) Add("Alle extrahieren …", "archive-extract", true);
            else if (ArchiveReader.IsContainer(archiveEntry.Name)) Add("Inhalt anzeigen", "archive-inspect", true);
        }
        if (one && Path.GetExtension(selected[0].Name).Equals(".exe", StringComparison.OrdinalIgnoreCase)) Add("Als Administrator ausführen", "admin", true);
        menu.Items.Add(new Separator());
        Add("Ausschneiden", "cut", mutable); Add("Kopieren", "copy", mutable);
        Add("Einfügen", "paste", destination != null && HasClipboardFiles());
        Add("Löschen", "delete", mutable); Add("Umbenennen", "rename", one && mutable);
        if (destination != null) menu.Items.Add(BuildNewMenu(menu, destination));
        menu.Items.Add(new Separator());
        Add("Als ZIP komprimieren …", "zip", mutable);
        if (selected is [{ IsDirectory: true } drive] && ShellActions.CanFormatDrive(drive.FullPath))
            Add("Formatieren …", "format-drive", true);
        Add("Pfad kopieren", "path", any);
        Add("Eigenschaften", "properties", any);
        return menu;
    }

    private MenuItem BuildNewMenu(ContextMenu context, string destination)
    {
        var submenu = new MenuItem { Header = "Neu", IsEnabled = !fileOperationBusy };
        submenu.Items.Add(new MenuItem { Header = "Wird geladen …", IsEnabled = false });
        ShellNewMenu? entries = null;
        submenu.SubmenuOpened += (_, e) =>
        {
            if (!ReferenceEquals(e.Source, submenu) || entries != null) return;
            submenu.Items.Clear();
            try
            {
                entries = new ShellNewMenu(destination);
                foreach (var entry in entries.Items)
                {
                    var item = new MenuItem { Header = entry.Label, IsEnabled = entry.Enabled };
                    item.Click += async (_, _) =>
                    {
                        try
                        {
                            await RunFileOperation(() =>
                            {
                                entries!.Invoke(entry, new WindowInteropHelper(Host).Handle);
                                return Task.FromResult(true);
                            }, [destination]);
                        }
                        catch (Exception error) when (error is System.Runtime.InteropServices.ExternalException
                            or UnauthorizedAccessException or InvalidOperationException or IOException)
                        {
                            Status.Text = "Neu: " + error.Message;
                        }
                    };
                    submenu.Items.Add(item);
                }
                if (submenu.Items.Count != 0) return;
            }
            catch (Exception error) when (error is System.Runtime.InteropServices.ExternalException
                or InvalidCastException or UnauthorizedAccessException or InvalidOperationException or IOException)
            {
                Status.Text = "Das Windows-Untermenü konnte nicht geladen werden: " + error.Message;
            }
            var folder = new MenuItem { Header = "Ordner" };
            folder.Click += async (_, _) => await ExecuteCommandAsync("new", [], destination);
            submenu.Items.Add(folder);
        };
        RoutedEventHandler? closed = null;
        closed = (_, _) =>
        {
            context.Closed -= closed;
            Dispatcher.BeginInvoke(() => { entries?.Dispose(); entries = null; }, System.Windows.Threading.DispatcherPriority.Background);
        };
        context.Closed += closed;
        return submenu;
    }
    private static bool HasClipboardFiles()
    {
        return IsClipboardFormatAvailable(15) || ClipboardShellFormats.Any(IsClipboardFormatAvailable);
    }

    private static readonly uint[] ClipboardShellFormats =
        [RegisterClipboardFormat("Shell IDList Array"), RegisterClipboardFormat("FileGroupDescriptorW"), RegisterClipboardFormat("FileGroupDescriptor")];

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern uint RegisterClipboardFormat(string format);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool IsClipboardFormatAvailable(uint format);

    private static bool HasShellClipboardObjects(IDataObject? data) => data != null &&
        (data.GetDataPresent("Shell IDList Array", false) || data.GetDataPresent("FileGroupDescriptorW", false)
            || data.GetDataPresent("FileGroupDescriptor", false));

    private async Task PasteFromClipboardAsync(string destination, nint owner)
    {
        if (readingClipboard) return;
        readingClipboard = true;
        try { await PasteFromClipboardCoreAsync(destination, owner); }
        finally { readingClipboard = false; }
    }

    private async Task PasteFromClipboardCoreAsync(string destination, nint owner)
    {
        Status.Text = "Zwischenablage wird gelesen …";
        var payload = await ShellActions.StaAsync(() =>
        {
            uint sequence = ClipboardSequenceNumber();
            var clipboard = Clipboard.GetDataObject();
            if (clipboard?.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } paths)
                return (Sequence: sequence, Paths: Array.Empty<string>(), Cut: false, Virtual: HasShellClipboardObjects(clipboard));
            return (Sequence: sequence, Paths: paths, Cut: IsCut(clipboard), Virtual: false);
        });

        if (payload.Virtual)
        {
            await RunFileOperation(() => ShellActions.PasteShellObjectsAsync(destination, owner), [destination]);
            return;
        }
        if (payload.Paths.Length == 0) { Status.Text = ""; return; }
        var action = payload.Cut ? TransferAction.Move : TransferAction.Copy;
        if (!await TransferAsync(payload.Paths, destination, action)) return;
        if (action == TransferAction.Copy && payload.Paths.All(ArchiveExport.IsScratchPath)) return;
        await ShellActions.StaAsync(() =>
        {
            if (ClipboardSequenceNumber() != payload.Sequence || Clipboard.GetDataObject() is not { } original) return false;
            SetTransferOutcome(original, action, true);
            if (payload.Cut && ClipboardSequenceNumber() == payload.Sequence) Clipboard.Clear();
            return true;
        });
    }

    private static bool IsCut(IDataObject clipboard) =>
        clipboard.GetData("Preferred DropEffect") is MemoryStream { Length: >= 4 } effect
        && BitConverter.ToInt32(effect.ToArray()) == 2;

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetClipboardSequenceNumber")]
    private static extern uint ClipboardSequenceNumber();

    private async Task PasteAsync(string destination, IDataObject? clipboard, nint owner)
    {
        if (clipboard?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } sources)
        {
            bool cut = IsCut(clipboard);
            var action = cut ? TransferAction.Move : TransferAction.Copy;
            if (!await TransferAsync(sources, destination, action)) return;
            SetTransferOutcome(clipboard, action, true);
            if (cut && Clipboard.ContainsFileDropList() &&
                Clipboard.GetFileDropList().Cast<string>().SequenceEqual(sources, StringComparer.OrdinalIgnoreCase))
                Clipboard.Clear();
        }
        else if (HasShellClipboardObjects(clipboard))
            await RunFileOperation(() => ShellActions.PasteShellObjectsAsync(destination, owner), [destination]);
    }

    private async void Toolbar_Action(object sender, RoutedEventArgs e)
    {
        var pane = activePane ?? Contents;
        string command = (string)((Button)sender).Tag;
        if (archiveView != null)
        {
            if (command == "copy") await archiveView.CopyAsync();
            else Status.Text = "Das Archiv ist schreibgeschützt.";
            return;
        }
        await ExecuteCommandAsync(command, SelectedEntries(pane), CommandDestination(pane, command));
    }

    private string? CommandDestination(FrameworkElement pane, string command) =>
        Host.IsSplit && command == "paste" && pane == Folders && Folders.SelectedItem is BrowserEntry { IsParent: false } folder
            ? folder.FullPath : ContainerPath(pane);

    private async void Pane_ActionKey(object sender, KeyEventArgs e) => await HandleFileKeyAsync((FrameworkElement)sender, e);

    private async Task HandleFileKeyAsync(FrameworkElement pane, KeyEventArgs e)
    {
        string? command = null;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (Keyboard.Modifiers == ModifierKeys.Control) command = key switch { Key.C => "copy", Key.X => "cut", Key.V => "paste", _ => null };
        else if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && key == Key.N) command = "new";
        else if (key == Key.Delete) command = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? "delete-permanent" : "delete";
        else if (key == Key.F2) command = "rename";
        else if (key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Alt) command = "properties";
        if (command == null) return;
        e.Handled = true;
        await ExecuteCommandAsync(command, SelectedEntries(pane), CommandDestination(pane, command));
    }

    private async Task ExecuteCommandAsync(string command, BrowserEntry[] selected, string? destination)
    {
        if (IsLoadingView) { Status.Text = "Bitte warten, der Ordnerinhalt wird geladen."; return; }
        if (Host.HasRunningFileOperation) { Status.Text = "Eine Dateiaktion läuft bereits."; return; }
        try
        {
            var owner = new WindowInteropHelper(Host).Handle;
            switch (command)
            {
                case "format-drive":
                    if (selected is [var drive])
                        await RunFileOperation(() => Task.FromResult(ShellActions.FormatDrive(drive.FullPath, owner)), [drive.FullPath]);
                    break;
                case "archive-extract":
                    if (selected is [var archive]) await OpenArchiveAsync(archive.FullPath, extract: true);
                    break;
                case "archive-inspect":
                    if (selected is [var container]) await InspectContainerAsync(container.FullPath);
                    break;
                case "search-parent": if (selected is [var result]) await OpenSearchParentAsync(result); break;
                case "open": foreach (var entry in selected) await OpenEntryAsync(entry); break;
                case "quick-pin": case "quick-unpin":
                    if (selected is [var pinFolder]) await SetQuickAccessPinnedAsync(pinFolder, command == "quick-pin");
                    break;
                case "openwith": if (selected.Length == 1) ShellActions.OpenWith(selected[0].FullPath, owner); break;
                case "properties":
                    if (selected.Length == 1) ShellActions.Properties(selected[0].FullPath, owner);
                    else if (selected.Length > 1) new SelectionPropertiesWindow(selected, EnsureSearchIndex) { Owner = Host }.Show();
                    break;
                case "admin": if (selected.Length == 1) Process.Start(new ProcessStartInfo(selected[0].FullPath) { UseShellExecute = true, Verb = "runas" }); break;
                case "path": if (selected.Length > 0) Clipboard.SetText(string.Join(Environment.NewLine, selected.Select(x => x.FullPath))); break;
                case "copy": case "cut":
                    if (selected.Length == 0) break;
                    var data = new DataObject();
                    var paths = new StringCollection(); paths.AddRange(selected.Select(x => x.FullPath).ToArray());
                    data.SetFileDropList(paths);
                    data.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes(command == "cut" ? 2 : 1)));
                    Clipboard.SetDataObject(data, true);
                    Status.Text = command == "cut" ? "Auswahl zum Verschieben vorgemerkt." : "Auswahl kopiert.";
                    break;
                case "paste":
                    if (destination != null) await PasteFromClipboardAsync(destination, owner);
                    break;
                case "new":
                    if (destination == null) break;
                    var name = AskName("Neuer Ordner", "Ordnername", "Neuer Ordner");
                    if (name != null) await RunFileOperation(() => ShellActions.NewFolderAsync(destination, name, owner), [destination]);
                    break;
                case "rename":
                    if (selected.Length != 1) break;
                    var newName = AskName("Umbenennen", "Name inklusive Dateiendung", selected[0].Name);
                    if (newName != null && newName != selected[0].Name)
                    {
                        var source = selected[0].FullPath;
                        var parent = Path.GetDirectoryName(source)!;
                        await RunFileOperation(() => ShellActions.RenameAsync(source, newName, owner), [parent], source.Equals(history.Current, StringComparison.OrdinalIgnoreCase) ? Path.Combine(parent, newName) : null);
                    }
                    break;
                case "delete": case "delete-permanent":
                    if (selected.Length == 0) break;
                    bool permanent = command == "delete-permanent";
                    var prompt = permanent ? "Die Auswahl endgültig löschen? Dies kann nicht über den Papierkorb rückgängig gemacht werden." : "Die Auswahl in den Papierkorb verschieben? Falls das am Speicherort nicht möglich ist, fragt Windows vor endgültigem Löschen nach.";
                    if (MessageBox.Show(Host, $"{selected.Length} Element(e)\n\n{prompt}", "Löschen", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) break;
                    string? fallback = selected.Any(x => x.FullPath.Equals(history.Current, StringComparison.OrdinalIgnoreCase)) ? Path.GetDirectoryName(history.Current!) : null;
                    await RunFileOperation(() => ShellActions.DeleteAsync(selected.Select(x => x.FullPath).ToArray(), permanent, owner), selected.Select(x => Path.GetDirectoryName(x.FullPath)!), fallback);
                    break;
                case "zip":
                    if (selected.Length == 0) break;
                    var archiveParent = Path.GetDirectoryName(selected[0].FullPath)!;
                    var zipName = AskName("Als ZIP komprimieren", "Archivname", selected.Length == 1 ? selected[0].Name + ".zip" : "Archiv.zip");
                    if (zipName == null) break;
                    if (!zipName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) zipName += ".zip";
                    var archivePath = Path.Combine(archiveParent, zipName);
                    await RunFileOperation(async () => { await Task.Run(() => CreateArchive(selected, archivePath)); return true; }, [archiveParent]);
                    break;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.Runtime.InteropServices.ExternalException or NotSupportedException or System.Security.SecurityException)
        {
            Status.Text = "Aktion nicht abgeschlossen: " + ex.Message;
            MessageBox.Show(Host, ex.Message, "Dateiaktion nicht abgeschlossen", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private string? AskName(string title, string caption, string initial)
    {
        var dialog = new Window { Title = title, Owner = Host, Width = 460, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var panel = new StackPanel { Margin = new Thickness(20) };
        var input = new TextBox { Text = initial, Margin = new Thickness(0, 8, 0, 16) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Abbrechen", IsCancel = true };
        var ok = new Button { Content = "OK", IsDefault = true };
        ActionIcon.SetGlyph(cancel, ActionIcon.Close);
        ActionIcon.SetGlyph(ok, ActionIcon.Confirm);
        ok.Click += (_, _) =>
        {
            string name = input.Text.Trim();
            if (name.Length == 0 || name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.EndsWith('.') || name.EndsWith(' ')) { MessageBox.Show(dialog, "Bitte einen gültigen Namen ohne Pfad eingeben."); return; }
            dialog.DialogResult = true;
        };
        buttons.Children.Add(cancel); buttons.Children.Add(ok);
        panel.Children.Add(new TextBlock { Text = caption }); panel.Children.Add(input); panel.Children.Add(buttons); dialog.Content = panel;
        dialog.Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
        return dialog.ShowDialog() == true ? input.Text.Trim() : null;
    }

    private async Task<bool> RunFileOperation(Func<Task<bool>> action, IEnumerable<string> changedParents, string? navigateAfter = null)
    {
        if (App.CurrentApp?.Updates?.StartingInstall == true)
        {
            Status.Text = "Bitte zuerst die Update-Freigabe abschliessen.";
            return false;
        }
        if (Host.HasRunningFileOperation) return false;
        fileOperationBusy = true;
        Status.Text = "Dateiaktion wird ausgeführt …";
        var parents = changedParents.ToHashSet(StringComparer.OrdinalIgnoreCase);
        try
        {
            bool complete = await action();
            await RefreshTreeParentsAsync(parents);
            if (navigateAfter != null && complete) await NavigateAsync(navigateAfter); else await RefreshAsync();
            await Host.RefreshSiblingAsync(this, parents);
            Status.Text = complete ? "Dateiaktion abgeschlossen." : "Dateiaktion abgebrochen oder nur teilweise ausgeführt. Ansicht aktualisiert.";
            return complete;
        }
        catch { await RefreshAsync(); await Host.RefreshSiblingAsync(this, parents); throw; }
        finally { fileOperationBusy = false; }
    }
    internal async Task RefreshAffectedLocationsAsync(HashSet<string> parents)
    {
        if (closing) return;
        await RefreshTreeParentsAsync(parents);
        if (!closing && archiveView == null && !IsLoadingView && parents.Any(path =>
                InteractionRules.SamePath(path, history.Current) || InteractionRules.SamePath(path, rightPath)))
            await RefreshAsync(false);
    }
    private async Task RefreshTreeParentsAsync(HashSet<string> paths)
    {
        var nodes = new List<TreeViewItem>();
        void Collect(TreeViewItem node)
        {
            nodes.Add(node);
            foreach (var child in node.Items.OfType<TreeViewItem>().ToArray()) Collect(child);
        }
        foreach (var node in Locations.Items.OfType<TreeViewItem>().ToArray()) Collect(node);
        foreach (var node in nodes)
        {
            if (node.Tag is not string path || !paths.Any(p => InteractionRules.SamePath(p, path)) || loadingNodes.Contains(node)) continue;
            try
            {
                if (!node.IsExpanded)
                {
                    node.Items.Clear();
                    node.Items.Add(new TreeViewItem { Header = "Wird geladen …", Tag = "@placeholder" });
                    continue;
                }
                var snapshot = await ReadVisibleTreeAsync(path);
                if (closing) return;
                var existing = node.Items.OfType<TreeViewItem>().Where(c => c.Tag is string value && !value.StartsWith('@')).ToDictionary(c => (string)c.Tag, StringComparer.OrdinalIgnoreCase);
                var desired = snapshot.Entries.Where(e => e.IsDirectory).Select(e => existing.TryGetValue(e.FullPath, out var child) ? child : CreateNode(e.Name, e.FullPath)).ToArray();
                suppressTreeSelection = true;
                try
                {
                    foreach (var obsolete in node.Items.OfType<TreeViewItem>().Where(c => !desired.Contains(c)).ToArray()) node.Items.Remove(obsolete);
                    for (int index = 0; index < desired.Length; index++)
                    {
                        var child = desired[index];
                        if (index < node.Items.Count && ReferenceEquals(node.Items[index], child)) continue;
                        bool selected = child.IsSelected;
                        node.Items.Remove(child);
                        node.Items.Insert(index, child);
                        if (selected) child.IsSelected = true;
                    }
                }
                finally { suppressTreeSelection = false; }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { Status.Text = "Baum konnte nicht vollständig aktualisiert werden: " + ex.Message; }
        }
    }
    private async Task<bool> TransferAsync(string[] sources, string destination, TransferAction action)
    {
        if (IsLoadingView || action == TransferAction.None || sources.Length == 0) return false;
        if (!Path.IsPathFullyQualified(destination) || sources.Any(p => !Path.IsPathFullyQualified(p))) throw new IOException("Für Dateiaktionen sind vollständige Dateipfade erforderlich.");
        if (action == TransferAction.Move && sources.All(p => InteractionRules.SamePath(Path.GetDirectoryName(p), destination))) { Status.Text = "Die Auswahl befindet sich bereits in diesem Ordner."; return true; }
        nint owner = new WindowInteropHelper(Host).Handle;
        if (action == TransferAction.Copy && sources.All(ArchiveExport.IsScratchPath))
            return await CopyArchiveExportAsync(sources, destination);
        return await RunFileOperation(() => ShellActions.TransferAsync(sources, destination, action, owner), sources.Select(p => Path.GetDirectoryName(p)!).Append(destination));
    }

    private static void CreateArchive(BrowserEntry[] entries, string destination)
    {
        if (entries.Any(e => InteractionRules.IsRoot(e.FullPath))) throw new IOException("Bitte einzelne Ordner oder Dateien statt einer ganzen Laufwerkswurzel archivieren.");
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, ".pathwise-" + Guid.NewGuid().ToString("N") + ".zip");
        try
        {
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create))
            {
                void Add(string path, string name, int depth)
                {
                    if (depth > 128) throw new IOException("Die Ordnerstruktur ist für dieses Archiv zu tief.");
                    var attributes = File.GetAttributes(path);
                    if ((attributes & FileAttributes.Directory) != 0)
                    {
                        if ((attributes & FileAttributes.ReparsePoint) != 0) throw new NotSupportedException("Verknüpfte Verzeichnisse und Cloud-Ordner mit Umleitung werden noch nicht rekursiv archiviert.");
                        archive.CreateEntry(name + "/");
                        foreach (var child in Directory.EnumerateFileSystemEntries(path)) Add(child, name + "/" + Path.GetFileName(child), depth + 1);
                    }
                    else archive.CreateEntryFromFile(path, name, CompressionLevel.Optimal);
                }
                foreach (var entry in entries) Add(entry.FullPath, entry.Name, 0);
            }
            File.Move(temporary, destination, false);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private async void Pane_MouseDown(object sender, MouseButtonEventArgs e)
    {
        activePane = (FrameworkElement)sender;
        StopRenameDelay();
        renameCandidate = FindRenameCandidate(sender, e);
        dragStart = e.GetPosition(activePane);
        canStartDrag = true;
        deferredSelection = null;
        sourceDragCandidate = sender == Locations ? ClosestContainer<TreeViewItem>(e.OriginalSource as DependencyObject) : null;
        if (!CanStartFileDrag(e.OriginalSource as DependencyObject))
        {
            canStartDrag = false;
            sourceDragCandidate = null;
            return;
        }
        if (sender == Folders)
        {
            CancelFolderHover();
            if (ClosestContainer<ListViewItem>(e.OriginalSource as DependencyObject)?.DataContext is BrowserEntry { IsParent: true })
            {
                e.Handled = true;
                canStartDrag = false;
                await ParentMouseActivationAsync(e.ClickCount);
                return;
            }
        }
        if (sender == Contents && ClosestContainer<ListViewItem>(e.OriginalSource as DependencyObject) == null)
        {
            e.Handled = true;
            canStartDrag = false;
            Contents.Focus();
            Contents.UnselectAll();
            return;
        }
        if (sender == Folders && ClosestContainer<ListViewItem>(e.OriginalSource as DependencyObject) == null && ClosestContainer<ScrollBar>(e.OriginalSource as DependencyObject) == null && ClosestContainer<Thumb>(e.OriginalSource as DependencyObject) == null)
        {
            e.Handled = true;
            canStartDrag = false;
            Folders.Focus();
            SearchInput.Clear();
            await ClearFolderPreviewAsync();
            return;
        }
        if (sender is ListView list && ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) is ListViewItem item && item.IsSelected && list.SelectedItems.Count > 1 && Keyboard.Modifiers == ModifierKeys.None)
        {
            deferredSelection = item;
            list.Focus();
            e.Handled = true;
        }
    }
    private static bool CanStartFileDrag(DependencyObject? original) => ClosestContainer<GridViewColumnHeader>(original) == null && ClosestContainer<Thumb>(original) == null && ClosestContainer<ScrollBar>(original) == null && ClosestContainer<ToggleButton>(original) == null;
    private async Task ParentMouseActivationAsync(int clicks)
    {
        if (clicks < 2) return;
        SearchInput.Clear();
        await NavigateUpAsync();
    }
    private async Task ClearFolderPreviewAsync()
    {
        Folders.UnselectAll();
        var current = history.Current;
        await LoadRightAsync(new BrowserEntry(current == null ? "Schnellzugriff" : DisplayName(current), current ?? "@favorites", true, null, null));
    }
    private void Pane_MouseUp(object sender, MouseButtonEventArgs e)
    {
        canStartDrag = false;
        var candidate = renameCandidate;
        renameCandidate = null;
        if (candidate != null && ReferenceEquals(candidate, ClosestContainer<TextBlock>(e.OriginalSource as DependencyObject)))
            ScheduleInlineRename(candidate);
        if (deferredSelection != null && !dragInProgress && sender is ListView list) { list.UnselectAll(); deferredSelection.IsSelected = true; }
        deferredSelection = null;
    }
    private async void Pane_MouseMove(object sender, MouseEventArgs e)
    {
        if (!canStartDrag || dragInProgress || fileOperationBusy || e.LeftButton != MouseButtonState.Pressed) return;
        var pane = (FrameworkElement)sender;
        var position = e.GetPosition(pane);
        if (Math.Abs(position.X - dragStart.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(position.Y - dragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        canStartDrag = false;
        renameCandidate = null;
        if (pane == Locations)
        {
            if (sourceDragCandidate is not { } root || !sourceKeys.TryGetValue(root, out var key) || !Locations.Items.Contains(root)) return;
            dragInProgress = true;
            try { DragDrop.DoDragDrop(Locations, new DataObject(SourceFormat, sourceDragSession + "\n" + key), DragDropEffects.Move); }
            finally { dragInProgress = false; sourceDragCandidate = null; }
            return;
        }
        var selected = SelectedEntries(pane);
        if (selected.Length == 0) return;
        dragInProgress = true;
        deferredSelection = null;
        try
        {
            var data = FileDragData(selected);
            int before = refreshVersion;
            using (new FileDragFeedback(pane, selected[0]))
                DragDrop.DoDragDrop(pane, data, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link);
            if (before == refreshVersion) await RefreshAsync();
        }
        catch (Exception ex) when (ex is IOException or System.Runtime.InteropServices.COMException) { Status.Text = "Drag-and-drop nicht abgeschlossen: " + ex.Message; }
        finally { dragInProgress = false; }
    }
    private string? DropDestination(FrameworkElement pane, DependencyObject? original)
    {
        if (pane == Locations) return null; // navigation sources never receive file drops
        if (pane is ListView list && ItemsControl.ContainerFromElement(list, original) is ListViewItem { DataContext: BrowserEntry entry }) return entry.IsDirectory && !entry.FullPath.StartsWith('@') ? entry.FullPath : null;
        return pane == Locations ? null : ContainerPath(pane);
    }
    private (string[] Sources, string? Destination, TransferAction Action, DragDropEffects Effect) DropInfo(FrameworkElement pane, DragEventArgs e)
    {
        var sources = e.Data.GetData(DataFormats.FileDrop) as string[] ?? [];
        var destination = DropDestination(pane, e.OriginalSource as DependencyObject);
        var action = fileOperationBusy || IsLoadingView ? TransferAction.None
            : e.Data.GetDataPresent(ArchiveBrowser.DragFormat) && destination != null && sources.Length > 0 ? TransferAction.Copy
            : InteractionRules.ResolveTransfer(sources, destination, e.KeyStates.HasFlag(DragDropKeyStates.ControlKey), e.KeyStates.HasFlag(DragDropKeyStates.ShiftKey), e.KeyStates.HasFlag(DragDropKeyStates.AltKey), StorageSourceCatalog.Current.Identity);
        if (action == TransferAction.Move && destination != null && sources.All(p => InteractionRules.SamePath(Path.GetDirectoryName(p), destination))) action = TransferAction.None;
        var effect = action switch { TransferAction.Copy => DragDropEffects.Copy, TransferAction.Move => DragDropEffects.Move, TransferAction.Link => DragDropEffects.Link, _ => DragDropEffects.None };
        if ((effect & e.AllowedEffects) == 0) { effect = DragDropEffects.None; action = TransferAction.None; }
        return (sources, destination, action, effect);
    }
    private void Pane_DragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (sender == Locations) { SourceDragOver(e); return; }
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effects = DragDropEffects.None; return; }
        try
        {
            var info = DropInfo((FrameworkElement)sender, e);
            e.Effects = info.Effect;
            if (info.Destination != null && info.Action != TransferAction.None) Status.Text = (info.Action == TransferAction.Copy ? "Kopieren nach " : info.Action == TransferAction.Move ? "Verschieben nach " : "Verknüpfung in ") + info.Destination;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException or System.Security.SecurityException) { e.Effects = DragDropEffects.None; }
    }
    private static void SetTransferOutcome(IDataObject data, TransferAction action, bool pasted = false)
    {
        int logical = action == TransferAction.Copy ? 1 : action == TransferAction.Move ? 2 : action == TransferAction.Link ? 4 : 0;
        try
        {
            // Native IFileOperation already removes the source on a move. Tell external
            // sources not to delete it again (optimized Shell move protocol).
            data.SetData("Performed DropEffect", new MemoryStream(BitConverter.GetBytes(action == TransferAction.Move ? 0 : logical)));
            data.SetData("Logical Performed DropEffect", new MemoryStream(BitConverter.GetBytes(logical)));
            if (pasted) data.SetData("Paste Succeeded", new MemoryStream(BitConverter.GetBytes(logical)));
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or NotSupportedException) { /* Some external sources expose read-only data objects. */ }
    }
    private void Pane_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (sender == Locations) { SourceDrop(e); return; }
        try
        {
            var info = DropInfo((FrameworkElement)sender, e);
            e.Effects = DragDropEffects.None;
            if (info.Destination == null || info.Action == TransferAction.None) return;
            // Keep OLE Drop alive until the native operation is complete. A nested
            // dispatcher frame still allows progress, cancellation and repainting.
            var transfer = TransferAsync(info.Sources, info.Destination, info.Action);
            if (!transfer.IsCompleted)
            {
                var frame = new System.Windows.Threading.DispatcherFrame();
                transfer.GetAwaiter().OnCompleted(() => Dispatcher.BeginInvoke(() => frame.Continue = false));
                System.Windows.Threading.Dispatcher.PushFrame(frame);
            }
            if (transfer.GetAwaiter().GetResult())
            {
                SetTransferOutcome(e.Data, info.Action);
                e.Effects = info.Action == TransferAction.Move ? DragDropEffects.None : info.Effect;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.Runtime.InteropServices.COMException)
        {
            e.Effects = DragDropEffects.None;
            Status.Text = "Drag-and-drop nicht abgeschlossen: " + ex.Message;
            MessageBox.Show(Host, ex.Message, "Dateiaktion nicht abgeschlossen", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
