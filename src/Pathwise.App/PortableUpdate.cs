using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Pathwise.Core;

namespace Pathwise.App;

internal static partial class PortableUpdate
{
    private const string Argument = "--apply-pathwise-update";

    internal static string ExecutableDirectory => Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

    internal static bool IsSupported => string.Equals(Environment.ProcessPath,
        Path.Combine(ExecutableDirectory, ProgramUpdates.Executable), StringComparison.OrdinalIgnoreCase)
        && ProgramUpdates.ProgramFiles.All(file => File.Exists(Path.Combine(ExecutableDirectory, file)));

    internal static string RestartArgument(bool reopenWindow, bool continueInBackground) =>
        reopenWindow ? "window" : continueInBackground ? "background" : "stop";

    internal static async Task StartAsync(string job, Version version, bool restart, bool background, CancellationToken token)
    {
        if (!IsSupported) throw new IOException("Automatische Installation wird für das portable Programmpaket unterstützt.");
        if (IsAdministrator()) throw new IOException("Bitte PathWise für das Update mit normalen Benutzerrechten öffnen.");
        bool elevate = NeedsElevation(ExecutableDirectory);
        if (elevate) VerifyProtectedInstallation(ExecutableDirectory);
        string helper = Path.Combine(job, "helper");
        Directory.CreateDirectory(helper);
        foreach (string file in ProgramUpdates.ProgramFiles)
            File.Copy(Path.Combine(ExecutableDirectory, file), Path.Combine(helper, file), overwrite: true);

        using var parent = Process.GetCurrentProcess();
        var start = new ProcessStartInfo(Path.Combine(helper, ProgramUpdates.Executable))
        {
            WorkingDirectory = helper,
            RedirectStandardOutput = elevate
        };
        foreach (var item in new[]
        {
            Argument, ExecutableDirectory, parent.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            parent.StartTime.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture),
            RestartArgument(restart, background)
        })
            start.ArgumentList.Add(item);
        start.ArgumentList.Add(version.ToString(3));
        if (elevate) start.ArgumentList.Add("elevated");
        using var process = Process.Start(start) ?? throw new IOException("Das Update konnte nicht gestartet werden.");
        if (elevate)
        {
            string? answer = await process.StandardOutput.ReadLineAsync(token);
            if (answer != "ready") throw new IOException(answer ?? "Die Administratorfreigabe konnte nicht angefordert werden.");
        }
    }

    internal static async Task<int?> RunAsync(string[] args)
    {
        if (args.Length == 0) return null;
        if (args[0] == ElevatedArgument) return await RunElevatedAsync(args);
        if (args[0] != Argument) return null;
        if (IsAdministrator()) return 2;
        string helper = ExecutableDirectory;
        string? job = Path.GetDirectoryName(helper);
        string updates = Path.GetFullPath(Path.Combine(App.ProfilePath, "Updates"));
        if (args.Length is not (6 or 7) || job == null || !string.Equals(Path.GetFileName(helper), "helper", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(Path.GetDirectoryName(job), updates, StringComparison.OrdinalIgnoreCase)
            || !Guid.TryParseExact(Path.GetFileName(job), "N", out _) || !Path.IsPathFullyQualified(args[1])
            || !int.TryParse(args[2], out int pid) || !long.TryParse(args[3], out long parentTicks)
            || !Version.TryParse(args[5], out var version) || version.Build < 0 || version.Revision >= 0
            || version <= Version.Parse(InfoWindow.ProgramVersion) || (args.Length == 7 && args[6] != "elevated")
            || args[4] is not ("window" or "background" or "stop"))
            return 2;

        string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[1]));
        if (args.Length == 7) return await RunElevationSupervisorAsync(target, pid, parentTicks, args[4], version, job);
        string source = Path.Combine(job, "install-" + Guid.NewGuid().ToString("N"));
        try
        {
            await ProgramUpdates.ExtractVerifiedAsync(Path.Combine(job, "release.zip"), source, version, CancellationToken.None);
            await WaitForParentAsync(pid, parentTicks, target);
            using (var ownership = SessionInstance.TryOwn(App.ProfilePath))
            {
                if (ownership == null) throw new IOException("Pathwise wurde bereits wieder geöffnet.");
                InstallFiles(source, target, Path.GetFileName(job));
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or OperationCanceledException
            or InvalidDataException or System.Security.Cryptography.CryptographicException)
        {
            bool logged = UpdateFailureLog.Record("Vorbereitetes Update installieren", error, version);
            MessageBox.Show("Das Update konnte nicht installiert werden. " + error.Message +
                (logged ? "\n\n" + UpdateFailureLog.Hint : ""), "Pathwise-Update",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return 1;
        }

        return Restart(target, args[4]) ? 0 : 1;
    }

    private static bool Restart(string target, string mode)
    {
        if (mode != "stop")
        {
            try
            {
                var start = new ProcessStartInfo(Path.Combine(target, ProgramUpdates.Executable)) { WorkingDirectory = target };
                if (mode == "background") start.ArgumentList.Add("--background");
                using var replacement = Process.Start(start);
            }
            catch (Exception error) when (error is IOException or Win32Exception)
            {
                App.SaveFailure(error);
                MessageBox.Show("Pathwise konnte nach dem Updatevorgang nicht erneut geöffnet werden. " + error.Message,
                    "Pathwise-Update", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
        }
        return true;
    }

    private static async Task WaitForParentAsync(int pid, long startTicks, string target)
    {
        using var parent = FindParent(pid, startTicks);
        if (parent == null) return;
        if (!string.Equals(parent.MainModule?.FileName, Path.Combine(target, ProgramUpdates.Executable), StringComparison.OrdinalIgnoreCase))
            throw new IOException("Das Ziel passt nicht zum laufenden Pathwise-Prozess.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await parent.WaitForExitAsync(timeout.Token);
    }

    private static Process? FindParent(int pid, long startTicks)
    {
        Process process;
        try { process = Process.GetProcessById(pid); }
        catch (ArgumentException) { return null; }
        if (!process.HasExited && process.StartTime.ToUniversalTime().Ticks == startTicks) return process;
        process.Dispose();
        return null;
    }

    internal static void InstallFiles(string source, string target, string jobId, bool renameLoadedFiles = false)
    {
        if (File.GetAttributes(target).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("Der Programmordner verweist auf einen anderen Ordner.");
        var replaced = new List<(string Name, bool HadFile)>();
        var files = ProgramUpdates.ProgramFiles.Concat(new[] { "LICENSE", "THIRD_PARTY_NOTICES.md" }
            .Where(name => File.Exists(Path.Combine(source, name)))).ToArray();
        string Stage(string name) => Path.Combine(target, name + "." + jobId + ".new");
        string Backup(string name) => Path.Combine(target, name + "." + jobId + ".bak");
        try
        {
            foreach (string name in files)
            {
                string path = Path.Combine(target, name);
                if (File.Exists(path) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                    throw new IOException("Eine Programmdatei verweist auf einen anderen Speicherort.");
                File.Copy(Path.Combine(source, name), Stage(name));
            }
            foreach (string name in files)
            {
                string path = Path.Combine(target, name);
                bool hadFile = File.Exists(path);
                if (hadFile && !renameLoadedFiles)
                {
                    File.Replace(Stage(name), path, Backup(name));
                    replaced.Add((name, true));
                }
                else
                {
                    if (hadFile) File.Move(path, Backup(name));
                    replaced.Add((name, hadFile));
                    File.Move(Stage(name), path);
                }
            }
        }
        catch
        {
            for (int i = replaced.Count - 1; i >= 0; i--)
            {
                var (name, hadFile) = replaced[i];
                if (hadFile && renameLoadedFiles) File.Move(Backup(name), Path.Combine(target, name), overwrite: true);
                else if (hadFile) File.Replace(Backup(name), Path.Combine(target, name), null);
                else File.Delete(Path.Combine(target, name));
            }
            throw;
        }
        finally
        {
            foreach (string name in files)
                try { File.Delete(Stage(name)); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { App.SaveFailure(error); }
        }
        foreach (var (name, hadFile) in replaced.Where(item => item.HadFile))
            try { File.Delete(Backup(name)); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { App.SaveFailure(error); }
    }
}
