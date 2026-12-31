using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private TextBlock? renameCandidate;
    private DispatcherTimer? renameDelay;

    private TextBlock? FindRenameCandidate(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 1 || Keyboard.Modifiers != ModifierKeys.None || IsLoadingView ||
            Host.HasRunningFileOperation || sender is not ListView { SelectedItems.Count: 1 }) return null;
        var name = ClosestContainer<TextBlock>(e.OriginalSource as DependencyObject);
        return name is { Tag: "InlineRenameName", DataContext: BrowserEntry { IsParent: false } entry } &&
            !entry.FullPath.StartsWith('@') && !InteractionRules.IsRoot(entry.FullPath) &&
            ClosestContainer<ListViewItem>(name) is { IsSelected: true } ? name : null;
    }

    private void StopRenameDelay()
    {
        renameDelay?.Stop();
        renameDelay = null;
    }

    private void ScheduleInlineRename(TextBlock name)
    {
        StopRenameDelay();
        var entry = (BrowserEntry)name.DataContext;
        var delay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(GetDoubleClickTime()) };
        renameDelay = delay;
        delay.Tick += (_, _) =>
        {
            StopRenameDelay();
            if (name.IsVisible && ReferenceEquals(name.DataContext, entry) && !IsLoadingView && !Host.HasRunningFileOperation &&
                Mouse.LeftButton == MouseButtonState.Released && ClosestContainer<ListViewItem>(name) is { IsSelected: true, IsKeyboardFocusWithin: true })
                BeginInlineRename(name, entry);
        };
        delay.Start();
    }

    private void BeginInlineRename(TextBlock name, BrowserEntry entry)
    {
        if (AdornerLayer.GetAdornerLayer(name) is not { } layer) return;
        var row = ClosestContainer<ListViewItem>(name);
        var input = new TextBox { Text = entry.Name, Padding = new Thickness(1, 0, 1, 0), MinWidth = 45 };
        System.Windows.Automation.AutomationProperties.SetName(input, "Umbenennen");
        var editor = new RenameAdorner(name, input);
        bool finished = false;

        async Task FinishAsync(bool commit)
        {
            if (finished) return;
            finished = true;
            layer.Remove(editor);
            name.Unloaded -= Unloaded;
            string updatedName = input.Text.Trim();
            if (!commit || updatedName == entry.Name || closing || Host.HasRunningFileOperation) return;
            if (updatedName.Length == 0 || updatedName is "." or ".." ||
                updatedName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || updatedName.EndsWith('.'))
            {
                Status.Text = "Bitte einen gültigen Namen ohne Pfad eingeben.";
                return;
            }
            string parent = Path.GetDirectoryName(entry.FullPath)!;
            var owner = new WindowInteropHelper(Host).Handle;
            try
            {
                await RunFileOperation(() => ShellActions.RenameAsync(entry.FullPath, updatedName, owner), [parent]);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or ExternalException)
            {
                Status.Text = "Umbenennen fehlgeschlagen: " + error.Message;
            }
        }

        void Unloaded(object sender, RoutedEventArgs e) => _ = FinishAsync(false);

        name.Unloaded += Unloaded;
        input.LostKeyboardFocus += async (_, _) => await FinishAsync(true);
        input.PreviewKeyDown += async (_, e) =>
        {
            if (e.Key is not (Key.Enter or Key.Escape)) return;
            e.Handled = true;
            await FinishAsync(e.Key == Key.Enter);
            if (row?.IsLoaded == true) row.Focus();
        };
        layer.Add(editor);
        input.Focus();
        string extension = entry.IsDirectory ? "" : Path.GetExtension(entry.Name);
        input.Select(0, entry.Name.Length - extension.Length);
    }

    [DllImport("user32.dll")]
    private static extern uint GetDoubleClickTime();

    private sealed class RenameAdorner : Adorner
    {
        private readonly TextBox editor;
        private readonly VisualCollection visuals;

        internal RenameAdorner(UIElement element, TextBox editor) : base(element)
        {
            this.editor = editor;
            visuals = new VisualCollection(this) { editor };
        }

        protected override int VisualChildrenCount => visuals.Count;
        protected override Visual GetVisualChild(int index) => visuals[index];

        protected override Size MeasureOverride(Size constraint)
        {
            editor.Measure(new Size(Math.Max(45, AdornedElement.RenderSize.Width + 12), double.PositiveInfinity));
            return editor.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            editor.Arrange(new Rect(new Point(-2, -1), finalSize));
            return finalSize;
        }
    }
}
