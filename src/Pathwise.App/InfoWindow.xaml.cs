using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;

namespace Pathwise.App;

public partial class InfoWindow : Window
{
    internal const string RepositoryUrl = "https://github.com/Work-Flo-design/pathwise-explorer";
    internal const string ReleasesUrl = RepositoryUrl + "/releases";
    internal static string ProgramVersion => typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "Unbekannt";

    internal InfoWindow(bool about)
    {
        InitializeComponent();
        MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 40);
        Title = Heading.Text = about ? "Über PathWise Explorer" : "Hilfe";
        if (about)
        {
            VersionText.Text = "Installierte Version: " + ProgramVersion;
            VersionText.Visibility = Links.Visibility = Visibility.Visible;
            ProjectLink.NavigateUri = new Uri(RepositoryUrl);
            DownloadsLink.NavigateUri = new Uri(ReleasesUrl);
            Body.Text = "Kostenloser Datei-Explorer für Windows 11.\n\nErstellt mit OpenAI Codex · GPT-6.2 Sol · Mittel.";
        }
        else
        {
            Title = "PathWise Explorer – Benutzeranleitung";
            Heading.Text = "Benutzeranleitung";
            SizeToContent = SizeToContent.Manual;
            ResizeMode = ResizeMode.CanResizeWithGrip;
            MinWidth = 360; MinHeight = 300;
            MaxHeight = double.PositiveInfinity;
            Width = Math.Min(800, SystemParameters.WorkArea.Width - 40);
            Height = Math.Min(720, SystemParameters.WorkArea.Height - 40);
            Body.Text = UserGuide.PlainText;
            InfoScroll.Visibility = Visibility.Collapsed;
            GuideReader.Visibility = Visibility.Visible;
            GuideReader.Document = UserGuide.CreateDocument();
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Link_Navigate(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        if (e.Uri.AbsoluteUri != RepositoryUrl && e.Uri.AbsoluteUri != ReleasesUrl) return;
        try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        { MessageBox.Show(this, "Der GitHub-Link konnte nicht geöffnet werden: " + ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Information); }
    }
}

public partial class MainWindow
{
    private void Help_Click(object sender, RoutedEventArgs e) => new InfoWindow(false) { Owner = this }.ShowDialog();
    private void About_Click(object sender, RoutedEventArgs e) => new InfoWindow(true) { Owner = this }.ShowDialog();
}