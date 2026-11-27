using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

public partial class ExplorerPane
{
    private static void WriteTestPicture(string path)
    {
        int width = 640, height = 480, stride = width * 4;
        byte[] data = new byte[stride * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * stride + x * 4;
                data[i] = (byte)(x % 256); data[i + 1] = (byte)(y % 256); data[i + 2] = 180; data[i + 3] = 255;
            }
        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, data, stride);
        BitmapEncoder encoder = Path.GetExtension(path).Equals(".jpg", StringComparison.OrdinalIgnoreCase) ? new JpegBitmapEncoder() : new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(path);
        encoder.Save(output);
    }

    private async Task RunAppearanceChecksAsync(string fixture, Action<bool, string> check)
    {
        var original = CaptureSettings();
        string root = Path.Combine(fixture, "Appearance");
        string a = Path.Combine(root, "A"), b = Path.Combine(root, "B");
        Directory.CreateDirectory(a); Directory.CreateDirectory(b);
        File.WriteAllText(Path.Combine(root, "test.log"), "log");
        var photo = Path.Combine(root, "photo.png");
        WriteTestPicture(photo);
        try
        {
            ApplySavedSettings(new());
            PaneGrid.UpdateLayout();
            check(Math.Abs(LeftWidth.ActualWidth - MiddleWidth.ActualWidth) < 2 && Math.Abs(RightWidth.ActualWidth - 2 * LeftWidth.ActualWidth) < 2, "First start uses the requested 25/25/50 pane distribution");
            Host.Width = 1500; Host.Height = 900;
            LeftWidth.Width = new GridLength(3, GridUnitType.Star);
            MiddleWidth.Width = new GridLength(2, GridUnitType.Star);
            RightWidth.Width = new GridLength(5, GridUnitType.Star);
            PaneGrid.UpdateLayout();
            var saved = CaptureSettings();
            string settings = Path.Combine(root, "settings.json");
            SettingsStore.Write(settings, saved);
            var loaded = SettingsStore.Read(settings);
            ApplySavedSettings(loaded);
            PaneGrid.UpdateLayout();
            check(Math.Abs(Host.Width - 1500) < 1 && Math.Abs(Host.Height - 900) < 1 && Math.Abs(LeftWidth.ActualWidth / RightWidth.ActualWidth - .6) < .02 && Math.Abs(MiddleWidth.ActualWidth / RightWidth.ActualWidth - .4) < .02, "Window size and all three pane weights survive a settings-file round trip");
            Host.WindowState = WindowState.Maximized;
            UpdateLayout();
            var maximized = CaptureSettings();
            check(maximized.Maximized && Math.Abs(maximized.Width - 1500) < 2 && maximized.RightPane > 0, "Maximized windows store restore dimensions and actual three-pane proportions");
            Host.WindowState = WindowState.Normal;
            File.WriteAllText(settings, """{"Width":1360,"Height":840,"LeftPane":245,"MiddlePane":300,"Theme":"Dunkel","Maximized":false}""");
            check(Math.Abs(SettingsStore.Read(settings).RightPane - 763) < 1, "Legacy settings without a right-pane value are migrated");
            File.WriteAllText(settings, """{"Width":1500,"Height":900}""");
            var missingPanes = SettingsStore.Read(settings);
            check(missingPanes.LeftPane == 1 && missingPanes.MiddlePane == 1 && missingPanes.RightPane == 2, "Settings without stored pane widths retain the 25/25/50 defaults");
            File.WriteAllText(settings, "{broken");
            check(SettingsStore.Read(settings).RightPane == 2, "Corrupt settings fall back to safe default pane weights");

            ApplySavedSettings(new());
            await NavigateAsync(a);
            ViewPicker.SelectedIndex = (int)ContentView.Medium;
            SortPicker.SelectedIndex = (int)SortField.Size;
            SortDirection_Click(SortDirection, new RoutedEventArgs());
            await NavigateAsync(b);
            check(contentView == ContentView.Details && sortField == SortField.Name && !sortDescending, "New folders inherit global view and sorting");
            defaultView = ContentView.Small; defaultSort = SortField.Modified;
            ApplyFolderPreferences();
            check(contentView == ContentView.Small && sortField == SortField.Modified, "Changed global defaults affect folders without their own overrides");
            await NavigateAsync(a);
            check(contentView == ContentView.Medium && sortField == SortField.Size && sortDescending, "Folder-specific view, sort and direction survive leaving and reopening");
            var perFolder = CaptureSettings();
            SettingsStore.Write(settings, perFolder);
            folderPreferences.Clear();
            ApplySavedSettings(SettingsStore.Read(settings));
            await NavigateAsync(a);
            check(contentView == ContentView.Medium && sortField == SortField.Size && sortDescending, "Folder preferences persist through serialization and reload");
            ResetFolder_Click(this, new RoutedEventArgs());
            check(contentView == ContentView.Small && sortField == SortField.Modified && !folderPreferences.ContainsKey(PreferenceKey), "Reset folder restores global defaults and removes only its override");

            await NavigateAsync(root);
            var entry = Contents.Items.OfType<BrowserEntry>().Single(e => e.FullPath == photo);
            foreach (var mode in Enum.GetValues<ContentView>())
            {
                Contents.SelectedItem = entry;
                ViewPicker.SelectedIndex = (int)mode;
                Contents.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                check(Contents.SelectedItems.Contains(entry) && ((mode == ContentView.Details) == (Contents.View is GridView)), "Requested view works without losing file selection: " + mode);
            }
            ViewPicker.SelectedIndex = (int)ContentView.Small;
            Contents.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(VisualChildren<ThumbnailIcon>(Contents).All(i => !i.Thumbnails), "Small symbols request file-type icons without photo thumbnails");
            ViewPicker.SelectedIndex = (int)ContentView.Medium;
            Contents.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(VisualChildren<ThumbnailIcon>(Contents).Any(i => i.Thumbnails && i.Entry?.FullPath == photo), "Medium symbols request thumbnails and retain complete filename metadata");
            var image = await WindowsThumbnails.GetAsync(entry, 96, true, CancellationToken.None);
            check(image is BitmapSource { IsFrozen: true, PixelWidth: > 16 }, "Windows produces a real frozen PNG content thumbnail");
            bool cancelled = false;
            try { await WindowsThumbnails.GetAsync(entry, 96, true, new CancellationToken(true)); }
            catch (OperationCanceledException) { cancelled = true; }
            check(cancelled, "Cancelled thumbnail requests stop before native extraction");
            check(WindowsThumbnails.IsOnline((FileAttributes)0x400000) && !WindowsThumbnails.IsOnline(FileAttributes.Normal), "Cloud-only attributes select the dedicated cloud-provider path");

            ViewPicker.SelectedIndex = (int)ContentView.Small;
            rightEntries = Enumerable.Range(0, 1000).Select(i => new BrowserEntry($"item-{i:D4}.log", Path.Combine(root, $"item-{i:D4}.log"), false, 1, null)).ToArray();
            ApplySort();
            Contents.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var panel = VisualChildren<VirtualizingIconPanel>(Contents).Single();
            check(panel.RealizedCount < 150 && Contents.ItemContainerGenerator.ContainerFromIndex(999) == null, "Icon layout virtualizes a thousand entries instead of realizing the whole directory");
            Contents.ScrollIntoView(Contents.Items[999]);
            Contents.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            check(Contents.ItemContainerGenerator.ContainerFromIndex(999) != null && panel.RealizedCount < 150, "Virtual icon scrolling realizes the final row and remains bounded");
            await RunLargeFolderScrollChecksAsync(photo, check);
            Contents.SelectAll();
            Contents.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent, Source = Contents });
            check(Contents.SelectedItems.Count == 0 && history.Current == root, "Blank-space click clears selection in symbol views without navigation");

            File.WriteAllText(Path.Combine(root, "hidden.txt"), "hidden");
            File.SetAttributes(Path.Combine(root, "hidden.txt"), FileAttributes.Hidden);
            File.WriteAllText(Path.Combine(root, "system.txt"), "system");
            File.SetAttributes(Path.Combine(root, "system.txt"), FileAttributes.Hidden | FileAttributes.System);
            showHidden = showSystem = true;
            await NavigateAsync(root);
            check(Contents.Items.OfType<BrowserEntry>().Any(e => e.Name == "hidden.txt") && Contents.Items.OfType<BrowserEntry>().Any(e => e.Name == "system.txt"), "Session visibility switches affect the real right-hand listing");
            SettingsStore.Write(settings, CaptureSettings());
            check(!File.ReadAllText(settings).Contains("showHidden", StringComparison.OrdinalIgnoreCase) && !File.ReadAllText(settings).Contains("showSystem", StringComparison.OrdinalIgnoreCase), "Hidden/system visibility is never persisted");
            ApplySavedSettings(SettingsStore.Read(settings));
            await NavigateAsync(root);
            check(!showHidden && !showSystem && !Contents.Items.OfType<BrowserEntry>().Any(e => e.Name is "hidden.txt" or "system.txt"), "Reloading settings hides hidden and system files again");
            if (Environment.GetCommandLineArgs().Contains("--test-cloud-thumbnails")) await RunCloudThumbnailCheckAsync(root, check);
        }
        finally
        {
            showHidden = showSystem = false;
            Host.WindowState = WindowState.Normal;
            ApplySavedSettings(original);
            ApplyFolderPreferences();
            await NavigateAsync(fixture);
        }
    }
}
