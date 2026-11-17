using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Pathwise.Core;

namespace Pathwise.App;

internal sealed class EntryInfoTipConverter : IValueConverter
{
    internal static readonly EntryInfoTipConverter Instance = new();
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is BrowserEntry entry ? new EntryInfoTip(entry) : null;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

internal sealed class EntryInfoTip : ToolTip
{
    private readonly BrowserEntry entry;
    private readonly TextBlock text = new() { TextWrapping = TextWrapping.Wrap, MaxWidth = 500 };
    private CancellationTokenSource? cancellation;

    internal EntryInfoTip(BrowserEntry entry)
    {
        this.entry = entry;
        PointerToolTips.Attach(this);
        Content = text;
        text.Text = BaseText(entry);
        SetResourceReference(BackgroundProperty, "InformationBackgroundBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");
        SetResourceReference(BorderBrushProperty, "LineBrush");
        SetResourceReference(FontFamilyProperty, SystemFonts.MessageFontFamilyKey);
        SetResourceReference(FontSizeProperty, SystemFonts.MessageFontSizeKey);
        Opened += OnOpened;
        Closed += (_, _) => { cancellation?.Cancel(); cancellation = null; };
    }

    internal static string BaseText(BrowserEntry entry) => entry.Name
        + (entry.IsDirectory ? "\nOrdner" : "\nGröße: " + (string.IsNullOrEmpty(entry.Size) ? "Nicht verfügbar" : entry.Size))
        + "\nGeändert: " + (string.IsNullOrEmpty(entry.Changed) ? "Nicht verfügbar" : entry.Changed);

    private async void OnOpened(object sender, RoutedEventArgs e)
    {
        cancellation?.Cancel();
        var request = new CancellationTokenSource();
        cancellation = request;
        text.Text = BaseText(entry);
        try
        {
            var dimensions = await WindowsImageProperties.GetAsync(entry, request.Token);
            if (IsOpen && !request.IsCancellationRequested && dimensions is { } size)
                text.Text += $"\nAuflösung: {size.Width} × {size.Height} Pixel";
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(cancellation, request)) cancellation = null;
            request.Dispose();
        }
    }
}