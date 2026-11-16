using System.Globalization;
using System.Windows;
using System.IO;

namespace Pathwise.App;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, failure) =>
        {
            failure.Handled = true;
            string? log = SaveFailure(failure.Exception);
            MessageBox.Show("Pathwise Explorer konnte einen Vorgang nicht abschliessen.\n\n" + failure.Exception.Message + (log == null ? "" : "\n\nFehlerbericht: " + log), "Pathwise Explorer", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, failure) => { if (failure.ExceptionObject is Exception error) SaveFailure(error); };
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("de-CH");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
        PointerToolTips.Register();
        base.OnStartup(e);
    }

    internal static string? SaveFailure(Exception error)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PathwiseExplorer");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "startup-error.log");
            File.AppendAllText(path, $"{DateTimeOffset.Now:O}\n{error}\n\n");
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }
}
