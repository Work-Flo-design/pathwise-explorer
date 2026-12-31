using System.IO;
using System.Windows;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private CancellationTokenSource? archiveCopyCancellation;

    private void CancelArchiveCopy_Click(object sender, RoutedEventArgs e) => archiveCopyCancellation?.Cancel();

    private async Task<bool> CopyArchiveExportAsync(string[] sources, string destination)
    {
        if (Host.HasRunningFileOperation) return false;
        using var cancellation = new CancellationTokenSource();
        archiveCopyCancellation = cancellation;
        CancelArchiveCopyButton.Visibility = Visibility.Visible;
        int lastDisplayed = 0;
        var progress = new Progress<int>(count =>
        {
            if (archiveCopyCancellation != cancellation || count == lastDisplayed) return;
            lastDisplayed = count;
            Status.Text = $"{count} Dateien aus Archiv kopiert …";
        });

        Task<ArchiveConflict> Conflict(string path) => Dispatcher.InvokeAsync(() =>
        {
            var result = MessageBox.Show(Host, $"«{path}» ist bereits vorhanden. Datei ersetzen?", "Dateikonflikt",
                MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.No);
            return result == MessageBoxResult.Yes ? ArchiveConflict.Replace :
                result == MessageBoxResult.No ? ArchiveConflict.Skip : ArchiveConflict.Cancel;
        }, System.Windows.Threading.DispatcherPriority.Normal, cancellation.Token).Task;

        try
        {
            return await RunFileOperation(() =>
            {
                Status.Text = "Archivdateien werden eingefügt …";
                return Task.Run(() => ArchiveExport.CopyStagedAsync(sources, destination, Conflict, progress, cancellation.Token));
            }, [destination]);
        }
        finally
        {
            archiveCopyCancellation = null;
            CancelArchiveCopyButton.Visibility = Visibility.Collapsed;
        }
    }
}
