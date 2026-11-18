using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

// Multiple-selection properties are metadata-only. Single selections retain Windows Properties.
internal sealed class SelectionPropertiesWindow : Window
{
    private readonly CancellationTokenSource cancellation = new();
    internal TextBlock Result { get; } = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 16, 0, 0) };
    internal TextBlock Progress { get; } = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 16) };
    internal Button Stop { get; } = new() { Content = "Berechnung abbrechen", HorizontalAlignment = HorizontalAlignment.Right };
    internal Task Calculation { get; private set; } = Task.CompletedTask;

    internal SelectionPropertiesWindow(BrowserEntry[] selection, Func<SearchIndex> index)
    {
        Title = "Eigenschaften der Auswahl";
        Width = 480; SizeToContent = SizeToContent.Height; MinWidth = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "CanvasBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");
        var content = new StackPanel { Margin = new Thickness(24) };
        var direct = EntryTotals.From(selection);
        content.Children.Add(new TextBlock { Text = $"Ausgewählt: {direct.Folders:N0} Ordner · {direct.Files:N0} Dateien", FontWeight = FontWeights.SemiBold });
        content.Children.Add(Result);
        content.Children.Add(Progress);
        content.Children.Add(new TextBlock { Text = "Unterordner, versteckte und Systemdateien werden mitgezählt. Größe entspricht der Dateilänge. Verknüpfte Ordner werden nicht verfolgt. Cloud-Dateiinhalte werden nicht heruntergeladen.", TextWrapping = TextWrapping.Wrap });
        content.Children.Add(Stop);
        Content = content;
        Stop.Click += (_, _) => { if (cancellation.IsCancellationRequested || Calculation.IsCompleted) Close(); else cancellation.Cancel(); };
        Closed += (_, _) => cancellation.Cancel();
        Loaded += (_, _) => Calculation = CalculateAsync(selection, index);
    }
    private async Task CalculateAsync(BrowserEntry[] selection, Func<SearchIndex> getIndex)
    {
        var token = cancellation.Token;
        Progress.Text = "Vorläufige Werte aus dem Index werden ermittelt …";
        try
        {
            var index = await Task.Run(getIndex, token);
            var estimated = await Task.Run(() => SelectionProperties.Measure(selection, index.CachedDirectory, null, token), token);
            Apply(estimated);
            Progress.Text = "Metadaten werden geprüft …";
            // Await every publication: no unbounded queue of stale progress updates.
            void Publish(SelectionMeasurement value)
            {
                Dispatcher.InvokeAsync(() => { if (!token.IsCancellationRequested && IsVisible) Apply(value); },
                    DispatcherPriority.Background, token).Task.GetAwaiter().GetResult();
            }
            await Task.Run(() => SelectionProperties.Measure(selection, null, Publish, token), token);
            Stop.Content = "Schließen";
        }
        catch (OperationCanceledException)
        {
            if (IsVisible) { Progress.Text = "Berechnung abgebrochen – angezeigte Werte sind unvollständig."; Stop.Content = "Schließen"; }
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            if (IsVisible) { Progress.Text = "Berechnung unvollständig: " + ex.Message; Stop.Content = "Schließen"; }
        }
    }
    private void Apply(SelectionMeasurement value)
    {
        Result.Text = $"{(value.Provisional ? "Vorläufig aus dem Index" : "Rekursiver Gesamtbestand")}:\n{value.Totals.Folders:N0} Ordner · {value.Totals.Files:N0} Dateien\n{StatusSummary.Size(value.Totals.Bytes)}";
        Progress.Text = value.Provisional ? "Vorläufige Werte – Metadaten werden anschließend geprüft."
            : value.Finished ? value.Skipped == 0 ? "Berechnung abgeschlossen." : $"Unvollständig: {value.Skipped:N0} Bereiche nicht lesbar oder verknüpft."
            : "Metadaten werden geprüft …";
    }
}
