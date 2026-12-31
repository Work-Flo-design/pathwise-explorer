using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunInlineRenameChecksAsync(string fixture, Action<bool, string> check)
    {
        await NavigateAsync(fixture);
        var alpha = Contents.Items.OfType<BrowserEntry>().Single(entry => entry.Name == "Alpha");
        await OpenFromRightDoubleClickAsync(alpha);
        for (int i = 0; i < 200 && !InteractionRules.SamePath(rightPath, alpha.FullPath); i++) await Task.Delay(10);
        check(InteractionRules.SamePath(history.Current, fixture) && InteractionRules.SamePath(rightPath, alpha.FullPath) &&
            Folders.SelectedItem is BrowserEntry { Name: "Alpha" },
            "Double-clicking a folder on the right selects the middle folder and keeps the middle level");

        await NavigateAsync(fixture);
        await ClearFolderPreviewAsync();
        await CheckRename(Contents, "report.txt", "renamed.txt", directory: false);
        await CheckRename(Folders, "Beta", "Renamed Folder", directory: true);

        async Task CheckRename(ListView list, string name, string replacement, bool directory)
        {
            var entry = list.Items.OfType<BrowserEntry>().Single(item => item.Name == name);
            list.SelectedItem = entry;
            list.ScrollIntoView(entry);
            list.UpdateLayout();
            var row = (ListViewItem)list.ItemContainerGenerator.ContainerFromItem(entry);
            row.Focus();
            var label = FindName(row) ?? throw new InvalidOperationException("Missing inline editor anchor: " + name);
            BeginInlineRename(label, entry);
            var layer = AdornerLayer.GetAdornerLayer(label)!;
            var editor = layer.GetAdorners(label)!.OfType<RenameAdorner>().Single();
            var input = (TextBox)VisualTreeHelper.GetChild(editor, 0);
            check(input.Text == name && (directory || input.SelectedText == "report"),
                "Inline editing selects the original name and preserves the file extension: " + name);
            input.Text = replacement;
            input.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(input), Environment.TickCount, Key.Enter)
                { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            string target = Path.Combine(fixture, replacement);
            for (int i = 0; i < 200 && (fileOperationBusy || !(directory ? Directory.Exists(target) : File.Exists(target))); i++)
                await Task.Delay(10);
            check(directory ? Directory.Exists(target) : File.Exists(target), "Inline rename commits: " + replacement);
        }
    }

    private static TextBlock? FindName(DependencyObject visual)
    {
        if (visual is TextBlock { Tag: "InlineRenameName" } label) return label;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(visual); i++)
            if (FindName(VisualTreeHelper.GetChild(visual, i)) is { } found) return found;
        return null;
    }
}
