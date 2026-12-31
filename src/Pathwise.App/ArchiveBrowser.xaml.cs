using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace Pathwise.App;

public partial class ArchiveBrowser : UserControl, IDisposable
{
    internal const string DragFormat = "Pathwise.ArchiveCopy";
    private static readonly ArchiveItem ParentFolder = new("..", "", true, null, null);
    private sealed record Location(ArchiveReader Reader, string ArchivePath, string Folder, int Depth = 0)
    {
        internal string Address => Folder.Length == 0 ? ArchivePath : Path.Combine(ArchivePath, Folder.Replace('/', '\\'));
    }

    private readonly Window owner;
    private readonly string origin;
    private readonly Dictionary<string, ArchiveReader> readers = new(StringComparer.OrdinalIgnoreCase);
    private Location? current;
    private string? scratch;
    private ArchiveLimits? scratchLimits;
    private CancellationTokenSource? operation;
    private ListView? selectionList;
    private bool disposing, changingFolder, canDrag, publishingDrag;
    private Point dragOrigin;

    internal event Action? CloseRequested;
    internal event Func<string, Task>? NavigateRequested;
    internal event Func<string, Task>? ExtractionFinished;
    internal string Origin => origin;
    internal bool IsBusy => operation != null;
    internal bool IsBlockingHost => IsBusy && !publishingDrag;

    internal ArchiveBrowser(Window owner, string origin, bool singlePane = false)
    {
        this.owner = owner;
        this.origin = origin;
        InitializeComponent();
        if (singlePane)
        {
            ArchiveFoldersWidth.Width = new GridLength(0);
            ArchiveColumnGap.Width = new GridLength(0);
            ArchiveFoldersPane.Visibility = Visibility.Collapsed;
            ArchiveFolders.Visibility = Visibility.Collapsed;
            ExtractAllButton.Visibility = Visibility.Collapsed;
        }
    }

    internal Task<bool> OpenAsync() => NavigateAsync(origin);

