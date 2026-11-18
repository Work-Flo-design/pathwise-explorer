using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Threading;

namespace Pathwise.App;

// Explicit integration-test mode. A GUID confines every writable file and indexed source
// to work/session-probe-<guid>; normal user settings, roots and autostart are never used.
public partial class App
{
    private static string? ProbeId
    {
        get
        {
            string? arg = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("--session-probe=", StringComparison.Ordinal));
            return arg != null && Guid.TryParseExact(arg["--session-probe=".Length..], "N", out var id) ? id.ToString("N") : null;
        }
    }
    internal static bool IsSessionProbe => ProbeId != null;
    internal static string ProbeData => Path.Combine(ProfilePath, "data");
    private readonly DispatcherTimer probeTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private bool probeBusy;
    private int probeSearchHits = -1;
    private void StartSessionProbe()
    {
        probeTimer.Tick += async (_, _) =>
        {
            if (probeBusy || IndexHost == null || exiting) return;
            probeBusy = true;
            try
            {
                string commandFile = Path.Combine(ProfilePath, "command.txt");
                if (File.Exists(commandFile))
                {
                    string command = File.ReadAllText(commandFile);
                    File.Delete(commandFile);
                    switch (command)
                    {
                        case "close": explorer?.Close(); break;
                        case "pause": if (!IndexHost.Paused) TogglePause(); break;
                        case "resume": if (IndexHost.Paused) TogglePause(); break;
                        case "search": if (explorer?.ProbeReady == true) probeSearchHits = await explorer.SearchForProbeAsync(); break;
                        case "rebuild": probeSearchHits = -1; await Task.Run(() => IndexHost.Reset(true)); break;
                        case "foreground-only": ApplyBackgroundPolicy(false, false); break;
                        case "stop": ExitCompletely(); return;
                    }
                }
                var stats = await Task.Run(() => IndexHost.GetIndex().Statistics);
                if (exiting) return;
                var status = new
                {
                    Process = Environment.ProcessId, Windows = Windows.Count, stats.Files, stats.Paused, stats.Working,
                    BackgroundEnabled, SearchHits = probeSearchHits, WindowIndex = explorer?.ProbeIndexIdentity ?? 0, Ready = explorer?.ProbeReady == true, Index = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(IndexHost.GetIndex())
                };
                string report = Path.Combine(ProfilePath, "status.json");
                File.WriteAllText(report + ".part", JsonSerializer.Serialize(status));
                File.Move(report + ".part", report, true);
            }
            catch (IOException) { }
            finally { probeBusy = false; }
        };
        probeTimer.Start();
    }
}
