using System.Collections.Concurrent;
using System.Text.Json;

namespace Pathwise.Core;

internal enum IndexFailureKind { Permission, Locked, Network, Other }

internal sealed record IndexRetry(string Path, string? Parent, IndexFailureKind Kind, int Attempts, DateTime NextUtc);

internal sealed class IndexRetrySchedule
{
    private readonly string statePath;
    private readonly object persistence = new();
    private readonly ConcurrentDictionary<string, IndexRetry> directories = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, IndexRetry>> files = new(StringComparer.OrdinalIgnoreCase);
    private long changed, saved;

    public IndexRetrySchedule(string cachePath)
    {
        statePath = Path.Combine(cachePath, "index-retries.json");
        try
        {
            if (!File.Exists(statePath)) return;
            using var stream = File.OpenRead(statePath);
            foreach (var state in JsonSerializer.Deserialize<IndexRetry[]>(stream) ?? [])
            {
                if (state == null || string.IsNullOrEmpty(state.Path) || !Path.IsPathFullyQualified(state.Path) ||
                    (state.Parent != null && !InteractionRules.SamePath(Path.GetDirectoryName(state.Path), state.Parent)) ||
                    state.Kind is not (IndexFailureKind.Permission or IndexFailureKind.Locked or IndexFailureKind.Network) ||
                    state.Attempts is < 1 or > 16) continue;
                GetEntries(state.Parent)[state.Path] = state;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or JsonException) { }
    }

    internal static IndexFailureKind Classify(Exception error)
    {
        if (error is UnauthorizedAccessException or System.Security.SecurityException) return IndexFailureKind.Permission;
        uint code = unchecked((uint)error.HResult);
        if ((code & 0xFFFF0000) != 0x80070000) return IndexFailureKind.Other;
        return (code & 0xFFFF) switch
        {
            5 => IndexFailureKind.Permission,
            32 or 33 => IndexFailureKind.Locked,
            51 or 53 or 54 or 59 or 64 or 67 or 121 or 1201 or 1222 or 1231 or 1232 or 1236 or 2250 => IndexFailureKind.Network,
            _ => IndexFailureKind.Other
        };
    }

    internal static TimeSpan Delay(IndexFailureKind kind, int attempts)
    {
        int exponent = Math.Clamp(attempts - 1, 0, 6);
        return kind switch
        {
            IndexFailureKind.Permission => TimeSpan.FromDays(Math.Min(7, 1 << exponent)),
            IndexFailureKind.Locked => TimeSpan.FromMinutes(Math.Min(240, 5 << exponent)),
            IndexFailureKind.Network => TimeSpan.FromSeconds(30),
            _ => TimeSpan.FromMinutes(5)
        };
    }

    private ConcurrentDictionary<string, IndexRetry> GetEntries(string? parent) => parent == null
        ? directories : files.GetOrAdd(parent, _ => new(StringComparer.OrdinalIgnoreCase));

    public bool Deferred(string path, string? parent = null)
    {
        var entries = parent == null ? directories : files.GetValueOrDefault(parent);
        return entries != null && entries.TryGetValue(path, out var state) && state.NextUtc > DateTime.UtcNow;
    }

    public void Fail(string path, Exception error, string? parent = null)
    {
        var kind = Classify(error);
        if (kind == IndexFailureKind.Other) { Succeed(path, parent); return; }
        var now = DateTime.UtcNow;
        GetEntries(parent).AddOrUpdate(path,
            key => new(key, parent, kind, 1, now + Delay(kind, 1)),
            (_, previous) =>
            {
                if (previous.Kind == kind && previous.NextUtc > now) return previous;
                int attempts = previous.Kind == kind ? Math.Min(previous.Attempts + 1, 16) : 1;
                return new(path, parent, kind, attempts, now + Delay(kind, attempts));
            });
        Interlocked.Increment(ref changed);
    }

    public void Succeed(string path, string? parent = null)
    {
        var entries = parent == null ? directories : files.GetValueOrDefault(parent);
        if (entries != null && entries.TryRemove(path, out _)) Interlocked.Increment(ref changed);
    }

    public HashSet<string>? TrackListedFiles(string parent) => files.TryGetValue(parent, out var group) && !group.IsEmpty
        ? new(StringComparer.OrdinalIgnoreCase) : null;

    public void ForgetMissingFiles(string parent, HashSet<string> listed)
    {
        if (!files.TryGetValue(parent, out var entries)) return;
        foreach (var entry in entries)
            if (!listed.Contains(entry.Key) && entries.TryRemove(entry)) Interlocked.Increment(ref changed);
    }

    public IEnumerable<string> DueDirectories(DateTime utc)
    {
        foreach (var entry in directories)
            if (entry.Value.NextUtc <= utc) yield return entry.Key;
        foreach (var parent in files)
            if (parent.Value.Any(entry => entry.Value.NextUtc <= utc)) yield return parent.Key;
    }

    public IEnumerable<string> AllowScope(string path)
    {
        foreach (var entry in directories)
            if (InteractionRules.IsInsideOrSame(entry.Key, path) && directories.TryRemove(entry))
            {
                Interlocked.Increment(ref changed);
                yield return entry.Key;
            }
        foreach (var parent in files)
            if (!parent.Value.IsEmpty && InteractionRules.IsInsideOrSame(parent.Key, path))
            {
                foreach (var entry in parent.Value) Succeed(entry.Key, parent.Key);
                yield return parent.Key;
            }
    }

    public void Flush()
    {
        lock (persistence)
        {
            long version = Interlocked.Read(ref changed);
            if (version == saved) return;
            string partial = statePath + ".part";
            try
            {
                using (var stream = File.Create(partial))
                    JsonSerializer.Serialize(stream, directories.Values.Concat(files.Values.SelectMany(group => group.Values)).ToArray());
                File.Move(partial, statePath, overwrite: true);
                saved = version;
            }
            finally { File.Delete(partial); }
        }
    }

    public void Clear()
    {
        lock (persistence)
        {
            File.Delete(statePath);
            directories.Clear();
            files.Clear();
            saved = Interlocked.Increment(ref changed);
        }
    }
}
