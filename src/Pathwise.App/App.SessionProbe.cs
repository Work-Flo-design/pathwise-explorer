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
    internal static void ProbeTrace(string text) { if (IsSessionProbe) File.AppendAllText(Path.Combine(ProfilePath, "trace.txt"), text + Environment.NewLine); }
    private int probeSearchHits = -1;
    private string probeTransfers = "";
    private void StartSessionProbe()
    {
        Dispatcher.ShutdownStarted += (_, _) => ProbeTrace("dispatcher shutdown started");
        Dispatcher.ShutdownFinished += (_, _) => ProbeTrace("dispatcher shutdown finished");
        AppDomain.CurrentDomain.ProcessExit += (_, _) => ProbeTrace("runtime process exit");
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
                        case "close": ProbeTrace($"close {explorers.Count}, busy={explorer?.HasRunningFileOperation}, background={BackgroundEnabled}"); explorer?.Close(); ProbeTrace($"close returned {explorers.Count}"); break;
                        case "new-window": explorer?.Primary.OpenAnotherForProbe(); break;
                        case "pause": if (!IndexHost.Paused) TogglePause(); break;
                        case "resume": if (IndexHost.Paused) TogglePause(); break;
                        case "search": if (explorer?.Primary.ProbeReady == true) probeSearchHits = await explorer.Primary.SearchForProbeAsync(); break;
                        case "transfers":
                            try
                            {
                                if (explorers.Count < 2) throw new InvalidOperationException("Two windows required.");
                                await ExplorerPane.CheckWindowTransfersAsync(explorers[0].Primary, explorers[1].Primary);
                                probeTransfers = "pass";
                            }
                            catch (Exception ex) { probeTransfers = ex.ToString(); }
                            break;
                        case "rebuild": probeSearchHits = -1; await Task.Run(() => IndexHost.Reset(true)); break;
                        case "foreground-only": ApplyBackgroundPolicy(false, false); break;
                        case "stop": ExitCompletely(); return;
                    }
                }
                if (exiting) return;
                var stats = await Task.Run(() => IndexHost.GetIndex().Statistics);
                if (exiting) return;
                var status = new
                {
                    Process = Environment.ProcessId, Windows = explorers.Count, Transfers = probeTransfers, stats.Files, stats.Paused, stats.Working,
                    BackgroundEnabled, SearchHits = probeSearchHits, WindowIndex = explorer?.Primary.ProbeIndexIdentity ?? 0, Ready = explorers.Count > 0 && explorers.All(w => w.Primary.ProbeReady), WindowIndices = explorers.Select(w => w.Primary.ProbeIndexIdentity).ToArray(), Index = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(IndexHost.GetIndex())
                };
                string report = Path.Combine(ProfilePath, "status.json");
                File.WriteAllText(report + ".part", JsonSerializer.Serialize(status));
                File.Move(report + ".part", report, true);
            }
            catch (IOException) { }
            catch (Exception ex) when (exiting && ex is ObjectDisposedException or OperationCanceledException) { }
            finally { probeBusy = false; }
        };
        probeTimer.Start();
    }
}
