using System.ComponentModel;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Pathwise.App;

internal static partial class UpdateFailureLog
{
    internal const string Source = "PathWise Update";
    internal const uint EventId = 1001;
    internal const string Hint = "Details: Ereignisanzeige → Windows-Protokolle → Anwendung → PathWise Update (1001).";

    internal static bool Record(string step, Exception error, Version? target = null, string? tls = null)
    {
        // The elevated helper logs through Windows, never through a user-controlled file path.
        nint handle = RegisterEventSource(0, Source);
        if (handle == 0) return false;
        try { return ReportEvent(handle, 2, 0, EventId, 0, 1, 0, [Describe(step, error, target, tls)], 0); }
        finally { DeregisterEventSource(handle); }
    }

    internal static string Describe(string step, Exception error, Version? target = null, string? tls = null)
    {
        var report = new StringBuilder()
            .AppendLine("PathWise-Update fehlgeschlagen")
            .AppendLine($"Phase: {step}")
            .AppendLine($"Installiert: {InfoWindow.ProgramVersion}")
            .AppendLine($"Zielversion: {target?.ToString() ?? "unbekannt"}");
        if (!string.IsNullOrWhiteSpace(tls)) report.AppendLine(tls);
        for (Exception? cause = error; cause != null; cause = cause.InnerException)
        {
            string message = UrlWithDetails().Replace(cause.Message.ReplaceLineEndings(" "), "${origin}");
            if (message.Length > 1200) message = message[..1200] + "…";
            report.AppendLine($"{cause.GetType().Name} (0x{cause.HResult:X8}): {message}");
            if (cause is HttpRequestException network)
                report.AppendLine($"HTTP-Fehler: {network.HttpRequestError}; Status: {(int?)network.StatusCode}");
            if (cause is Win32Exception system)
                report.AppendLine($"Windows-Fehler: {system.NativeErrorCode}");
        }
        return report.ToString();
    }

    [GeneratedRegex(@"(?<origin>https?://[a-z0-9.-]+(?::[0-9]+)?)[/?#][^\s""'<>]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UrlWithDetails();

    [DllImport("advapi32.dll", EntryPoint = "RegisterEventSourceW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint RegisterEventSource(nint server, string source);

    [DllImport("advapi32.dll", EntryPoint = "ReportEventW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReportEvent(nint log, ushort type, ushort category, uint id, nint user, ushort count,
        uint dataSize, [In, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPWStr)] string[] strings, nint data);

    [DllImport("advapi32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeregisterEventSource(nint log);
}
