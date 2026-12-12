using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private ArchiveBrowser? archiveView;

    private async Task OpenArchiveAsync(string path, bool extract = false)
    {
        CloseArchive();
        SearchInput.Clear();
        var view = new ArchiveBrowser(Host, path);
        archiveView = view;
        view.CloseRequested += CloseArchive;
        view.LocationChanged += value => Address.Text = value;
        Grid.SetColumn(view, 2);
        Grid.SetColumnSpan(view, 3);
        RegularFoldersPane.Visibility = RegularContentsPane.Visibility = Visibility.Hidden;
        RightSplitter.Visibility = Visibility.Hidden;
        PaneGrid.Children.Add(view);
        Address.Text = path;
        BackButton.IsEnabled = UpButton.IsEnabled = true;
        ForwardButton.IsEnabled = false;
        SortPicker.IsEnabled = SortDirection.IsEnabled = ViewPicker.IsEnabled = false;
        if (!await view.OpenAsync())
        {
            if (ReferenceEquals(view, archiveView)) CloseArchive();
            return;
        }
        if (extract && ReferenceEquals(view, archiveView)) await view.ExtractAllAsync();
    }

    private void CloseArchive()
    {
        if (archiveView is not { } view) return;
        archiveView = null;
        PaneGrid.Children.Remove(view);
        view.Dispose();
        RegularFoldersPane.Visibility = RegularContentsPane.Visibility = Visibility.Visible;
        RightSplitter.Visibility = Visibility.Visible;
        Address.Text = history.Current ?? "Schnellzugriff";
        BackButton.IsEnabled = history.CanBack;
        ForwardButton.IsEnabled = history.CanForward;
        UpButton.IsEnabled = history.Current != null;
        SortPicker.IsEnabled = SortDirection.IsEnabled = ViewPicker.IsEnabled = true;
    }

    private async Task InspectContainerAsync(string path)
    {
        var view = new ArchiveBrowser(Host, path, singlePane: true);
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
