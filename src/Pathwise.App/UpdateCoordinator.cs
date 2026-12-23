using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Net.Security;
using System.Text.Json;
using System.Windows.Threading;
using Pathwise.Core;

namespace Pathwise.App;

internal enum UpdateMode { Off, OnClose, Prompt }
internal enum UpdateChoice { Dismissed, Install, Skip, Later }
internal enum UpdatePhase { Idle, Checking, Found, Downloading, Ready }

internal sealed class UpdateCoordinator : IDisposable
{
#if PATHWISE_TEST_RELEASE
    internal static TimeSpan AutomaticCheckInterval { get; } = TimeSpan.FromMinutes(5);
#else
    internal static TimeSpan AutomaticCheckInterval { get; } = TimeSpan.FromHours(6);
#endif

    private readonly HttpClient http;
    private string? tlsFailure;
    private readonly CancellationTokenSource lifetime = new();
    private readonly DispatcherTimer schedule = new() { Interval = AutomaticCheckInterval };
    private readonly Action<bool> requestInstall;
    private readonly Func<Version, bool, UpdateChoice> prompt;
    private readonly Action<Version> rememberSkip;
    private readonly Version installed = Version.Parse(InfoWindow.ProgramVersion);
    private readonly string directory = Path.Combine(App.ProfilePath, "Updates");
    private ProgramRelease? release;
    private string? job;

    private UpdateMode mode;
    private Version? skippedVersion;
    private bool automaticRunning;

