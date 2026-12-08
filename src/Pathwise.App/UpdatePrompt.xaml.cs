using System.Windows;

namespace Pathwise.App;

public partial class UpdatePrompt : Window
{
    internal UpdatePrompt(Version version, Window? owner)
    {
        InitializeComponent();
        Question.Text = $"Version {version} ist verfügbar. Wollen Sie jetzt installieren?";
        if (owner is { IsVisible: true, WindowState: not WindowState.Minimized })
        {
            Owner = owner;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }

    internal UpdateChoice Choice { get; private set; }

    private void Yes_Click(object sender, RoutedEventArgs e) => Choose(UpdateChoice.Install);
    private void No_Click(object sender, RoutedEventArgs e) => Choose(UpdateChoice.Skip);
    private void Later_Click(object sender, RoutedEventArgs e) => Choose(UpdateChoice.Later);

    private void Choose(UpdateChoice choice)
    {
        Choice = choice;
        Close();
    }
}