    internal async Task<bool> NavigateAsync(string address, CancellationToken cancellation = default)
    {
        if (current?.Address.Equals(address, StringComparison.OrdinalIgnoreCase) == true) return true;
        return await RunAsync("Archiv wird gelesen …", async operationToken =>
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(operationToken, cancellation);
            linked.CancelAfter(ArchiveLimits.Duration);
            var token = linked.Token;
            if (!readers.TryGetValue(origin, out var archive))
                readers.Add(origin, archive = await ReadAsync(origin, token));
            var target = new Location(archive, origin, "");
            string remaining = address[origin.Length..].TrimStart('\\');
            foreach (var part in remaining.Split('\\', StringSplitOptions.RemoveEmptyEntries))
            {
                token.ThrowIfCancellationRequested();
                var entry = FindChildren(target, target.Folder).FirstOrDefault(item => item.Name.Equals(part, StringComparison.OrdinalIgnoreCase))
                    ?? throw new IOException("Der Ordner wurde im Archiv nicht gefunden.");
                if (entry.IsDirectory) target = target with { Folder = entry.Path };
                else if (ArchiveReader.IsArchive(entry.Name)) target = await OpenNestedAsync(target, entry, token);
                else throw new IOException("Der Pfad führt zu einer Datei im Archiv.");
            }
            token.ThrowIfCancellationRequested();
            current = target;
            ShowLocation();
        });
    }

    private async Task<ArchiveReader> ReadAsync(string file, CancellationToken token)
    {
        ArchiveReader reader;
        string? password = null;
        while (true)
        {
            try { reader = await Task.Run(() => ArchiveReader.OpenAsync(file, password, token), token); break; }
            catch (ArchivePasswordRequiredException) { password = AskPassword(password != null); }
        }
        if (reader.NeedsPassword) reader = reader.WithPassword(AskPassword(retry: false));
        if (!ArchiveReader.IsTarWrapper(file)) return reader;

        var member = reader.Entries.Where(item => !item.IsDirectory).SingleOrDefault();
        if (member == null) throw new IOException("Das komprimierte TAR-Archiv enthält keinen lesbaren Datenstrom.");
        string tar = Path.Combine(Scratch(), Guid.NewGuid().ToString("N") + ".tar");
        await using (var stream = new FileStream(tar, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, FileOptions.Asynchronous))
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(ArchiveLimits.Duration);
            await reader.ExtractAsync(member, stream, scratchLimits!, deadline.Token);
        }
        ArchiveOrigin.Write(tar, ArchiveOrigin.Read(origin) ?? ArchiveOrigin.Read(ArchiveReader.FirstVolume(origin)));
        return await Task.Run(() => ArchiveReader.OpenAsync(tar, null, token), token);
    }

    private string AskPassword(bool retry)
    {
        string? value = null;
        var dialog = new Window
        {
            Owner = Window.GetWindow(this) is { IsVisible: true } visible ? visible : owner,
            Title = "Archivpasswort",
            Width = 360,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Style = (Style)Application.Current.Resources[typeof(Window)]
        };
        var panel = new StackPanel { Margin = new Thickness(16) };
        var password = new PasswordBox { Margin = new Thickness(0, 8, 0, 12) };
        panel.Children.Add(new TextBlock { Text = retry ? "Das Passwort war falsch. Bitte erneut eingeben." : "Passwort für das Archiv" });
        panel.Children.Add(password);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var ok = new Button { Content = "Öffnen", IsDefault = true };
        ActionIcon.SetGlyph(ok, ActionIcon.Folder);
        ok.Click += (_, _) => { value = password.Password; dialog.DialogResult = true; };
        buttons.Children.Add(ok);
        var cancel = new Button { Content = "Abbrechen", IsCancel = true };
        ActionIcon.SetGlyph(cancel, ActionIcon.Close);
        buttons.Children.Add(cancel);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        dialog.Loaded += (_, _) => password.Focus();
        if (dialog.ShowDialog() != true || value == null) throw new OperationCanceledException();
        return value;
    }

    private void ShowLocation()
    {
        if (current == null) return;
        changingFolder = true;
        try
        {
            ArchiveFolders.ItemsSource = new[] { ParentFolder }
                .Concat(Children(current.Folder).Where(item => item.IsDirectory || ArchiveReader.IsArchive(item.Name))).ToArray();
        }
        finally { changingFolder = false; }
        ShowContents(current.Folder);
        ArchiveTitle.Text = Path.GetFileName(current.Address);
        ArchiveContentsTitle.Text = ArchiveTitle.Text;
        ArchiveTitle.ToolTip = ArchiveContentsTitle.ToolTip = current.Address;
        ArchiveUpButton.IsEnabled = !current.Address.Equals(origin, StringComparison.OrdinalIgnoreCase) || NavigateRequested != null;
    }

    private IEnumerable<ArchiveItem> Children(string folder) =>
        FindChildren(current!, folder);

    private static IEnumerable<ArchiveItem> FindChildren(Location location, string folder) =>
        location.Reader.Entries.Where(item => string.Equals(item.Parent, folder, StringComparison.Ordinal));

    private void ShowContents(string folder)
    {
        ArchiveContents.ItemsSource = Children(folder).ToArray();
        ArchiveContentsTitle.Text = folder.Length == 0 ? Path.GetFileName(current!.ArchivePath) : Path.GetFileName(folder);
        ArchiveStatus.Text = $"{ArchiveContents.Items.Count:N0} Einträge";
    }

    internal async Task UpAsync()
    {
        if (IsBusy || current == null) return;
        if (NavigateRequested is { } navigate) await navigate(Path.GetDirectoryName(current.Address)!);
        else if (current.Address.Equals(origin, StringComparison.OrdinalIgnoreCase)) CloseRequested?.Invoke();
        else await NavigateAsync(Path.GetDirectoryName(current.Address)!);
    }

    private void Folder_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (!changingFolder && current != null && !IsBusy)
        {
            var selected = ArchiveFolders.SelectedItem as ArchiveItem;
            ShowContents(selected is { IsDirectory: true } && !ReferenceEquals(selected, ParentFolder) ? selected.Path : current.Folder);
        }
    }

    private async void Entry_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListView list && ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) is ListViewItem { DataContext: ArchiveItem item })
            await OpenChildAsync(item);
    }

    internal async Task OpenChildAsync(ArchiveItem item)
    {
        if (IsBusy || current == null) return;
        if (ReferenceEquals(item, ParentFolder)) { await UpAsync(); return; }
        if (!item.IsDirectory && !ArchiveReader.IsArchive(item.Name))
        {
            ArchiveStatus.Text = "Datei kopieren oder extrahieren, um sie zu öffnen.";
            return;
        }
        string address = Path.Combine(current.ArchivePath, item.Path.Replace('/', '\\'));
        if (NavigateRequested is { } navigate) await navigate(address);
        else await NavigateAsync(address);
    }

    private async Task<Location> OpenNestedAsync(Location archive, ArchiveItem item, CancellationToken token)
    {
        string address = Path.Combine(archive.ArchivePath, item.Path.Replace('/', '\\'));
        if (readers.TryGetValue(address, out var cached)) return new(cached, address, "");
        string destination = Path.Combine(Scratch(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(destination);
        if (archive.Depth >= 8) throw new IOException("Das Archiv ist zu tief verschachtelt.");
        string first = ArchiveReader.FirstVolume(item.Name);
        var volumes = FindChildren(archive, item.Parent).Where(entry => !entry.IsDirectory && ArchiveReader.IsArchive(entry.Name)
            && string.Equals(ArchiveReader.FirstVolume(entry.Name), first, StringComparison.OrdinalIgnoreCase)).ToArray();
        await Task.Run(() => ArchiveExport.StoreAsync(archive.Reader, volumes, destination, item.Parent, SkipConflict, token, origin, scratchLimits), token);
        var nested = await ReadAsync(Path.Combine(destination, item.Name), token);
        readers.Add(address, nested);
        return new(nested, address, "", archive.Depth + 1);
    }

    internal Task ExtractAllAsync() => ExtractAsync(all: true);
    private async void ExtractAll_Click(object sender, RoutedEventArgs e) => await ExtractAllAsync();
    private async void ExtractSelection_Click(object sender, RoutedEventArgs e) => await ExtractAsync(all: false);
    private async Task ExtractAsync(bool all)
    {
        if (IsBusy || current == null) return;
        var archive = current.Reader;
        var selected = Selected();
        var items = all ? archive.Entries : ArchiveExport.ExpandSelection(archive, selected);
        if (items.Count == 0 && !all) return;
        string suggested = Path.Combine(Path.GetDirectoryName(origin)!, ArchiveReader.DefaultFolderName(Path.GetFileName(origin)));
        string? destination = AskDestination(suggested);
        if (destination == null) return;
        string relativeTo = all ? "" : selected[0].Parent;
        if (await RunAsync("Archiv wird extrahiert …", token => Task.Run(() => ArchiveExport.StoreAsync(archive, items,
            destination, relativeTo, path => Dispatcher.InvokeAsync(() => AskConflict(path), System.Windows.Threading.DispatcherPriority.Normal, token).Task, token, origin), token)))
            ArchiveStatus.Text = "Extrahieren abgeschlossen.";
        if (ExtractionFinished is { } refresh) await refresh(destination);
    }

    private string? AskDestination(string suggested)
    {
        var dialog = new Window
        {
            Title = "Extrahieren", Owner = Window.GetWindow(this) ?? owner,
            Width = 520, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Style = (Style)Application.Current.Resources[typeof(Window)]
        };
        var panel = new StackPanel { Margin = new Thickness(16) };
        var input = new TextBox { Text = suggested, Margin = new Thickness(0, 8, 0, 12) };
        panel.Children.Add(new TextBlock { Text = "Zielordner" });
        panel.Children.Add(input);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var browse = new Button { Content = "Durchsuchen …" };
        ActionIcon.SetGlyph(browse, ActionIcon.Folder);
        browse.Click += (_, _) =>
        {
            var picker = new OpenFolderDialog();
            if (picker.ShowDialog(dialog) == true) input.Text = picker.FolderName;
        };
        var ok = new Button { Content = "Extrahieren", IsDefault = true };
        ActionIcon.SetGlyph(ok, ActionIcon.Download);
        ok.Click += (_, _) =>
        {
            if (Path.IsPathFullyQualified(input.Text.Trim())) dialog.DialogResult = true;
            else MessageBox.Show(dialog, "Bitte einen vollständigen Ordnerpfad eingeben.", "Zielordner");
        };
        buttons.Children.Add(browse);
        buttons.Children.Add(ok);
        var cancel = new Button { Content = "Abbrechen", IsCancel = true };
        ActionIcon.SetGlyph(cancel, ActionIcon.Close);
        buttons.Children.Add(cancel);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        return dialog.ShowDialog() == true ? input.Text.Trim() : null;
    }

    private ArchiveConflict AskConflict(string path)
    {
        var result = MessageBox.Show(Window.GetWindow(this) ?? owner,
            $"«{path}» ist bereits vorhanden. Datei ersetzen?", "Dateikonflikt", MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question, MessageBoxResult.No);
        return result == MessageBoxResult.Yes ? ArchiveConflict.Replace
            : result == MessageBoxResult.No ? ArchiveConflict.Skip : ArchiveConflict.Cancel;
    }

    private static Task<ArchiveConflict> SkipConflict(string path) => Task.FromResult(ArchiveConflict.Skip);
    private ArchiveItem[] Selected() => (selectionList ?? ArchiveContents).SelectedItems.OfType<ArchiveItem>()
        .Where(item => !ReferenceEquals(item, ParentFolder)).ToArray();
    private void SelectionList_Focused(object sender, KeyboardFocusChangedEventArgs e) => selectionList = (ListView)sender;
    private void SelectionList_RightClick(object sender, MouseButtonEventArgs e)
    {
        var list = (ListView)sender;
        selectionList = list;
        if (ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) is ListViewItem { IsSelected: false } row)
            list.SelectedItem = row.DataContext;
    }
    private async void Copy_Click(object sender, RoutedEventArgs e) => await CopyAsync();
    internal async Task CopyAsync()
    {
        await ExportSelectionCoreAsync(data => ShellActions.StaAsync(() =>
        {
            Clipboard.SetDataObject(data, copy: true);
            return true;
        }));
    }

    internal Task ExportSelectionAsync(Func<DataObject, bool> publish) =>
        ExportSelectionCoreAsync(data => Task.FromResult(publish(data)));

    private async Task ExportSelectionCoreAsync(Func<DataObject, Task<bool>> publish)
    {
        if (IsBusy || current == null || Selected() is not { Length: > 0 } selected) return;
        var archive = current.Reader;
        string relativeTo = selected[0].Parent;
        await RunAsync("Dateien werden zum Kopieren vorbereitet …", async token =>
        {
            string folder = await Task.Run(ArchiveExport.NewScratchDirectory, token);
            bool keep = false;
            try
            {
                var progress = new Progress<int>(count =>
                {
                    if (IsBusy) ArchiveStatus.Text = $"Zum Kopieren vorbereitet: {count} Einträge …";
                });
                await Task.Run(() => ArchiveExport.StoreAsync(archive, ArchiveExport.ExpandSelection(archive, selected),
                    folder, relativeTo, SkipConflict, token, origin, progress: progress), token);
                token.ThrowIfCancellationRequested();
                var data = new System.Collections.Specialized.StringCollection();
                data.AddRange(selected.Select(item => Path.Combine(folder, item.Name)).ToArray());
                var clipboard = new DataObject();
                clipboard.SetFileDropList(data);
                clipboard.SetData(DragFormat, "copy");
                clipboard.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes(1)));
                keep = await publish(clipboard);
                ArchiveStatus.Text = keep ? "Auswahl zum Kopieren bereit." : "";
            }
            finally
            {
                if (!keep) await Task.Run(() => DeleteScratch(folder));
                else ArchiveExport.ReleaseScratch(folder);
            }
        });
    }

    private void DragStart_MouseDown(object sender, MouseButtonEventArgs e)
    {
        var list = (ListView)sender;
        selectionList = list;
        canDrag = ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) is ListViewItem;
        dragOrigin = e.GetPosition(list);
    }

    private async void Drag_Move(object sender, MouseEventArgs e)
    {
        if (!canDrag || e.LeftButton != MouseButtonState.Pressed || IsBusy) return;
        var list = (ListView)sender;
        var distance = e.GetPosition(list) - dragOrigin;
        if (Math.Abs(distance.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(distance.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        canDrag = false;
        await ExportSelectionAsync(data =>
        {
            if (Mouse.LeftButton != MouseButtonState.Pressed) return false;
            publishingDrag = true;
            try { return DragDrop.DoDragDrop(list, data, DragDropEffects.Copy) == DragDropEffects.Copy; }
            finally { publishingDrag = false; }
        });
    }

    private async void Archive_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; await CopyAsync(); }
        else if (e.Key == Key.Enter && (Keyboard.FocusedElement is DependencyObject source) &&
            (ItemsControl.ContainerFromElement(ArchiveContents, source) ?? ItemsControl.ContainerFromElement(ArchiveFolders, source)) is ListViewItem { DataContext: ArchiveItem item })
        { e.Handled = true; await OpenChildAsync(item); }
        else if (e.Key == Key.Escape) { e.Handled = true; if (IsBusy) operation?.Cancel(); else CloseRequested?.Invoke(); }
    }

    private async void Up_Click(object sender, RoutedEventArgs e) => await UpAsync();
    private void Cancel_Click(object sender, RoutedEventArgs e) => operation?.Cancel();

    private string Scratch()
    {
        if (scratch != null) return scratch;
        scratch = ArchiveExport.NewScratchDirectory();
        scratchLimits = new ArchiveLimits(scratch, temporary: true);
        return scratch;
    }
    private static void DeleteScratch(string path)
    {
        try { Directory.Delete(path, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        finally { ArchiveExport.ReleaseScratch(path); }
    }

    private async Task<bool> RunAsync(string status, Func<CancellationToken, Task> action)
    {
        if (IsBusy || disposing) return false;
        using var token = new CancellationTokenSource();
        operation = token;
        ArchiveStatus.Text = status;
        CancelArchiveButton.Visibility = Visibility.Visible;
        ExtractAllButton.IsEnabled = false;
        try { await action(token.Token); return true; }
        catch (OperationCanceledException) { ArchiveStatus.Text = "Abgebrochen."; return false; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or System.ComponentModel.Win32Exception or System.Runtime.InteropServices.ExternalException or InvalidOperationException)
        {
            if (!disposing) MessageBox.Show(Window.GetWindow(this) ?? owner, error.Message, "Archiv", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        finally
        {
            operation = null;
            CancelArchiveButton.Visibility = Visibility.Collapsed;
            ExtractAllButton.IsEnabled = true;
            if (disposing && scratch != null) await Task.Run(() => DeleteScratch(scratch));
        }
    }

    public void Dispose()
    {
        if (disposing) return;
        disposing = true;
        operation?.Cancel();
        if (!IsBusy && scratch != null) _ = Task.Run(() => DeleteScratch(scratch));
    }
}