    internal UpdateCoordinator(SavedSettings settings, Action<bool> requestInstall,
        Func<Version, bool, UpdateChoice> prompt, Action<Version> rememberSkip)
    {
        http = new HttpClient(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (request, _, chain, errors) =>
            {
                if (errors == SslPolicyErrors.None) return true;
                string status = chain == null ? "" : string.Join(", ", chain.ChainStatus.Select(item => item.Status));
                Volatile.Write(ref tlsFailure, $"TLS ({request.RequestUri?.IdnHost}): {errors}; Zertifikatskette: {status}");
                return false;
            }
        }) { Timeout = TimeSpan.FromSeconds(30) };
        this.requestInstall = requestInstall;
        this.prompt = prompt;
        this.rememberSkip = rememberSkip;
        Version.TryParse(settings.SkippedUpdateVersion, out skippedVersion);
        schedule.Tick += async (_, _) => await RunAutomaticAsync();
    }

    internal bool Restart { get; private set; }
    internal bool Pending { get; private set; }
    internal bool PreparingInstall { get; private set; }
    internal bool StartingInstall { get; private set; }
    internal bool InstallStarted { get; private set; }
    internal UpdatePhase Phase { get; private set; }
    internal bool RequiresElevation { get; private set; }
    internal string Status { get; private set; } = "Noch nicht nach Updates gesucht.";
    internal bool Busy => StartingInstall || Phase is UpdatePhase.Checking or UpdatePhase.Downloading;
    internal event Action? Changed;

    internal void Configure(UpdateMode choice)
    {
        if (mode == choice) return;
        mode = choice;
        Pending = false;
        Restart = false;
        if (choice == UpdateMode.Off)
        {
            schedule.Stop();
            if (Phase == UpdatePhase.Ready) Set(Phase, $"Version {release?.Version} ist bereit zur Installation.");
        }
        else
        {
            schedule.Start();
            _ = RunAutomaticAsync();
        }
    }

    internal Task ManualActionAsync() => Phase switch
    {
        UpdatePhase.Found => DownloadAsync(),
        UpdatePhase.Ready => InstallManuallyAsync(),
        UpdatePhase.Idle => CheckAsync(),
        _ => Task.CompletedTask
    };

    private Task InstallManuallyAsync()
    {
        requestInstall(true);
        return Task.CompletedTask;
    }

    private async Task RunAutomaticAsync()
    {
        if (mode == UpdateMode.Off || automaticRunning || Busy || Pending || InstallStarted || lifetime.IsCancellationRequested) return;
        automaticRunning = true;
        try
        {
            var after = skippedVersion is { } skipped && skipped > installed ? skipped : installed;
            if (Phase == UpdatePhase.Idle || release is { } previous && previous.Version <= after)
                await CheckAsync(after);
            if (mode == UpdateMode.Off || release == null || Phase is not (UpdatePhase.Found or UpdatePhase.Ready)
                || lifetime.IsCancellationRequested) return;

            UpdateMode chosenMode = mode;
            var selected = release;
            var choice = UpdateChoice.Later;
            if (chosenMode == UpdateMode.Prompt)
            {
                bool needsElevation = await Task.Run(() => PortableUpdate.CanRequestElevation(PortableUpdate.ExecutableDirectory));
                if (mode != chosenMode || lifetime.IsCancellationRequested || Busy || InstallStarted || !ReferenceEquals(release, selected)) return;
                choice = prompt(selected.Version, needsElevation);
            }
            if (mode != chosenMode || lifetime.IsCancellationRequested) return;
            if (choice == UpdateChoice.Skip)
            {
                skippedVersion = release.Version;
                release = null;
                job = null;
                try
                {
                    rememberSkip(skippedVersion);
                    Set(UpdatePhase.Idle, $"Version {skippedVersion} wird übersprungen.");
                }
                catch (Exception error) when (IsUpdateError(error))
                {
                    Set(UpdatePhase.Idle, $"Version {skippedVersion} wird für diese Sitzung übersprungen. " + Describe(error));
                }
                return;
            }
            if (choice == UpdateChoice.Dismissed) return;

            if (Phase == UpdatePhase.Found)
            {
                PreparingInstall = true;
                await DownloadAsync();
                if (Phase != UpdatePhase.Ready || mode != chosenMode || lifetime.IsCancellationRequested) return;
            }
            Pending = true;
            Restart = choice == UpdateChoice.Install;
            Set(Phase, Restart ? "Update bereit. Pathwise wird neu gestartet."
                : "Update bereit. Installation beim Schliessen des letzten Fensters.");
            requestInstall(Restart);
        }
        finally
        {
            automaticRunning = false;
            if (PreparingInstall)
            {
                PreparingInstall = false;
                Changed?.Invoke();
            }
        }
    }

    private async Task CheckAsync(Version? after = null)
    {
        Volatile.Write(ref tlsFailure, null);
        Set(UpdatePhase.Checking, "GitHub-Releases werden geprüft …");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            release = await new ProgramUpdates(http).FindAsync(after ?? installed, timeout.Token);
            if (lifetime.IsCancellationRequested) return;
            Set(release == null ? UpdatePhase.Idle : UpdatePhase.Found, release == null
                ? after > installed ? $"Version {after} wird übersprungen. Keine neuere Version gefunden." : "Pathwise ist aktuell." : $"Version {release.Version} verfügbar.");
        }
        catch (Exception ex) when (IsUpdateError(ex))
        {
            if (!lifetime.IsCancellationRequested)
            {
                UpdateFailureLog.Record("Nach Updates suchen", ex, tls: Volatile.Read(ref tlsFailure));
                Set(UpdatePhase.Idle, "Updateprüfung fehlgeschlagen. " + Describe(ex));
            }
        }
    }

    private async Task DownloadAsync()
    {
        if (release == null) return;
        if (!PortableUpdate.IsSupported)
        {
            Set(UpdatePhase.Found, "Automatische Installation ist für das portable ZIP-Programmpaket verfügbar.");
            return;
        }
        Set(UpdatePhase.Downloading, $"Version {release.Version} wird heruntergeladen und geprüft …");
        Volatile.Write(ref tlsFailure, null);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        try
        {
            string taskDirectory = Path.Combine(directory, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(taskDirectory);
            var selected = release;
            bool requiresElevation = await Task.Run(async () =>
            {
                await new ProgramUpdates(http).DownloadAsync(selected, Path.Combine(taskDirectory, "release.zip"),
                    Path.Combine(taskDirectory, "package"), timeout.Token);
                return PortableUpdate.CanRequestElevation(PortableUpdate.ExecutableDirectory);
            }, timeout.Token);
            if (lifetime.IsCancellationRequested) return;
            job = taskDirectory;
            RequiresElevation = requiresElevation;
            Set(UpdatePhase.Ready, $"Version {release.Version} ist bereit zur Installation.");
        }
        catch (Exception ex) when (IsUpdateError(ex))
        {
            if (!lifetime.IsCancellationRequested)
            {
                UpdateFailureLog.Record("Updatepaket herunterladen und vorbereiten", ex, release?.Version, Volatile.Read(ref tlsFailure));
                Set(UpdatePhase.Found, "Download fehlgeschlagen. " + Describe(ex));
            }
        }
    }

    internal async Task<bool> StartInstallAsync(bool restart, bool background)
    {
        if (InstallStarted) return true;
        if (StartingInstall || Phase != UpdatePhase.Ready || job == null || release == null) return false;
        StartingInstall = true;
        try
        {
            Changed?.Invoke();
            await PortableUpdate.StartAsync(job, release.Version, restart, background, lifetime.Token);
            InstallStarted = true;
            return true;
        }
        catch (Exception ex) when (IsUpdateError(ex))
        {
            Pending = false;
            Set(UpdatePhase.Ready, "Update konnte nicht gestartet werden. " + Describe(ex));
            return false;
        }
        finally
        {
            StartingInstall = false;
            Changed?.Invoke();
        }
    }

    internal void WaitForFileOperation() =>
        Set(Phase, "Update bereit. Die laufende Dateiaktion wird zuerst abgeschlossen.");

    private void Set(UpdatePhase phase, string status)
    {
        Phase = phase;
        Status = status;
        Changed?.Invoke();
    }

    private static string Describe(Exception error) => error is OperationCanceledException
        ? "Zeitlimit erreicht." : error.Message;

    private static bool IsUpdateError(Exception error) => error is IOException or UnauthorizedAccessException
        or HttpRequestException or JsonException or OperationCanceledException or Win32Exception
        or InvalidOperationException or KeyNotFoundException or FormatException or InvalidDataException;

    public void Dispose()
    {
        schedule.Stop();
        lifetime.Cancel();
        http.Dispose();
        lifetime.Dispose();
    }
}
