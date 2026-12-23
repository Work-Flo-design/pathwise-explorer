using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private async Task RunNavigationHelpChecksAsync(string fixture, Action<bool, string> check)
    {
        var saved = CaptureSettings();
        string root = Path.Combine(fixture, "NameSelection");
        foreach (string name in new[] { "alpha", "abacus", "abc-folder", "z-last" })
            Directory.CreateDirectory(Path.Combine(root, name));
        File.WriteAllText(Path.Combine(root, "abc-file.txt"), "own synthetic test");
        try
        {
            await NavigateAsync(root);
            Contents.Focus();
            nameSearches[Contents].Reset();
            check(SelectNamePrefix(Contents, "abc-fi", 100)
                && Contents.SelectedItem is BrowserEntry { Name: "abc-file.txt" },
                "Right-pane name selection finds files as well as folders");
            nameSearches[Contents].Reset();
            check(SelectNamePrefix(Contents, "abc-fo", 200)
                && Contents.SelectedItem is BrowserEntry { Name: "abc-folder", IsDirectory: true },
                "Right-pane name selection finds a folder without opening it");
            Folders.Focus();
            Contents.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                { RoutedEvent = Mouse.PreviewMouseDownEvent, Source = Contents });
            check(Contents.IsKeyboardFocusWithin && Contents.SelectedItems.Count == 0,
                "Clicking blank right-hand space focuses that pane and clears selection");
            nameSearches[Contents].Reset();
            SelectNamePrefix(Contents, "abc-fo", 200);
            var previous = Contents.SelectedItem;
            check(SelectNamePrefix(Contents, "xxx", 300) && ReferenceEquals(Contents.SelectedItem, previous)
                && rightPath == root, "An absent longer prefix retains its best shorter match without navigation");
            nameSearches[Contents].Reset();
            check(!SelectNamePrefix(Contents, "no-match", 400) && ReferenceEquals(previous, Contents.SelectedItem),
                "No matching first letter preserves the right selection");

            // Route actual WPF text input through the focused list.
            nameSearches[Contents].Reset();
            Contents.Focus();
            var composition = new TextComposition(InputManager.Current, Contents, "abc-file");
            var input = new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition)
                { RoutedEvent = TextCompositionManager.PreviewTextInputEvent };
            Contents.RaiseEvent(input);
            check(input.Handled && Contents.SelectedItem is BrowserEntry { Name: "abc-file.txt" },
                "Focused list consumes real text input and selects the matching filename");

            await NavigateAsync(root);
            Folders.Focus();
            nameSearches[Folders].Reset();
            // Hold preview reading so fast follow-up letters arrive while it loads.
            var read = viewReader;
            using var gate = new ManualResetEventSlim();
            try
            {
                viewReader = (path, token) => { gate.Wait(token); return read(path, token); };
                SelectNamePrefix(Folders, "a", 500);
                check(SelectNamePrefix(Folders, "b", 600) && Folders.SelectedItem is BrowserEntry { Name: "abacus" },
                    "Middle-pane prefix continues while a previous folder preview is loading");
                check(SelectNamePrefix(Folders, "c", 700) && Folders.SelectedItem is BrowserEntry { Name: "abc-folder" },
                    "Middle-pane prefix selects the more specific abc folder");
                gate.Set();
            }
            finally { gate.Set(); viewReader = read; }
            for (int i = 0; i < 100 && IsLoadingView; i++) await Task.Delay(20);
            check(rightPath == Path.Combine(root, "abc-folder") && history.Current == root,
                "Typing in the middle uses normal preview behavior without navigating the middle pane");

            // Restrict tree candidates to our own nodes, preserving all existing roots.
            var treeRoot = CreateNode("type-root", root);
            var one = CreateNode("typed-alpha", root);
            var two = CreateNode("typed-abc", root);
            treeRoot.Items.Clear();
            treeRoot.Items.Add(one); treeRoot.Items.Add(two);
            Locations.Items.Add(treeRoot);
            try
            {
                treeRoot.IsExpanded = true;
                Locations.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Locations.Focus();
                nameSearches[Locations].Reset();
                check(SelectNamePrefix(Locations, "typed-abc", 800) && ReferenceEquals(Locations.SelectedItem, two),
                    "Tree prefix selection finds an expanded visible folder");
                treeRoot.IsExpanded = false;
                nameSearches[Locations].Reset();
                check(!VisibleTreeNodes(Locations.Items).Contains(two),
                    "Tree name search excludes children of collapsed folders");
                treeRoot.IsExpanded = true;
                Locations.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                var expander = treeRoot.Template.FindName("Expander", treeRoot) as ToggleButton;
                check(expander is { ActualWidth: >= 18, ActualHeight: >= 18 }
                    && Math.Abs(expander.ActualWidth - expander.ActualHeight) < .5,
                    "Tree expander has an icon-sized square hit target");
                foreach (var point in new[] { new Point(1, 1), new Point(16, 1), new Point(1, 16), new Point(16, 16) })
                {
                    var hit = expander!.InputHitTest(point) as DependencyObject;
                    check(ReferenceEquals(ClosestContainer<ToggleButton>(hit), expander) && !CanStartFileDrag(hit),
                        $"Expander corner is clickable and cannot begin file/source dragging: {point}");
                }
                expander!.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
                check(!treeRoot.IsExpanded, "Square expander binding still collapses the tree");
            }
            finally { Locations.Items.Remove(treeRoot); }
            for (int i = 0; i < 100 && IsLoadingView; i++) await Task.Delay(20);

            var top = Host.HelpMenu.Items.OfType<MenuItem>().Single();
            check((string)top.Header == "Hilfe" && top.Items.OfType<MenuItem>().Select(x => (string)x.Header)
                .SequenceEqual(new[] { "Hilfe", "Über PathWise Explorer" }), "Help menu exposes Help and About");
            Host.UpdateLayout();
            var actionButtons = VisualChildren<Button>(Commands).Where(button => button.Tag is string).ToArray();
            check(actionButtons.Length == 6, "The file toolbar contains all six action buttons");
            foreach (var control in actionButtons.Cast<Control>().Append(Host.SettingsButton).Append(top))
            {
                string glyph = ActionIcon.GetGlyph(control);
                string label = control is Button button ? (string)button.Content : (string)top.Header;
                if (control is Button { Tag: "new" })
                {
                    var paths = VisualChildren<System.Windows.Shapes.Path>(control).ToArray();
                    check(paths.Any(path => path.Name == "FolderOutline" && Equals(path.Stroke, control.Foreground))
                        && paths.Any(path =>
                            path.Name == "FolderPlus" && path.Stroke != null && path.Parent is Border
                            { HorizontalAlignment: HorizontalAlignment.Left, VerticalAlignment: VerticalAlignment.Bottom }),
                        "New Folder uses the toolbar foreground for its folder outline and lower-left plus");
                    continue;
                }
                var content = VisualChildren<TextBlock>(control).ToArray();
                check(glyph.Length > 0 && content.Any(item => item.Text == glyph && item.ActualWidth > 0),
                    $"The Windows glyph is rendered next to {label} ({string.Join(", ", content.Select(item => $"{item.Text}: {item.ActualWidth}"))})");
            }
            var about = new InfoWindow(true) { Owner = Host };
            try
            {
                about.Show();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                check(about.IsVisible && about.VersionText.Text.Contains("0.8.4")
                    && InfoWindow.ProgramVersion == "0.8.4", "About displays the actual assembly version");
                check(about.Body.Text.Contains("GPT-6.2 Sol · Mittel"), "About shows the configured Codex model and reasoning level");
                check(about.ProjectLink.NavigateUri.AbsoluteUri == InfoWindow.RepositoryUrl
                    && about.DownloadsLink.NavigateUri.AbsoluteUri == InfoWindow.ReleasesUrl
                    && about.Links.Visibility == Visibility.Visible, "About links to the project and available GitHub downloads");
            }
            finally { about.Close(); }
            var help = new InfoWindow(false) { Owner = Host };
            try
            {
                help.Show();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                check(help.IsVisible && help.Body.Text.Contains("Strg+N") && help.Body.Text.Contains("Strg + Mausrad"),
                    "Help opens a local readable guide without a network request");
                await CheckGuideWindowAsync(help, check);
            }
            finally { help.Close(); }
        }
        finally
        {
            ApplySavedSettings(saved);
            await NavigateAsync(fixture);
        }
    }
}
