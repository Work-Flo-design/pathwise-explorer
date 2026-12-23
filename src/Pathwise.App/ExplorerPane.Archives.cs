using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private ArchiveBrowser? archiveView;

    private async Task OpenArchiveAsync(string path, bool extract = false)
    {
        SearchInput.Clear();
        await NavigateAsync(path);
        if (extract && archiveView is { } view && view.Origin.Equals(path, StringComparison.OrdinalIgnoreCase))
            await view.ExtractAllAsync();
    }

    private static IEnumerable<string> ArchiveCandidates(string path)
    {
        for (string? candidate = path; candidate != null; candidate = Path.GetDirectoryName(candidate))
            if (ArchiveReader.IsArchive(candidate)) yield return candidate;
    }

    private async Task<bool> ShowArchiveAsync(string origin, string path, CancellationToken token)
    {
        if (archiveView is { } existing && existing.Origin.Equals(origin, StringComparison.OrdinalIgnoreCase))
            return await existing.NavigateAsync(path, token);

        var view = new ArchiveBrowser(Host, origin);
        if (!await view.NavigateAsync(path, token) || token.IsCancellationRequested || closing)
        {
            view.Dispose();
            return false;
        }
        CloseArchive();
        StopWatchingVisibleFolders();
        archiveView = view;
        view.CloseRequested += async () => await NavigateAsync(Path.GetDirectoryName(origin));
        view.NavigateRequested += value => NavigateAsync(value);
        view.ExtractionFinished += RefreshAfterExtractionAsync;
        view.ArchiveUpButton.IsEnabled = true;
        BindingOperations.SetBinding(view.ArchiveFoldersWidth, ColumnDefinition.WidthProperty,
            new Binding(nameof(ActualWidth)) { Source = RegularFoldersPane, Converter = ArchiveColumnWidth.Instance });
        Grid.SetColumn(view, 2);
        Grid.SetColumnSpan(view, 3);
        Panel.SetZIndex(RightSplitter, 1);
        RegularFoldersPane.Visibility = RegularContentsPane.Visibility = Visibility.Hidden;
        PaneGrid.Children.Add(view);
        SetArchiveCommands(false);
        view.ArchiveContents.Focus();
        return true;
    }

    private sealed class ArchiveColumnWidth : IValueConverter
    {
        internal static readonly ArchiveColumnWidth Instance = new();
        public object Convert(object value, Type type, object parameter, System.Globalization.CultureInfo culture) =>
            new GridLength(Math.Max(0, (double)value));
        public object ConvertBack(object value, Type type, object parameter, System.Globalization.CultureInfo culture) =>
            throw new NotSupportedException();
    }

    private void CommitNavigation(string? path, int direction)
    {
        if (direction < 0) history.Back();
        else if (direction > 0) history.Forward();
        else history.Visit(path);
        HasNavigated = true;
        Address.Text = path ?? "Schnellzugriff";
        BackButton.IsEnabled = history.CanBack;
        ForwardButton.IsEnabled = history.CanForward;
        UpButton.IsEnabled = path != null;
    }

    private void CloseArchive()
    {
        if (archiveView is not { } view) return;
        archiveView = null;
        PaneGrid.Children.Remove(view);
        view.Dispose();
        RegularFoldersPane.Visibility = RegularContentsPane.Visibility = Visibility.Visible;
        SetArchiveCommands(true);
    }

    private void SetArchiveCommands(bool writable)
    {
        foreach (var button in CommandButtons.Children.OfType<Button>())
            if (button.Tag is string command && command != "copy") button.IsEnabled = writable;
        SortPicker.IsEnabled = SortDirection.IsEnabled = ViewPicker.IsEnabled = ResetFolderButton.IsEnabled = writable;
    }

    private async Task InspectContainerAsync(string path)
    {
        var view = new ArchiveBrowser(Host, path, singlePane: true);
        view.ExtractionFinished += RefreshAfterExtractionAsync;
        var window = new Window
        {
            Title = "Inhalt – " + Path.GetFileName(path),
            Style = (Style)Application.Current.Resources[typeof(Window)],
            Owner = Host,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 570,
            Height = 420,
            MinWidth = 380,
            MinHeight = 240,
            Content = view
        };
        view.CloseRequested += window.Close;
        window.Closed += (_, _) => view.Dispose();
        window.Show();
        if (!await view.OpenAsync() && window.IsVisible) window.Close();
    }
}
