namespace Pathwise.Core;

internal readonly record struct PreloadedSearchRow(string Name, FileAttributes Attributes, long? Size, DateTime? Modified, DateTime? Created);

/// <summary>Optional names and metadata for one SQLite search scope.</summary>
public sealed class SearchScopePreload : IDisposable
{
    private const long Budget = 500L * 1024 * 1024;
    private static long reserved;
    private Dictionary<string, List<PreloadedSearchRow>>? directories = new(StringComparer.OrdinalIgnoreCase);
    private readonly object referenceGate = new();
    private int references = 1;
    private bool ownerReleased;
    private long charge;

    internal SearchScopePreload(SearchIndex index, string scope, long revision)
    {
        Index = index;
        Scope = scope;
        Revision = revision;
    }

    internal SearchIndex Index { get; }
    internal string Scope { get; }
    internal long Revision { get; }
    public int DirectoryCount => directories?.Count ?? 0;

    // Reserve conservatively for strings, list growth and dictionary overhead before retaining them.
    internal bool BeginDirectory(string path, out List<PreloadedSearchRow> entries)
    {
        entries = null!;
        if (!Reserve(384L + 2L * path.Length)) return false;
        entries = [];
        return true;
    }

    internal bool Add(List<PreloadedSearchRow> entries, PreloadedSearchRow row)
    {
        if (!Reserve(256L + 2L * row.Name.Length)) return false;
        entries.Add(row);
        return true;
    }

    internal void Publish(string path, List<PreloadedSearchRow> entries) => directories!.Add(path, entries);

    private bool Reserve(long bytes)
    {
        while (true)
        {
            long used = Interlocked.Read(ref reserved);
            if (bytes > Budget - used) return false;
            if (Interlocked.CompareExchange(ref reserved, used + bytes, used) != used) continue;
            charge += bytes;
            return true;
        }
    }

    internal bool Acquire()
    {
        lock (referenceGate)
        {
            if (ownerReleased) return false;
            references++;
            return true;
        }
    }

    internal void Release()
    {
        lock (referenceGate)
        {
            if (--references != 0) return;
            directories = null;
            Interlocked.Add(ref reserved, -charge);
        }
    }

    public void Dispose()
    {
        lock (referenceGate)
        {
            if (ownerReleased) return;
            ownerReleased = true;
            Release();
        }
    }

    internal BrowserEntry[]? Find(IndexRecord record, NameQuery query, bool hidden, bool system,
        bool verified, CancellationToken token)
    {
        if (record.StoreRevision > Revision || directories == null || !directories.TryGetValue(record.Path, out var entries)) return null;
        var result = new List<BrowserEntry>();
        foreach (var entry in entries)
        {
            token.ThrowIfCancellationRequested();
            if (!FileVisibility.Includes(entry.Attributes, hidden, system) || !query.Matches(entry.Name)) continue;
            result.Add(new(entry.Name, Path.Combine(record.Path, entry.Name), (entry.Attributes & FileAttributes.Directory) != 0,
                entry.Size, entry.Modified, entry.Created, IsOffline: !verified));
        }
        return result.ToArray();
    }
}
