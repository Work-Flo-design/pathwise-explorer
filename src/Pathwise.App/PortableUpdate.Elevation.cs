using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Security;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text.Json;
using System.Text;
using System.Windows;
using Pathwise.Core;

namespace Pathwise.App;

internal static partial class PortableUpdate
{
    internal const string ElevatedArgument = "--apply-protected-pathwise-update";
    private const string TrustedInstaller = "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464";

    internal static bool NeedsElevation(string folder)
    {
        string probe = Path.Combine(folder, ".pathwise-update-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var file = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            return false;
        }
        catch (UnauthorizedAccessException) { return true; }
        catch (IOException error) when (IsWriteProtected(error.HResult)) { return true; }
    }

    internal static bool IsWriteProtected(int error) => (error & 0xffff) == 19;

    internal static bool CanRequestElevation(string folder)
    {
        try
        {
            if (IsAdministrator() || !NeedsElevation(folder)) return false;
            VerifyProtectedInstallation(folder);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        { return false; }
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static bool TrustedOwner(SecurityIdentifier sid) => sid.IsWellKnown(WellKnownSidType.LocalSystemSid) ||
        sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) || sid.Value == TrustedInstaller;

    private static void VerifyProtectedInstallation(string folder)
    {
        var installation = new DirectoryInfo(folder);
        string root = installation.Root.FullName;
        if (root.StartsWith(@"\\", StringComparison.Ordinal) || installation.Parent == null ||
            new DriveInfo(root).DriveType is not (DriveType.Fixed or DriveType.Removable) || !HasLocalVolumeMapping(root))
            throw new UnauthorizedAccessException("Für das Update mit Administratorfreigabe ist ein lokaler Programmordner erforderlich.");

        void Check(FileSystemInfo item, bool ancestor)
        {
            if (!item.Exists || (item.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new UnauthorizedAccessException("Die geschützte PathWise-Installation enthält einen umgeleiteten Pfad.");
            var permissions = item is DirectoryInfo directory ? (FileSystemSecurity)directory.GetAccessControl()
                : ((FileInfo)item).GetAccessControl();
            const FileSystemRights changes = FileSystemRights.WriteAttributes | FileSystemRights.WriteExtendedAttributes | FileSystemRights.Delete |
                FileSystemRights.DeleteSubdirectoriesAndFiles | FileSystemRights.ChangePermissions |
                FileSystemRights.TakeOwnership | (FileSystemRights)0x50000000;
            // Creating a sibling on a volume does not grant the ability to replace this installation.
            var writable = ancestor ? changes : changes | FileSystemRights.Write;
            if (permissions.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || !TrustedOwner(owner) ||
                permissions.GetAccessRules(true, true, typeof(SecurityIdentifier)).OfType<FileSystemAccessRule>().Any(rule =>
                    rule.AccessControlType == AccessControlType.Allow && (rule.PropagationFlags & PropagationFlags.InheritOnly) == 0 &&
                    (rule.FileSystemRights & writable) != 0 && !TrustedOwner((SecurityIdentifier)rule.IdentityReference)))
                throw new UnauthorizedAccessException("Der Programmordner, eine Programmdatei oder ein übergeordneter Pfad ist nicht gegen Änderungen durch normale Benutzer geschützt.");
        }

        for (DirectoryInfo? directory = installation; directory != null; directory = directory.Parent)
            Check(directory, ancestor: directory != installation);
        foreach (var item in installation.EnumerateFileSystemInfos())
            Check(item, ancestor: false);
    }

    internal static bool HasLocalVolumeMapping(string root)
    {
        var target = new StringBuilder(1024);
        return QueryDosDevice(Path.TrimEndingDirectorySeparator(root).TrimEnd('\\'), target, (uint)target.Capacity) != 0 &&
            target.ToString().StartsWith(@"\Device\HarddiskVolume", StringComparison.OrdinalIgnoreCase);
    }

    [DllImport("kernel32.dll", EntryPoint = "QueryDosDeviceW", CharSet = CharSet.Unicode)]
    private static extern uint QueryDosDevice(string device, StringBuilder target, uint capacity);

    private static Process StartElevated(string target, int parent, long ticks, string version)
    {
        // Resolve the protected apphost against the machine runtime. Restore the
        // user's environment before the ordinary process is restarted.
        var environment = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["PATH"] = Environment.GetEnvironmentVariable("PATH"),
            ["SSLKEYLOGFILE"] = Environment.GetEnvironmentVariable("SSLKEYLOGFILE")
        };
        foreach (string name in Environment.GetEnvironmentVariables().Keys)
            if (name.StartsWith("DOTNET", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("CORECLR", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("COR_", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("COMPLUS", StringComparison.OrdinalIgnoreCase))
                environment[name] = Environment.GetEnvironmentVariable(name);

        try
        {
            foreach (string name in environment.Keys)
                Environment.SetEnvironmentVariable(name, name == "PATH" ? Environment.SystemDirectory : null);
            var start = new ProcessStartInfo(Path.Combine(target, ProgramUpdates.Executable))
            {
                WorkingDirectory = target,
                UseShellExecute = true,
                Verb = "runas"
            };
            start.ArgumentList.Add(ElevatedArgument);
            start.ArgumentList.Add(parent.ToString(CultureInfo.InvariantCulture));
            start.ArgumentList.Add(ticks.ToString(CultureInfo.InvariantCulture));
            start.ArgumentList.Add(version);
            return Process.Start(start) ?? throw new IOException("Der Update-Helfer konnte nicht gestartet werden.");
        }
        finally
        {
            foreach (var (name, value) in environment) Environment.SetEnvironmentVariable(name, value);
        }
    }

    private static async Task<int> RunElevationSupervisorAsync(string target, int parent, long ticks, string mode, string version)
    {
        Process worker;
        try
        {
            VerifyProtectedInstallation(target);
            worker = StartElevated(target, parent, ticks, version);
        }
        catch (Win32Exception error) when (error.NativeErrorCode == 1223)
        {
            Console.WriteLine("Die Administratorfreigabe wurde abgebrochen.");
            return 1;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception)
        {
            UpdateFailureLog.Record("Start des erhöhten Installationshelfers", error,
                Version.TryParse(version, out var attempted) ? attempted : null);
            Console.WriteLine(error.Message.ReplaceLineEndings(" "));
            return 1;
        }

        using (worker)
        {
            Console.WriteLine("ready");
            Console.Out.Flush();
            // Only this normal-user process restarts PathWise after the worker exits.
            try { await worker.WaitForExitAsync(); }
            catch (Exception error) when (error is Win32Exception or InvalidOperationException)
            {
                App.SaveFailure(error);
                return 1;
            }
            return Restart(target, mode) && worker.ExitCode == 0 ? 0 : 1;
        }
    }

    private static async Task<int> RunElevatedAsync(string[] args)
    {
        if (args.Length != 4 || !IsAdministrator() || !IsSupported ||
            !int.TryParse(args[1], out int parent) || !long.TryParse(args[2], out long ticks) ||
            !Version.TryParse(args[3], out var requested) || requested.Build < 0 || requested.Revision >= 0)
            return 2;

        string target = ExecutableDirectory;
        string id = Guid.NewGuid().ToString("N");
        string stage = Path.Combine(target, ".pathwise-stage-" + id);
        bool stageCreated = false;
        string step = "Geschützten Installationsordner prüfen";
        string? tls = null;
        try
        {
            VerifyProtectedInstallation(target);
            using var installLock = new FileStream(Path.Combine(target, ".pathwise-install.lock"), FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            Directory.CreateDirectory(stage);
            stageCreated = true;
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            using var handler = new HttpClientHandler
            {
                UseProxy = false,
                ServerCertificateCustomValidationCallback = (request, certificate, chain, errors) =>
                    VerifyServerCertificate(request, certificate, chain, errors, details => Volatile.Write(ref tls, details))
            };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(45) };
            var updates = new ProgramUpdates(client);
            step = "GitHub-Release mit Administratorrechten prüfen";
            var release = await updates.FindAsync(Version.Parse(InfoWindow.ProgramVersion), timeout.Token);
            if (release?.Version != requested)
                throw new IOException("Die bestätigte Update-Version ist auf GitHub nicht mehr verfügbar. Bitte erneut nach Updates suchen.");

            string package = Path.Combine(stage, "package");
            step = "Updatepaket mit Administratorrechten herunterladen und prüfen";
            await updates.DownloadAsync(release, Path.Combine(stage, "release.zip"), package, timeout.Token);
            step = "Auf das Schliessen von PathWise warten";
            await WaitForParentAsync(parent, ticks, target);
            step = "Geprüfte Programmdateien installieren";
            VerifyProtectedInstallation(target);
            InstallFiles(package, target, id, renameLoadedFiles: true);
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or
            HttpRequestException or OperationCanceledException or JsonException or InvalidDataException)
        {
            bool logged = UpdateFailureLog.Record(step, error, requested, Volatile.Read(ref tls));
            MessageBox.Show("Das Update konnte nicht installiert werden. " + error.Message +
                (logged ? "\n\n" + UpdateFailureLog.Hint : ""), "Pathwise-Update",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return 1;
        }
        finally
        {
            if (stageCreated)
                try { Directory.Delete(stage, recursive: true); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    private static bool VerifyServerCertificate(HttpRequestMessage request, X509Certificate2? certificate,
        X509Chain? provided, SslPolicyErrors errors, Action<string> rejection)
    {
        if (request.RequestUri?.Scheme != Uri.UriSchemeHttps || certificate == null ||
            (errors & ~SslPolicyErrors.RemoteCertificateChainErrors) != 0)
        {
            rejection($"TLS ({request.RequestUri?.IdnHost}): {errors}; Zertifikat vorhanden: {certificate != null}.");
            return false;
        }
        using var chain = new X509Chain(useMachineContext: true);
        if (provided != null)
            foreach (var element in provided.ChainElements.Skip(1)) chain.ChainPolicy.ExtraStore.Add(element.Certificate);
        chain.ChainPolicy.ApplicationPolicy.Add(new System.Security.Cryptography.Oid("1.3.6.1.5.5.7.3.1"));
        bool valid = chain.Build(certificate);
        if (!valid)
            rejection($"TLS ({request.RequestUri?.IdnHost}): {errors}; Computerkette: " +
                string.Join(", ", chain.ChainStatus.Select(status => status.Status)));
        return valid;
    }
}
