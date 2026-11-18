using System.IO;
using Microsoft.Win32;

namespace Pathwise.App;

internal static class AutoStartRegistration
{
    internal const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string ValueName = "PathwiseExplorer";
    internal static string Command(string executable)
    {
        if (!Path.IsPathFullyQualified(executable) || executable.Contains('"') || !File.Exists(executable))
            throw new IOException("Der Programmpfad für den Autostart ist ungültig.");
        return "\"" + executable + "\" --background";
    }
    internal static void Set(bool enabled, string? executable = null, string keyPath = RunKey)
    {
        try
        {
            if (enabled)
            {
                using var key = Registry.CurrentUser.CreateSubKey(keyPath, true);
                key.SetValue(ValueName, Command(executable ?? Environment.ProcessPath ?? ""), RegistryValueKind.String);
            }
            else
            {
                using (var read = Registry.CurrentUser.OpenSubKey(keyPath))
                    if (read?.GetValue(ValueName) == null) return;
                using var key = Registry.CurrentUser.OpenSubKey(keyPath, true);
                key?.DeleteValue(ValueName, false);
            }
        }
        catch (System.Security.SecurityException ex) { throw new UnauthorizedAccessException("Der Windows-Autostart darf für dieses Benutzerkonto nicht geändert werden.", ex); }
    }
}
