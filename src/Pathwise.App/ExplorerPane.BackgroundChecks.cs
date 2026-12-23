using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Pathwise.App;

public partial class ExplorerPane
{
    internal void OpenAnotherForProbe() => Host.NewWindowButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
    internal bool ProbeReady => ready && !IsLoadingView && rightPath != null;
    internal int ProbeIndexIdentity => searchIndex == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(searchIndex);
    internal async Task<int> SearchForProbeAsync()
    {
        if (!App.IsSessionProbe) throw new InvalidOperationException();
        SearchInput.Text = "*.txt";
        await RunRightSearchAsync(0);
        return Contents.Items.Count;
    }
    private static void CheckDragSourceRules(Action<bool, string> check)
    {
        var cloud = new[]
        {
            new CloudSource(@"C:\Work", StorageStage.BusinessOneDrive, "business"),
            new CloudSource(@"C:\Work\Share", StorageStage.SharePoint, "site-a"),
            new CloudSource(@"C:\OtherLibrary", StorageStage.SharePoint, "site-a"),
            new CloudSource(@"C:\Personal", StorageStage.PersonalOneDrive, "personal")
        };
        var catalog = new StorageSourceCatalog(cloud, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [@"Z:\"] = @"\\server\share",
            [@"Y:\"] = @"\\server\second"
        });
        Pathwise.Core.TransferAction Resolve(string source, string destination, bool shift = false) =>
            Pathwise.Core.InteractionRules.ResolveTransfer([source], destination, false, shift, false, catalog.Identity);
        check(Resolve(@"C:\Work\Folder\a.txt", @"C:\Work\Other") == Pathwise.Core.TransferAction.Move &&
              Resolve(@"C:\Work\Folder\a.txt", @"C:\Personal\Other") == Pathwise.Core.TransferAction.Copy &&
              Resolve(@"C:\Work\Folder\a.txt", @"C:\Work\Share\Other") == Pathwise.Core.TransferAction.Copy,
            "Cloud roots on the same disk and the most specific nested cloud boundary determine the default");
        check(Resolve(@"C:\OtherLibrary\a.txt", @"C:\Work\Share\Other") == Pathwise.Core.TransferAction.Move &&
              Resolve(@"C:\Local\a.txt", @"C:\Personal\Other", shift: true) == Pathwise.Core.TransferAction.Move,
            "Libraries on the same known SharePoint site share an identity, and Shift overrides source changes");
        check(Resolve(@"Z:\Folder\a.txt", @"\\server\share\Other") == Pathwise.Core.TransferAction.Move &&
              Resolve(@"Z:\Folder\a.txt", @"Y:\Other") == Pathwise.Core.TransferAction.Copy,
            "Mapped drives and their UNC aliases share an identity but separate shares do not");
    }
    private async Task RunBackgroundChecksAsync(Action<bool, string> check)
    {
        CheckSharedSettingsMerge(check);
        CheckDragSourceRules(check);
        string id = Guid.NewGuid().ToString("N");
        string profile = Path.Combine(AppContext.BaseDirectory, "work", "session-probe-" + id);
        string data = Path.Combine(profile, "data");
        Directory.CreateDirectory(data);
        File.WriteAllText(Path.Combine(data, "initial.txt"), "own test data");
        string testKey = @"Software\PathwiseExplorer\Tests\" + id;
        Process? child = null;
        JsonElement Status()
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(profile, "status.json")));
            return doc.RootElement.Clone();
        }
        async Task<JsonElement> Until(Func<JsonElement, bool> condition, string failure)
        {
            var deadline = DateTime.UtcNow.AddSeconds(20);
            while (DateTime.UtcNow < deadline)
            {
                try { var value = Status(); if (condition(value)) return value; }
                catch (Exception ex) when (ex is IOException or JsonException) { }
                if (child is { HasExited: true })
                {
                    string log = Path.Combine(profile, "startup-error.log");
                    throw new InvalidOperationException("Testprozess vorzeitig beendet: " + child.ExitCode +
                        (File.Exists(log) ? "\n" + File.ReadAllText(log) : ""));
                }
                await Task.Delay(50);
            }
            throw new InvalidOperationException(failure);
        }
        void Command(string text) => File.WriteAllText(Path.Combine(profile, "command.txt"), text);
        try
        {
            using (var isolatedHost = new BackgroundIndexHost(Path.Combine(profile, "isolated"), new SavedSettings(IndexPaused: true)))
            {
                bool registeredOffDispatcher = false;
                IEnumerable<Pathwise.Core.SearchRoot> DiscoverFixture()
                {
                    registeredOffDispatcher = !Dispatcher.CheckAccess();
                    yield return new(data);
                }
                await isolatedHost.DiscoverAsync(() => Task.FromResult(DiscoverFixture()));
                check(registeredOffDispatcher && isolatedHost.GetIndex().Statistics.Sources?.Count == 1,
                    "Startup source registration and index initialization run off the window dispatcher");
            }
            AutoStartRegistration.Set(true, Environment.ProcessPath, testKey);
            using (var key = Registry.CurrentUser.OpenSubKey(testKey))
                check((string?)key?.GetValue(AutoStartRegistration.ValueName) == "\"" + Environment.ProcessPath + "\" --background",
                    "Autostart writes a quoted background command to the isolated test key");
            AutoStartRegistration.Set(false, keyPath: testKey);
            using (var key = Registry.CurrentUser.OpenSubKey(testKey))
                check(key?.GetValue(AutoStartRegistration.ValueName) == null, "Disabling autostart removes only the application value");
            var settings = new SettingsWindow(defaultView, defaultSort, defaultDescending, theme, false, false);
            try
            {
                check(settings.BackgroundChoice && !settings.AutoStartChoice, "Background mode defaults on while logon autostart is opt-in");
                settings.AutoStartChoiceBox.IsChecked = true;
                check(settings.AutoStartChoice, "Autostart can be enabled with background mode");
                settings.BackgroundIndexChoice.IsChecked = false;
                check(!settings.AutoStartChoice && !settings.BackgroundChoice, "Disabling background mode also disables effective autostart");
            }
            finally { settings.Close(); }
            int opened = 0, configured = 0, paused = 0, exited = 0;
            using (var tray = new TrayIcon(() => opened++, () => configured++, () => paused++, () => exited++, () => false))
            {
                tray.Update(true);
                check(tray.IsVisible, "Windows accepts the approved application icon in the notification area");
                var menu = tray.CreateMenu();
                foreach (var item in menu.Items.OfType<MenuItem>()) item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                check(opened == 1 && configured == 1 && paused == 1 && exited == 1,
                    "Tray menu wires open settings pause and complete exit separately");
                tray.Update(false);
                check(!tray.IsVisible, "Notification icon is removed when background mode ends");
            }
            child = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--session-probe=" + id)
            { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden })!;
            var first = await Until(s => s.GetProperty("Files").GetInt64() == 1 && !s.GetProperty("Working").GetBoolean(), "Headless index did not finish.");
            int indexIdentity = first.GetProperty("Index").GetInt32(), pid = child.Id;
            check(first.GetProperty("Windows").GetInt32() == 0, "Background process indexes its own fixture without creating an Explorer window");
            using (var duplicate = SessionInstance.TryOwn(profile))
                check(duplicate == null, "A second process cannot own the same user's index");
            File.WriteAllText(Path.Combine(data, "while-closed.txt"), "");
            await Until(s => s.GetProperty("Files").GetInt64() == 2, "Headless changes not detected.");
            check(true, "Background index detects new files while no Explorer window exists");
            check(await SessionInstance.ActivateAsync(profile), "User-restricted activation pipe acknowledges a window request");
            var openedStatus = await Until(s => s.GetProperty("Windows").GetInt32() == 1, "Activation did not open window.");
            check(openedStatus.GetProperty("Process").GetInt32() == pid && openedStatus.GetProperty("Index").GetInt32() == indexIdentity,
                "Opening the Explorer keeps the original process and index instance");
            Command("close");
            await Until(s => s.GetProperty("Windows").GetInt32() == 0, "Window did not close independently.");
            check(!child.HasExited, "Closing the Explorer leaves the indexing process running");
            File.WriteAllText(Path.Combine(data, "after-close.txt"), "");
            await Until(s => s.GetProperty("Files").GetInt64() == 3, "Index stopped after closing window.");
            Command("pause");
            await Until(s => s.GetProperty("Paused").GetBoolean(), "Pause did not apply.");
            File.WriteAllText(Path.Combine(data, "paused.txt"), "");
            await Task.Delay(600);
            check(Status().GetProperty("Files").GetInt64() == 3, "Pause retains pending changes without indexing them");
            Command("resume");
            await Until(s => !s.GetProperty("Paused").GetBoolean() && s.GetProperty("Files").GetInt64() == 4, "Resume lost changes.");
            check(true, "Resume processes changes collected during pause");
            using (var second = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--session-probe=" + id)
                { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden })!)
            {
                await second.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
                check(second.ExitCode == 0, "Launching a second copy forwards activation then exits");
            }
            var reopened = await Until(s => s.GetProperty("Windows").GetInt32() == 1 && s.GetProperty("Ready").GetBoolean(), "Reopen failed.");
            check(reopened.GetProperty("Index").GetInt32() == indexIdentity && reopened.GetProperty("Files").GetInt64() == 4,
                "Reopening after closing keeps the same populated index");
            Command("search");
            var queried = await Until(s => s.GetProperty("SearchHits").GetInt32() == 4, "Window did not search the shared index.");
            check(queried.GetProperty("WindowIndex").GetInt32() == indexIdentity, "A real window search borrows the exact background index instance");
            Command("rebuild");
            var rebuilt = await Until(s => s.GetProperty("Index").GetInt32() != indexIdentity && s.GetProperty("Files").GetInt64() == 4, "Shared rebuild failed.");
            check(rebuilt.GetProperty("SearchHits").GetInt32() == -1, "Shared index rebuild replaces its instance and completes for the same sources");
            Command("search");
            var afterRebuild = await Until(s => s.GetProperty("SearchHits").GetInt32() == 4, "Window retained the obsolete index after rebuilding.");
            check(afterRebuild.GetProperty("WindowIndex").GetInt32() == afterRebuild.GetProperty("Index").GetInt32(),
                "Subsequent window search automatically switches to the rebuilt shared index");
            check(await SessionInstance.ActivateAsync(profile), "A further program start requests another window");
            await Until(s => s.GetProperty("Windows").GetInt32() == 2 && s.GetProperty("Ready").GetBoolean(), "Second window did not open.");
            check(true, "Two Explorer windows remain open in the same indexing process");
            Command("new-window");
            await Until(s => s.GetProperty("Windows").GetInt32() == 3 && s.GetProperty("Ready").GetBoolean(), "New Window button failed.");
            check(true, "New Window button creates an additional independent window");
            Command("close");
            await Until(s => s.GetProperty("Windows").GetInt32() == 2, "Closing one window affected its peers.");
            check(!child.HasExited, "Closing one Explorer preserves the other windows and background process");
            Command("transfers");
            var transfers = await Until(s => s.GetProperty("Transfers").GetString() != "", "Cross-window transfer checks did not finish.");
            check(transfers.GetProperty("Transfers").GetString() == "pass", "Native file-list copy move and shortcut work between two real PathWise windows: " + transfers.GetProperty("Transfers").GetString());
            Command("foreground-only");
            await Until(s => !s.GetProperty("BackgroundEnabled").GetBoolean(), "Foreground-only setting did not apply.");
            Command("close");
            await Until(s => s.GetProperty("Windows").GetInt32() == 1, "Foreground-only mode closed more than one window.");
            check(!child.HasExited, "Foreground-only mode keeps running while another Explorer is open");
            Command("close");
            try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10)); }
            catch (TimeoutException) { throw new TimeoutException("HasExited=" + child.HasExited + "; threads=" + (child.HasExited ? 0 : child.Threads.Count) + "\n" + (File.Exists(Path.Combine(profile, "startup-error.log")) ? File.ReadAllText(Path.Combine(profile, "startup-error.log")) : "") + "\n" + File.ReadAllText(Path.Combine(profile, "trace.txt")) + "\n" + File.ReadAllText(Path.Combine(profile, "status.json"))); }
            check(child.ExitCode == 0, "With background mode disabled, closing the window exits the process");
            using (var released = SessionInstance.TryOwn(profile))
                check(released != null, "Process exit releases index ownership for the next start");
            child.Dispose(); child = null;

            // Explicit complete exit must also work with no window and with background mode enabled.
            child = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--session-probe=" + id)
                { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden })!;
            // The prior foreground-only choice is runtime-only in this fixture; window saved the previous on value.
            await Until(s => s.GetProperty("Process").GetInt32() == child.Id, "Background restart failed.");
            Command("stop");
            await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
            check(child.ExitCode == 0, "Explicit complete exit terminates a headless background process");
        }
        finally
        {
            if (child != null)
            {
                if (!child.HasExited)
                {
                    Command("stop");
                    try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5)); }
                    catch (TimeoutException) { child.Kill(); await child.WaitForExitAsync(); }
                }
                child.Dispose();
            }
            // Only this run's own GUID registry key and generated fixture are removed.
            Registry.CurrentUser.DeleteSubKeyTree(testKey, false);
            if (Directory.Exists(profile)) Directory.Delete(profile, true);
        }
    }
}
