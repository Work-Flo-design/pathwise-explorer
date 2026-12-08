using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Pathwise.Core;

namespace Pathwise.App;

internal static class PortableUpdate
{
    private const string Argument = "--apply-pathwise-update";

    internal static string ExecutableDirectory => Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

    internal static bool IsSupported => string.Equals(Environment.ProcessPath,
        Path.Combine(ExecutableDirectory, ProgramUpdates.Executable), StringComparison.OrdinalIgnoreCase)
        && ProgramUpdates.ProgramFiles.All(file => File.Exists(Path.Combine(ExecutableDirectory, file)));

    internal static string RestartArgument(bool reopenWindow, bool continueInBackground) =>
        reopenWindow ? "window" : continueInBackground ? "background" : "stop";

    internal static void Start(string job, bool restart, bool background)
    {
        if (!IsSupported) throw new IOException("Automatische Installation wird für das portable Programmpaket unterstützt.");
        string writeProbe = Path.Combine(ExecutableDirectory, ".pathwise-update-" + Guid.NewGuid().ToString("N"));
        using (new FileStream(writeProbe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
        string helper = Path.Combine(job, "helper");
        Directory.CreateDirectory(helper);
        foreach (string file in ProgramUpdates.ProgramFiles)
            File.Copy(Path.Combine(ExecutableDirectory, file), Path.Combine(helper, file), overwrite: true);

        using var parent = Process.GetCurrentProcess();
        var start = new ProcessStartInfo(Path.Combine(helper, ProgramUpdates.Executable)) { WorkingDirectory = helper };
        foreach (var item in new[]
        {
            Argument, ExecutableDirectory, parent.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            parent.StartTime.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture),
            RestartArgument(restart, background)
        })
            start.ArgumentList.Add(item);
        using var process = Process.Start(start) ?? throw new IOException("Das Update konnte nicht gestartet werden.");
    }

    internal static async Task<int?> RunAsync(string[] args)
    {
        if (args.Length == 0 || args[0] != Argument) return null;
        string helper = ExecutableDirectory;
        string? job = Path.GetDirectoryName(helper);
        string updates = Path.GetFullPath(Path.Combine(App.ProfilePath, "Updates"));
        if (args.Length != 5 || job == null || !string.Equals(Path.GetFileName(helper), "helper", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(Path.GetDirectoryName(job), updates, StringComparison.OrdinalIgnoreCase)
            || !Guid.TryParseExact(Path.GetFileName(job), "N", out _) || !Path.IsPathFullyQualified(args[1])
            || !int.TryParse(args[2], out int pid) || !long.TryParse(args[3], out long parentTicks)
            || args[4] is not ("window" or "background" or "stop"))
            return 2;

        string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[1]));
        string source = Path.Combine(job, "package");
        try
        {
            using (var parent = FindParent(pid, parentTicks))
            {
                if (parent != null)
                {
                    if (!string.Equals(parent.MainModule?.FileName, Path.Combine(target, ProgramUpdates.Executable),
                        StringComparison.OrdinalIgnoreCase)) throw new IOException("Das Ziel passt nicht zum laufenden Pathwise-Prozess.");
                    using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
                    await parent.WaitForExitAsync(timeout.Token);
                }
            }
            using (var ownership = SessionInstance.TryOwn(App.ProfilePath))
            {
                if (ownership == null) throw new IOException("Pathwise wurde bereits wieder geöffnet.");
                InstallFiles(source, target, Path.GetFileName(job));
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or OperationCanceledException)
        {
            App.SaveFailure(error);
            MessageBox.Show("Das Update konnte nicht installiert werden. " + error.Message, "Pathwise-Update",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return 1;
        }

        if (args[4] != "stop")
        {
            try
            {
                var start = new ProcessStartInfo(Path.Combine(target, ProgramUpdates.Executable)) { WorkingDirectory = target };
                if (args[4] == "background") start.ArgumentList.Add("--background");
                using var replacement = Process.Start(start);
            }
            catch (Exception error) when (error is IOException or Win32Exception)
            {
                App.SaveFailure(error);
                MessageBox.Show("Das Update wurde installiert. Pathwise konnte nicht erneut geöffnet werden. " + error.Message,
                    "Pathwise-Update", MessageBoxButton.OK, MessageBoxImage.Warning);
                return 1;
            }
        }
        return 0;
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

    internal static void InstallFiles(string source, string target, string jobId)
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
                if (hadFile) File.Replace(Stage(name), path, Backup(name));
                else File.Move(Stage(name), path);
                replaced.Add((name, hadFile));
            }
        }
        catch
        {
            for (int i = replaced.Count - 1; i >= 0; i--)
            {
                var (name, hadFile) = replaced[i];
                if (hadFile) File.Replace(Backup(name), Path.Combine(target, name), null);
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
