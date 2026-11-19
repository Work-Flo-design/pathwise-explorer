using System.Globalization;
using System.Windows;
using System.IO;
using System.Windows.Threading;

namespace Pathwise.App;
public partial class App : Application
{
    internal BackgroundIndexHost? IndexHost { get; private set; }
    internal static App CurrentApp => (App)Current;
    internal static string ProfilePath => ProbeId is { } id ? Path.Combine(AppContext.BaseDirectory, "work", "session-probe-" + id)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PathwiseExplorer");
    internal bool BackgroundEnabled { get; private set; } = true;
    private SessionInstance? instance;
    private TrayIcon? tray;
    private readonly List<MainWindow> explorers = [];
    private MainWindow? explorer => explorers.LastOrDefault(w => w.IsActive) ?? explorers.LastOrDefault();
    internal SettingsWindow? SharedSettingsDialog { get; set; }
    private readonly DispatcherTimer refresh = new() { Interval = TimeSpan.FromSeconds(5) };
    private bool checking, exiting;
    private DateTime nextDiscovery = DateTime.MinValue;

    protected override async void OnStartup(StartupEventArgs e)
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
        if (e.Args.Any(a => a is "--self-test" or "--smoke-test" or "--preview"))
        {
            MainWindow = new MainWindow(); MainWindow.Show(); return;
        }
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        if (e.Args.Any(a => a.StartsWith("--session-probe=", StringComparison.Ordinal)) && !IsSessionProbe) { Shutdown(2); return; }
        try
        {
            instance = SessionInstance.TryOwn(ProfilePath);
            if (instance == null)
            {
                if (!e.Args.Contains("--background") && !await SessionInstance.ActivateAsync(ProfilePath))
                    MessageBox.Show("PathWise läuft bereits. Bitte über das Symbol neben der Uhr öffnen. Beide Starts müssen mit denselben Benutzerrechten ausgeführt werden.",
                        "PathWise Explorer", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown(); return;
            }
            instance.Listen(() => Dispatcher.BeginInvoke(OpenExplorer));
            var saved = SettingsStore.Read(Path.Combine(ProfilePath, "settings.json"));
            BackgroundEnabled = saved.BackgroundIndex;
            if (e.Args.Contains("--background") && !BackgroundEnabled) { Shutdown(); return; }
            IndexHost = new(ProfilePath, saved);
            refresh.Tick += async (_, _) => await RefreshBackgroundAsync();
            refresh.Start();
            if (IsSessionProbe) StartSessionProbe();
            else if (!e.Args.Contains("--background")) OpenExplorer();
            _ = Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                if (exiting) return;
                tray = new(ActivateExplorer, OpenSettings, TogglePause, ExitCompletely, () => IndexHost?.Paused == true, OpenExplorer);
                tray.Update(BackgroundEnabled, "PathWise Explorer – Index wird vorbereitet");
                _ = RefreshBackgroundAsync();
            }));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            SaveFailure(ex);
            MessageBox.Show("Der Hintergrundbetrieb konnte nicht gestartet werden: " + ex.Message, "PathWise Explorer", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
    internal void OpenExplorer()
    {
        if (exiting) return;
        var window = new MainWindow();
        explorers.Add(window);
        MainWindow = window;
        window.Activated += (_, _) => MainWindow = window;
        window.Closed += (_, _) =>
        {
            explorers.Remove(window);
            ProbeTrace($"closed, remaining={explorers.Count}, background={BackgroundEnabled}, exiting={exiting}");
            MainWindow = explorer!;
            if (explorers.Count == 0 && !BackgroundEnabled && !exiting) { exiting = true; Shutdown(); }
        };
        window.Show();
        window.Activate();
    }
    private void ActivateExplorer()
    {
        if (explorer == null) { OpenExplorer(); return; }
        if (explorer.WindowState == WindowState.Minimized) explorer.WindowState = WindowState.Normal;
        explorer.Activate();
    }
    internal void PublishSettings(SavedSettings saved)
    {
        foreach (var window in explorers.ToArray()) window.AcceptSharedSettings(saved);
    }
    private void OpenSettings()
    {
        if (SharedSettingsDialog != null) { SharedSettingsDialog.Activate(); return; }
        ActivateExplorer();
        explorer?.OpenSettingsFromBackground();
    }
    internal void ApplyBackgroundPolicy(bool enabled, bool autoStart)
    {
        if (!IsSessionProbe) AutoStartRegistration.Set(enabled && autoStart);
        BackgroundEnabled = enabled;
        tray?.Update(enabled, "PathWise Explorer – Hintergrundindex aktiv");
    }
    private async Task RefreshBackgroundAsync()
    {
        if (checking || IndexHost == null || exiting) return;
        checking = true;
        try
        {
            if (DateTime.UtcNow >= nextDiscovery)
            {
                nextDiscovery = DateTime.UtcNow.AddMinutes(1);
                if (IsSessionProbe) await Task.Run(() => IndexHost.AddSources([new(ProbeData)]));
                else await IndexHost.DiscoverAsync();
            }
            var stats = await Task.Run(() => IndexHost.GetIndex().Activity);
            if (exiting) return;
            tray?.Update(BackgroundEnabled, "PathWise Explorer – " + (stats.Paused ? "Index pausiert" : stats.Working ? "Index wird aktualisiert" : "Index bereit"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ObjectDisposedException)
        { if (!exiting) SaveFailure(ex); }
        finally { checking = false; }
    }
    private async void TogglePause()
    {
        if (IndexHost == null) return;
        try
        {
            bool paused = !IndexHost.Paused;
            if (explorer != null) await explorer.SetIndexPauseFromBackgroundAsync(paused);
            else
            {
                string path = Path.Combine(ProfilePath, "settings.json");
                var saved = SettingsStore.Read(path);
                SettingsStore.Write(path, saved with { IndexPaused = paused });
                await Task.Run(() => IndexHost.Configure(saved.IndexLimitMb, paused));
            }
            await RefreshBackgroundAsync();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { MessageBox.Show("Der Indexstatus konnte nicht gespeichert werden: " + ex.Message, "PathWise Explorer"); }
    }
    private void ExitCompletely()
    {
        var busy = explorers.FirstOrDefault(w => w.HasRunningFileOperation);
        if (busy != null) { busy.Activate(); return; }
        exiting = true;
        foreach (var window in explorers.ToArray()) window.Close();
        if (explorers.Count != 0) { exiting = false; return; }
        Shutdown();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        exiting = true; refresh.Stop(); probeTimer.Stop();
        ProbeTrace("exit start");
        tray?.Dispose(); ProbeTrace("tray disposed");
        IndexHost?.Dispose(); ProbeTrace("index disposed");
        instance?.Dispose(); ProbeTrace("instance disposed");
        base.OnExit(e); ProbeTrace("base exit done");
    }
    internal static string? SaveFailure(Exception error)
    {
        try
        {
            Directory.CreateDirectory(ProfilePath);
            var path = Path.Combine(ProfilePath, "startup-error.log");
            File.AppendAllText(path, $"{DateTimeOffset.Now:O}\n{error}\n\n");
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }
}
