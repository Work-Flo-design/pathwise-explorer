using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace Pathwise.App;

public partial class ArchiveBrowser : UserControl, IDisposable
{
    internal const string DragFormat = "Pathwise.ArchiveCopy";
    private sealed record Location(ArchiveReader Reader, string Label, string Folder);

    private readonly Window owner;
    private readonly string origin;
    private readonly Stack<Location> enclosing = new();
    private Location? current;
    private string? scratch;
    private CancellationTokenSource? operation;
    private ListView? selectionList;
    private bool disposing, changingFolder, canDrag, publishingDrag;
    private Point dragOrigin;

    internal event Action? CloseRequested;
    internal event Action<string>? LocationChanged;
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
            ArchiveFolders.Visibility = Visibility.Collapsed;
            ExtractAllButton.Visibility = Visibility.Collapsed;
        }
    }

    internal async Task<bool> OpenAsync()
    {
        return await RunAsync("Archiv wird gelesen …", async token =>
        {
            var archive = await ReadAsync(origin, token);
            token.ThrowIfCancellationRequested();
            current = new(archive, Path.GetFileName(origin), "");
            ShowLocation();
            ArchiveContents.Focus();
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
            await reader.ExtractAsync(member, stream, token);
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
        try { ArchiveFolders.ItemsSource = Children(current.Folder).Where(item => item.IsDirectory).ToArray(); }
        finally { changingFolder = false; }
        ShowContents(current.Folder);
        ArchiveTitle.Text = current.Label + (current.Folder.Length > 0 ? " › " + current.Folder.Replace("/", " › ") : "");
        ArchiveTitle.ToolTip = ArchiveTitle.Text;
        ArchiveUpButton.IsEnabled = current.Folder.Length != 0 || enclosing.Count != 0;
        LocationChanged?.Invoke(ArchiveTitle.Text);
    }

    private IEnumerable<ArchiveItem> Children(string folder) =>
        current!.Reader.Entries.Where(item => string.Equals(item.Parent, folder, StringComparison.Ordinal));

    private void ShowContents(string folder)
    {
        ArchiveContents.ItemsSource = Children(folder).ToArray();
        ArchiveStatus.Text = $"{ArchiveContents.Items.Count:N0} Einträge";
    }

    internal void Up()
    {
        if (IsBusy || current == null) return;
        if (current.Folder.Length != 0)
        {
            int slash = current.Folder.LastIndexOf('/');
            current = current with { Folder = slash < 0 ? "" : current.Folder[..slash] };
        }
        else if (enclosing.TryPop(out var parent)) current = parent;
        else { CloseRequested?.Invoke(); return; }
        ShowLocation();
    }

    private void Folder_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (!changingFolder && current != null && !IsBusy)
            ShowContents((ArchiveFolders.SelectedItem as ArchiveItem)?.Path ?? current.Folder);
    }

    private async void Entry_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListView list && ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) is ListViewItem { DataContext: ArchiveItem item })
            await OpenChildAsync(item);
    }

    internal async Task OpenChildAsync(ArchiveItem item)
    {
        if (IsBusy || current == null) return;
        if (item.IsDirectory)
        {
            current = current with { Folder = item.Path };
            ShowLocation();
            return;
        }
        if (!ArchiveReader.IsArchive(item.Name))
        {
            ArchiveStatus.Text = "Datei kopieren oder extrahieren, um sie zu öffnen.";
            return;
        }
        await RunAsync("Verschachteltes Archiv wird gelesen …", async token =>
        {
            var archive = current;
            string destination = Path.Combine(Scratch(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(destination);
            string first = ArchiveReader.FirstVolume(item.Name);
            var volumes = Children(item.Parent)
                .Where(entry => !entry.IsDirectory && ArchiveReader.IsArchive(entry.Name)
                    && string.Equals(ArchiveReader.FirstVolume(entry.Name), first, StringComparison.OrdinalIgnoreCase)).ToArray();
            await Task.Run(() => ArchiveExport.StoreAsync(archive.Reader, volumes, destination, item.Parent, SkipConflict, token), token);
            var nested = await ReadAsync(Path.Combine(destination, item.Name), token);
            token.ThrowIfCancellationRequested();
            enclosing.Push(archive);
            current = new(nested, archive.Label + " › " + item.Name, "");
            ShowLocation();
        });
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
    private ArchiveItem[] Selected() => (selectionList ?? ArchiveContents).SelectedItems.OfType<ArchiveItem>().ToArray();
    private void SelectionList_Focused(object sender, KeyboardFocusChangedEventArgs e) => selectionList = (ListView)sender;
    private void SelectionList_RightClick(object sender, MouseButtonEventArgs e) => selectionList = (ListView)sender;
    private async void Copy_Click(object sender, RoutedEventArgs e) => await CopyAsync();
    internal async Task CopyAsync()
    {
        await ExportSelectionAsync(data =>
        {
            Clipboard.SetDataObject(data, copy: true);
            return true;
        });
    }

    internal async Task ExportSelectionAsync(Func<DataObject, bool> publish)
    {
        if (IsBusy || current == null || Selected() is not { Length: > 0 } selected) return;
        var archive = current.Reader;
        string relativeTo = selected[0].Parent;
        await RunAsync("Dateien werden zum Kopieren vorbereitet …", async token =>
        {
            string folder = ArchiveExport.NewScratchDirectory();
            bool keep = false;
            try
            {
                await Task.Run(() => ArchiveExport.StoreAsync(archive, ArchiveExport.ExpandSelection(archive, selected),
                    folder, relativeTo, SkipConflict, token), token);
                token.ThrowIfCancellationRequested();
                var data = new System.Collections.Specialized.StringCollection();
                data.AddRange(selected.Select(item => Path.Combine(folder, item.Name)).ToArray());
                var clipboard = new DataObject();
                clipboard.SetFileDropList(data);
                clipboard.SetData(DragFormat, "copy");
                clipboard.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes(1)));
                keep = publish(clipboard);
                ArchiveStatus.Text = keep ? "Auswahl zum Kopieren bereit." : "";
            }
            finally { if (!keep) DeleteScratch(folder); }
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

    private void Up_Click(object sender, RoutedEventArgs e) => Up();
    private void Close_Click(object sender, RoutedEventArgs e) => CloseRequested?.Invoke();
    private void Cancel_Click(object sender, RoutedEventArgs e) => operation?.Cancel();

    private string Scratch() => scratch ??= ArchiveExport.NewScratchDirectory();
    private static void DeleteScratch(string path)
    {
        try { Directory.Delete(path, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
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
            if (disposing && scratch != null) DeleteScratch(scratch);
        }
    }

    public void Dispose()
    {
        if (disposing) return;
        disposing = true;
        operation?.Cancel();
        if (!IsBusy && scratch != null) DeleteScratch(scratch);
    }
}
