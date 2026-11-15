using System.IO;
using System.Runtime.InteropServices;
using Pathwise.Core;

namespace Pathwise.App;

internal static class WindowsQuickAccess
{
    internal const string Namespace = "shell:::{679F85CB-0220-4080-B29B-5540CC05AAB6}";
    private static readonly SemaphoreSlim Gate = new(1);

    internal static async Task<IReadOnlyList<BrowserEntry>> ReadAsync()
    {
        await Gate.WaitAsync();
        try { return await ShellActions.StaAsync(Read); }
        finally { Gate.Release(); }
    }

    internal static async Task<IReadOnlyList<BrowserEntry>> SetPinnedAsync(string path, bool pinned)
    {
        if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("Ein vollständiger Ordnerpfad ist erforderlich.");
        path = Path.GetFullPath(path);
        await Gate.WaitAsync();
        try
        {
            var before = await ShellActions.StaAsync(Read);
            if (before.Any(e => InteractionRules.SamePath(e.FullPath, path)) == pinned) return before;
            await ShellActions.StaAsync(() => { Invoke(path, pinned); return true; });
            var until = DateTime.UtcNow.AddSeconds(10);
            do
            {
                await Task.Delay(250);
                var after = await ShellActions.StaAsync(Read);
                if (after.Any(e => InteractionRules.SamePath(e.FullPath, path)) == pinned) return after;
            } while (DateTime.UtcNow < until);
            throw new IOException("Windows hat die Änderung am Schnellzugriff noch nicht bestätigt. Bitte mit F5 erneut prüfen.");
        }
        finally { Gate.Release(); }
    }

    // All automation objects remain on this STA and are released here.
    private static IReadOnlyList<BrowserEntry> Read()
    {
        object? shell = null, folder = null, items = null;
        try
        {
            shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true)!)!;
            folder = ((dynamic)shell).NameSpace(Namespace);
            if (folder == null) throw new NotSupportedException("Der Windows-Schnellzugriff ist nicht verfügbar.");
            items = ((dynamic)folder).Items();
            var result = new List<BrowserEntry>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int count = ((dynamic)items).Count;
            for (int i = 0; i < count; i++)
            {
                object? item = null;
                try
                {
                    item = ((dynamic)items).Item(i);
                    if (item == null || !(bool)((dynamic)item).IsFolder) continue;
                    object? state = ((dynamic)item).ExtendedProperty("System.Home.IsPinned");
                    if (state is not bool isPinned) throw new NotSupportedException("Windows liefert keinen eindeutigen Anheftungsstatus.");
                    if (!isPinned) continue;
                    string path = (string)((dynamic)item).Path;
                    if (!Path.IsPathFullyQualified(path)) continue; // No virtual folders in filesystem lists.
                    path = Path.GetFullPath(path);
                    if (seen.Add(path)) result.Add(new((string)((dynamic)item).Name, path, true, null, null));
                }
                finally { Release(item); }
            }
            return result;
        }
        finally { Release(items); Release(folder); Release(shell); }
    }

    private static void Invoke(string path, bool pinned)
    {
        object? shell = null, folder = null, items = null, item = null;
        try
        {
            shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true)!)!;
            if (pinned)
            {
                if (!Directory.Exists(path)) throw new DirectoryNotFoundException("Der anzuheftende Ordner ist nicht erreichbar.");
                folder = ((dynamic)shell).NameSpace(path);
                if (folder != null) item = ((dynamic)folder).Self;
            }
            else
            {
                folder = ((dynamic)shell).NameSpace(Namespace);
                if (folder != null)
                {
                    items = ((dynamic)folder).Items();
                    int count = ((dynamic)items).Count;
                    for (int i = 0; i < count; i++)
                    {
                        object candidate = ((dynamic)items).Item(i);
                        string candidatePath = (string)((dynamic)candidate).Path;
                        if (Path.IsPathFullyQualified(candidatePath) && InteractionRules.SamePath(candidatePath, path) && ((dynamic)candidate).ExtendedProperty("System.Home.IsPinned") is true)
                        {
                            item = candidate;
                            break;
                        }
                        Release(candidate);
                    }
                }
            }
            if (item == null) throw new IOException("Windows konnte den Ordner für die Schnellzugriff-Aktion nicht bereitstellen.");
            // These Windows verbs are checked by rereading System.Home.IsPinned.
            // No direct changes to registry, Jump Lists or AutomaticDestinations files.
            ((dynamic)item).InvokeVerb(pinned ? "pintohome" : "unpinfromhome");
        }
        finally { Release(item); Release(items); Release(folder); Release(shell); }
    }

    private static void Release(object? value)
    {
        if (value != null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value);
    }
}
