using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Pathwise.Core;

public sealed record IndexedEntry(BrowserEntry Entry, FileAttributes Attributes, bool Traverse);
public sealed record IndexedDirectory(string Path, IndexedEntry[] Entries, int Skipped, DateTime ScannedUtc);
public sealed record SearchBatch(BrowserEntry[] Entries, int Directories, int Unavailable, bool Finished, bool Verifying);
public sealed record SearchRoot(string Path, int Priority = 0, string? SourcePath = null, string? DisplayName = null);
public enum IndexSourceState { Pending, Indexing, Ready, Updating, Stale, Unavailable, Paused }
public sealed record IndexSourceStatus(string Path, string Name, IndexSourceState State);
public sealed record IndexStatistics(long Bytes, long LimitBytes, int Directories, bool Paused, bool Working, int Unavailable, string? Error, long Files = 0, bool CountsPending = false, bool InitialComplete = false, long Processed = 0, string? CurrentPath = null, long? DiskBytes = null, IReadOnlyList<IndexSourceStatus>? Sources = null);
public sealed record IndexRecord(string Path, long Bytes, DateTime ScannedUtc, DateTime LastSearchUtc, long Searches, IndexedEntry[]? Children = null, string? Names = null, int Skipped = 0, long? Files = null, long StoreRevision = 0);

public sealed class SearchIndex : IDisposable
{
    private readonly object gate = new();
    private readonly string cachePath;
    private readonly IndexRetrySchedule retries;
    private readonly string cachePrefix;
    private readonly string? excludedPath, excludedPrefix;
    private readonly Dictionary<string, IndexRecord> records = new(StringComparer.OrdinalIgnoreCase);
    private readonly SqliteIndexStore? sqlite;
    private long storeRevision;
    private readonly HashSet<string> pendingUsage = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> validated = new(StringComparer.OrdinalIgnoreCase);
    private BoundedCache<string, IndexedDirectory> memory = NewMemory();
    private readonly ConcurrentDictionary<string, byte> changes = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> scopeRepairs = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentQueue<SearchRoot> addedRoots = new();
    private readonly Dictionary<string, SearchRoot> registeredRoots = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SourceProgress> sourceProgress = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> completedRoots = new(StringComparer.OrdinalIgnoreCase);
    private string? activeSource;
    private sealed class SourceProgress(string name, int priority)
    {
        internal string Name { get; } = name;
        internal int Priority = priority;
        internal int PendingInitial, PendingUpdates;
        internal bool Complete, HadIndex, Unavailable;
    }
    private readonly List<FileSystemWatcher> watchers = [];
    private readonly HashSet<string> monitoredRoots = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> watchAttempts = new(StringComparer.OrdinalIgnoreCase);
    private const string WatchRepair = "Änderungsüberwachung unterbrochen; betroffene Metadaten werden abgeglichen.";
    private bool IsFresh(string path, DateTime scannedUtc) => scannedUtc >= DateTime.UtcNow.AddMinutes(-2)
        || monitoredRoots.Any(root => InteractionRules.IsInsideOrSame(path, root));
    private readonly CancellationTokenSource lifetime = new();
    private readonly SemaphoreSlim searchSlots = new(2);
    private static readonly SemaphoreSlim PreloadSlot = new(1);
    private readonly Timer flushTimer;
    private long limit, bytes, manifestReserve, manifestBytes;
    private readonly Dictionary<string, int> revisions = new(StringComparer.OrdinalIgnoreCase);
    private long Revision(string path) => ((long)generation << 32) | (uint)revisions.GetValueOrDefault(path);
    private readonly Dictionary<string, long> reserves = new(StringComparer.OrdinalIgnoreCase);
    private static long Reserve(IndexRecord record) => JsonSerializer.SerializeToUtf8Bytes(record).LongLength + 128;
    private bool dirty, paused, working, disposed;
    private int generation;
    private readonly HashSet<string> unavailablePaths = new(StringComparer.OrdinalIgnoreCase);
    private string? error, cacheWriteError;
    private Task? worker;
    private bool initialComplete;
    private long processed;
    private string? currentPath;
    private bool checkpointEnabled = true;
    private const string CheckpointFile = "scan-progress.json";
    private sealed record ScanJob(string Path, bool Force, int Priority);
    private sealed record ScanCheckpoint(int Format, SearchRoot[] Roots, string[] Seen, ScanJob[] Queue,
        string[] Unavailable, long Processed, bool InitialComplete, string[]? Repairs = null, string? ExcludedPath = null);
    public event Action<string>? Changed;

    public SearchIndex(string cachePath, long limitBytes, bool useSqlite = true, string? excludedDirectory = null)
    {
        this.cachePath = Normalize(cachePath);
        cachePrefix = Path.EndsInDirectorySeparator(this.cachePath) ? this.cachePath : this.cachePath + Path.DirectorySeparatorChar;
        if (excludedDirectory != null && Path.IsPathFullyQualified(excludedDirectory))
        {
            excludedPath = Normalize(excludedDirectory);
            excludedPrefix = Path.EndsInDirectorySeparator(excludedPath) ? excludedPath : excludedPath + Path.DirectorySeparatorChar;
        }
        limit = Math.Max(1024, limitBytes);
        Directory.CreateDirectory(this.cachePath);
        retries = new(this.cachePath);
        if (useSqlite && OperatingSystem.IsWindows())
        {
            SqliteIndexStore? store = null;
            try
            {
                store = new(Path.Combine(this.cachePath, "index.sqlite3"));
                foreach (var record in store.Records())
                {
                    records.Add(record.Path, record with { StoreRevision = 0 });
                    reserves[record.Path] = Reserve(record);
                }
                sqlite = store;
            }
            catch (Exception ex) when (StorageError(ex) || ex is DllNotFoundException or EntryPointNotFoundException)
            {
                store?.Dispose(); records.Clear(); reserves.Clear();
                error = "SQLite nicht verfügbar. Der Suchcache wird im bisherigen Format geführt.";
            }
        }
        string manifest = Path.Combine(this.cachePath, "manifest.json");
        var cacheFiles = sqlite == null
            ? Directory.EnumerateFiles(this.cachePath).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var knownFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (cacheFiles.Contains(manifest))
            {
                byte[] content = File.ReadAllBytes(manifest);
                if (sqlite == null) manifestBytes = content.LongLength;
                var reader = new Utf8JsonReader(content);
                if (!reader.Read() || reader.TokenType != JsonTokenType.StartArray) throw new JsonException();
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    long start = reader.TokenStartIndex;
                    var entry = JsonSerializer.Deserialize<IndexRecord>(ref reader);
                    if (entry == null || !Path.IsPathFullyQualified(entry.Path) || entry.Bytes < 0) continue;
                    string shard = DataPath(entry.Path);
                    if (!cacheFiles.Contains(shard)) continue;
                    if (records.ContainsKey(entry.Path)) continue;
                    knownFiles.Add(shard);
                    var item = entry.Children?.All(child => IsDirectChild(child.Entry.FullPath, entry.Path)) == false
                        ? entry with { Children = null } : entry;
                    records[item.Path] = item;
                    reserves[item.Path] = reader.BytesConsumed - start + 128;
                }
                if (reader.TokenType != JsonTokenType.EndArray || reader.Read()) throw new JsonException();
            }
        }
        catch (Exception ex) when (StorageError(ex)) { error = "Indexübersicht wird neu erstellt."; }
        bytes = records.Values.Sum(record => record.Bytes);
        manifestReserve = reserves.Values.Sum();
        Evict();
        // Ignore incomplete writes and reconcile orphaned shards after an interrupted save.
        foreach (var file in cacheFiles)
        {
            string name = Path.GetFileName(file);
            if ((name.EndsWith(".part", StringComparison.Ordinal) || (name.EndsWith(".json", StringComparison.Ordinal) && name.Length == 69 && name[..64].All(Uri.IsHexDigit)))
                && !knownFiles.Contains(file))
                try { File.Delete(file); } catch (Exception ex) when (StorageError(ex)) { }
        }
        flushTimer = new(_ => Flush(), null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
        if (sqlite == null) _ = Task.Run(CountLegacyFilesAsync);
    }

    private async Task CountLegacyFilesAsync()
    {
        IndexRecord[] legacy;
        lock (gate) legacy = records.Values.Where(r => r.Files == null).ToArray();
        foreach (var record in legacy)
        {
            while (searchSlots.CurrentCount < 2 && !lifetime.IsCancellationRequested) await Task.Delay(25);
            if (lifetime.IsCancellationRequested) return;
            var cached = Cached(record.Path, false);
            if (cached == null) continue;
            lock (gate)
                if (!disposed && records.TryGetValue(record.Path, out var active) && active.ScannedUtc == record.ScannedUtc)
                {
                    var updated = active with { Files = cached.Entries.LongCount(e => !e.Entry.IsDirectory) };
                    records[record.Path] = updated;
                    long reserve = Reserve(updated);
                    manifestReserve += reserve - reserves.GetValueOrDefault(record.Path);
                    reserves[record.Path] = reserve;
                    dirty = true;
                    Evict();
                }
        }
    }

    private static BoundedCache<string, IndexedDirectory> NewMemory() => new(128, 32 * 1024 * 1024, StringComparer.OrdinalIgnoreCase);
    private string DataPath(string path) => Path.Combine(cachePath, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(path).ToUpperInvariant()))) + ".json");
    private static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    internal bool IsExcluded(string path) => path.Equals(cachePath, StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith(cachePrefix, StringComparison.OrdinalIgnoreCase) || IsDevelopmentPath(path);
    private bool IsDevelopmentPath(string path) => excludedPath != null &&
        (path.Equals(excludedPath, StringComparison.OrdinalIgnoreCase) || path.StartsWith(excludedPrefix!, StringComparison.OrdinalIgnoreCase));
    private static bool IsDirectChild(string child, string parent) =>
        Path.IsPathFullyQualified(child) && child.Equals(Path.GetFullPath(child), StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Path.GetDirectoryName(child), parent, StringComparison.OrdinalIgnoreCase);
    private static bool StorageError(Exception ex) => ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or JsonException;
    public (bool Paused, bool Working) Activity { get { lock (gate) return (paused, working); } }
    public IndexStatistics Statistics
    {
        get
        {
            IndexRecord[] snapshot; IndexStatistics state;
            lock (gate)
            {
                snapshot = excludedPath == null ? records.Values.ToArray() : records.Values.Where(record => !IsDevelopmentPath(record.Path)).ToArray();
                state = new(bytes + manifestBytes, limit, 0, paused, working, unavailablePaths.Count, cacheWriteError ?? error,
                    InitialComplete: initialComplete, Processed: processed, CurrentPath: currentPath, Sources: SourceStatuses());
            }
            var folders = snapshot.Select(r => r.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var record in snapshot)
                foreach (var child in record.Children ?? [])
                    if (child.Entry.IsDirectory && !IsDevelopmentPath(child.Entry.FullPath)) folders.Add(child.Entry.FullPath);
            return state with
            {
                Directories = folders.Count, Files = snapshot.Sum(r => r.Files ?? 0), CountsPending = snapshot.Any(r => r.Files == null),
                DiskBytes = sqlite?.FileBytes
            };
        }
    }
    public IndexedDirectory? CachedDirectory(string path) => Cached(Normalize(path), false);
    public void Configure(long limitBytes, bool pause)
    {
        lock (gate) { limit = Math.Max(1024, limitBytes); paused = pause; Evict(); dirty = true; }
    }
    private void Evict()
    {
        if (bytes + manifestReserve <= limit) return;
        var now = DateTime.UtcNow;
        foreach (var item in records.Values.OrderBy(r => r.Searches == 0 ? double.MinValue :
            Math.Log2(r.Searches + 1) - (now - r.LastSearchUtc).TotalDays / 7).ThenBy(r => r.ScannedUtc).ToArray())
        {
            try { DeleteStored(item.Path); }
            catch (Exception ex) when (StorageError(ex)) { error = "Ein Cacheeintrag konnte nicht entfernt werden."; continue; }
            records.Remove(item.Path);
            memory.Remove(item.Path);
            manifestReserve -= reserves.GetValueOrDefault(item.Path);
            reserves.Remove(item.Path);
            validated.Remove(item.Path);
            bytes -= item.Bytes;
            dirty = true;
            if (bytes + manifestReserve <= limit) break;
        }

    }
    private void RemoveRecord(IndexRecord record)
    {
        try { DeleteStored(record.Path); }
        catch (Exception ex) when (StorageError(ex)) { error = "Ein veralteter Cacheeintrag konnte nicht entfernt werden."; return; }
        records.Remove(record.Path); memory.Remove(record.Path); validated.Remove(record.Path);
        bytes -= record.Bytes; manifestReserve -= reserves.GetValueOrDefault(record.Path); reserves.Remove(record.Path);
        dirty = true;
    }
    private void DeleteStored(string path)
    {
        if (sqlite == null) File.Delete(DataPath(path));
        else sqlite.Delete(path);
        pendingUsage.Remove(path);
    }

    private readonly object flushGate = new();
    public void Flush()
    {
        try { retries.Flush(); }
        catch (Exception ex) when (StorageError(ex)) { lock (gate) if (!disposed) error = "Wiederholungsfristen konnten nicht gespeichert werden."; }
        if (sqlite != null)
        {
            lock (flushGate)
            {
                string[] pending;
                lock (gate) pending = pendingUsage.ToArray();
                foreach (var group in pending.Chunk(256))
                {
                    lock (gate)
                    {
                        if (disposed) return;
                        try
                        {
                            sqlite.PersistUsage(group.Where(pendingUsage.Contains).Select(path => records[path]).ToArray());
                            pendingUsage.ExceptWith(group);
                        }
                        catch (IOException) { error = "Indexnutzung konnte nicht gespeichert werden."; break; }
                    }
                }
                lock (gate)
                    if (!disposed)
                        try { sqlite.Reclaim(); }
                        catch (IOException) { error = "Indexspeicher konnte nicht freigegeben werden."; }
            }
            return;
        }
        lock (flushGate)
        {
            IndexRecord[] snapshot;
            lock (gate)
            {
                if (!dirty || disposed) return;
                snapshot = records.Values.ToArray();
                dirty = false;
            }
            string temporary = Path.Combine(cachePath, "manifest.part");
            try
            {
                using (var stream = File.Create(temporary)) JsonSerializer.Serialize(stream, snapshot);
                File.Move(temporary, Path.Combine(cachePath, "manifest.json"), true);
                long size = new FileInfo(Path.Combine(cachePath, "manifest.json")).Length;
                lock (gate) manifestBytes = size;
            }
            catch (Exception ex) when (StorageError(ex))
            { lock (gate) { dirty = true; error = "Indexübersicht konnte nicht gespeichert werden."; } }
        }
    }
    private void MarkSearched(IndexRecord record)
    {
        records[record.Path] = record with { LastSearchUtc = DateTime.UtcNow, Searches = record.Searches + 1 };
        if (sqlite == null) dirty = true;
        else pendingUsage.Add(record.Path);
    }

    private IndexedDirectory? Cached(string path, bool searched, SqliteConnection? reader = null, CancellationToken token = default)
    {
        if (IsExcluded(path)) return null;
        IndexRecord record;
        lock (gate)
        {
            if (!records.TryGetValue(path, out record!)) return null;
            if (searched) MarkSearched(record);
            if (memory.TryGet(path, out var saved)) return saved;
        }
        try
        {
            IndexedDirectory? value;
            if (sqlite != null)
            {
                using var ownedReader = reader == null ? sqlite.OpenReader() : null;
                value = SqliteIndexStore.Read(reader ?? ownedReader!, record, null, token);
            }
            else
            {
                using var input = new FileStream(DataPath(path), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                value = JsonSerializer.Deserialize<IndexedDirectory>(input);
            }
            if (value == null || value.Entries == null || !InteractionRules.SamePath(value.Path, path)
                || value.Entries.Any(e => !IsDirectChild(e.Entry.FullPath, path))) return null;
            lock (gate)
                if (records.TryGetValue(path, out var current) && current.ScannedUtc == record.ScannedUtc)
                    memory.Set(path, value, Math.Max(1, value.Entries.LongLength * 512 + 1024));
            return value;
        }
        catch (Exception ex) when (StorageError(ex)) { return null; }
    }
    private void Save(IndexedDirectory value, bool searched, long expectedGeneration)
    {
        string? temporary = sqlite == null ? Path.Combine(cachePath, Guid.NewGuid().ToString("N") + ".part") : null;
        try
        {
            string[]? payloads = null;
            long size;
            if (temporary != null)
            {
                using (var stream = File.Create(temporary)) JsonSerializer.Serialize(stream, value);
                size = new FileInfo(temporary).Length;
            }
            else
            {
                payloads = value.Entries.Select(entry => JsonSerializer.Serialize(entry)).ToArray();
                size = SqliteIndexStore.Estimate(value, payloads);
            }
            var metadata = new IndexRecord(value.Path, size, value.ScannedUtc, DateTime.MinValue, 0,
                value.Entries.Where(e => e.Entry.IsDirectory).ToArray(),
                value.Entries.All(e => e.Entry.Name.All(c => c <= 127)) ? NameQuery.SummarizeNames(value.Entries.Select(e => e.Entry.Name)) : null,
                value.Skipped, value.Entries.LongCount(e => !e.Entry.IsDirectory));
            long reserve = Reserve(metadata);
            lock (gate)
            {
                if (disposed || Revision(value.Path) != expectedGeneration) return;
                if (size > limit) { validated.Remove(value.Path); return; } // A huge directory is still searched directly.
                records.TryGetValue(value.Path, out var previous);
                if (previous != null && previous.ScannedUtc > value.ScannedUtc) return;
                var updated = metadata with
                {
                    LastSearchUtc = searched ? DateTime.UtcNow : previous?.LastSearchUtc ?? DateTime.MinValue,
                    Searches = (previous?.Searches ?? 0) + (searched ? 1 : 0)
                };
                if (sqlite != null)
                {
                    updated = updated with { StoreRevision = ++storeRevision };
                    sqlite.Save(updated, value, payloads!);
                    pendingUsage.Remove(value.Path);
                }
                else
                {
                    string target = DataPath(value.Path);
                    if (File.Exists(target)) File.Replace(temporary!, target, null);
                    else File.Move(temporary!, target);
                }
                cacheWriteError = null;
                // Drop cached descendants of children removed or renamed at this parent.
                var childPaths = metadata.Children!.Select(child => child.Entry.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var oldChild in previous?.Children ?? [])
                    if (!childPaths.Contains(oldChild.Entry.FullPath))
                        foreach (var stale in records.Values.Where(r => InteractionRules.IsInsideOrSame(r.Path, oldChild.Entry.FullPath)).ToArray())
                            RemoveRecord(stale);
                records[value.Path] = updated;
                bytes += size - (previous?.Bytes ?? 0);
                manifestReserve += reserve - reserves.GetValueOrDefault(value.Path);
                reserves[value.Path] = reserve;
                validated.Add(value.Path);
                dirty = true;
                memory.Set(value.Path, value, Math.Max(1, value.Entries.LongLength * 512 + 1024));
                Evict();
            }
        }
        catch (Exception ex) when (StorageError(ex)) { lock (gate) cacheWriteError = $"Indexdatei konnte nicht gespeichert werden ({ex.GetType().Name}, 0x{ex.HResult:X8})."; }
        finally { if (temporary != null) try { File.Delete(temporary); } catch (Exception ex) when (StorageError(ex)) { } }
    }
    private IndexedDirectory Read(string path, CancellationToken token)
    {
        var entries = new List<IndexedEntry>();
        int skipped = 0;
        var listedFiles = retries.TrackListedFiles(path);
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.ReparsePoint) != 0 && !FolderFilePresence.IsCloudDirectory(path))
            return new(path, [], 1, DateTime.UtcNow);
        var options = new EnumerationOptions { IgnoreInaccessible = false, AttributesToSkip = 0, RecurseSubdirectories = false };
        foreach (var info in new DirectoryInfo(path).EnumerateFileSystemInfos("*", options))
        {
            token.ThrowIfCancellationRequested();
            string itemPath = info.FullName;
            if (IsExcluded(itemPath)) continue;
            listedFiles?.Add(itemPath);
            if (retries.Deferred(itemPath, path)) { skipped++; continue; }
            try
            {
                var a = info.Attributes;
                bool directory = (a & FileAttributes.Directory) != 0;
                var entry = new BrowserEntry(info.Name, info.FullName, directory, directory ? null : ((FileInfo)info).Length, info.LastWriteTime, info.CreationTime);
                // Reparse metadata only; never open file contents or follow junctions.
                bool traverse = directory && ((a & FileAttributes.ReparsePoint) == 0 || FolderFilePresence.IsCloudDirectory(info.FullName));
                entries.Add(new(entry, a, traverse));
                retries.Succeed(itemPath, path);
            }
            catch (Exception ex) when (StorageError(ex)) { retries.Fail(itemPath, ex, path); skipped++; }
        }
        token.ThrowIfCancellationRequested();
        if (listedFiles != null) retries.ForgetMissingFiles(path, listedFiles);
        return new(path, entries.ToArray(), skipped, DateTime.UtcNow);
    }
    public async Task SearchAsync(string scope, string text, bool hidden, bool system, Action<SearchBatch> publish, CancellationToken token = default)
    {
        await searchSlots.WaitAsync(token);
        try { await Task.Run(() => Search(scope, text, hidden, system, publish, token), token); }
        finally { searchSlots.Release(); }
    }

    public async Task<SearchScopePreload?> PreloadScopeAsync(string scope, CancellationToken token = default)
    {
        if (sqlite == null) return null;
        scope = Normalize(scope);
        if (IsExcluded(scope)) return null;
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, lifetime.Token);
        var cancellation = linked.Token;
        await PreloadSlot.WaitAsync(cancellation);
        try
        {
            return await Task.Run(() =>
            {
                long revision;
                lock (gate)
                {
                    if (disposed) return null;
                    revision = storeRevision;
                }
                var preload = new SearchScopePreload(this, scope, revision);
                bool keep = false;
                try
                {
                    cancellation.ThrowIfCancellationRequested();
                    using var reader = sqlite.OpenReader();
                    SqliteIndexStore.FillPreload(reader, preload, cancellation);
                    cancellation.ThrowIfCancellationRequested();
                    keep = preload.DirectoryCount != 0;
                    return keep ? preload : null;
                }
                catch (Exception ex) when (StorageError(ex)) { return null; }
                finally { if (!keep) preload.Dispose(); }
            }, cancellation);
        }
        finally { PreloadSlot.Release(); }
    }

    // Saved directories can be queried without reopening their original locations.
    public async Task SearchIndexedAsync(string scope, string text, bool hidden, bool system, Action<SearchBatch> publish,
        CancellationToken token = default, SearchScopePreload? preload = null)
    {
        var ready = preload != null && ReferenceEquals(this, preload.Index) &&
            StringComparer.OrdinalIgnoreCase.Equals(Normalize(scope), preload.Scope) && preload.Acquire() ? preload : null;
        try
        {
            await searchSlots.WaitAsync(token);
            try { await Task.Run(() => Search(scope, text, hidden, system, publish, token, true, ready), token); }
            finally { searchSlots.Release(); }
        }
        finally { ready?.Release(); }
    }
    private void Search(string scope, string text, bool hidden, bool system, Action<SearchBatch> publish, CancellationToken token,
        bool preferCache = false, SearchScopePreload? preload = null)
    {
        var query = new NameQuery(text);
        SqliteConnection? OpenReader()
        {
            try { return sqlite?.OpenReader(); }
            catch (IOException) { return null; }
        }
        using var reader = OpenReader();
        long candidateRevision;
        lock (gate) candidateRevision = storeRevision;
        Dictionary<string, List<IndexedEntry>>? candidates = null;
        if (preload == null && preferCache && reader != null && query.StorageLiteral is { Length: >= 3 } candidateLiteral)
        {
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
            budget.CancelAfter(TimeSpan.FromMilliseconds(75));
            try { candidates = sqlite!.FindMatches(reader, Normalize(scope), candidateLiteral, budget.Token); }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
            catch (Exception ex) when (StorageError(ex)) { }
        }
        var pending = new Stack<string>();
        pending.Push(Normalize(scope));
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var matches = new Dictionary<string, BrowserEntry[]>(StringComparer.OrdinalIgnoreCase);
        int scanned = 0, missing = 0;
        var timer = Stopwatch.StartNew();
        long matchVersion = 0, publishedVersion = -1;
        BrowserEntry[] published = [];
        bool firstResultsPublished = false;
        void Emit(bool finished, bool verifying)
        {
            token.ThrowIfCancellationRequested();
            if (publishedVersion != matchVersion)
            {
                var items = new List<BrowserEntry>();
                foreach (var group in matches.Values) { token.ThrowIfCancellationRequested(); items.AddRange(group); }
                published = items.ToArray();
                publishedVersion = matchVersion;
            }
            firstResultsPublished |= published.Length > 0;
            publish(new(published, scanned, missing, finished, verifying));
            timer.Restart();
        }
        void PublishProgress(bool verifying = false)
        {
            if (timer.ElapsedMilliseconds >= 500 || (!firstResultsPublished && matches.Count > 0))
                Emit(false, verifying);
        }
        void Collect(IndexedDirectory value, bool offline, bool checkPaths = false)
        {
            var found = new List<BrowserEntry>();
            foreach (var item in value.Entries)
            {
                token.ThrowIfCancellationRequested();
                if (!IsDevelopmentPath(item.Entry.FullPath) && FileVisibility.Includes(item.Attributes, hidden, system) && query.Matches(item.Entry.Name) &&
                    (!checkPaths || IsDirectChild(item.Entry.FullPath, value.Path)))
                    found.Add(item.Entry.IsOffline == offline ? item.Entry : item.Entry with { IsOffline = offline });
            }
            SetMatches(value.Path, found.ToArray());
        }
        void SetMatches(string path, BrowserEntry[] next)
        {
            if (next.Length == 0)
            {
                if (matches.Remove(path)) matchVersion++;
            }
            else if (!matches.TryGetValue(path, out var previous) || !previous.SequenceEqual(next))
            {
                matches[path] = next;
                matchVersion++;
            }
        }
        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            string path = pending.Pop();
            if (!seen.Add(path) || IsExcluded(path)) continue;
            IndexRecord? hint;
            lock (gate)
            {
                hint = preferCache && revisions.GetValueOrDefault(path) == 0 ? records.GetValueOrDefault(path)
                    : validated.Contains(path) ? records.GetValueOrDefault(path) : null;
                if (!preferCache && hint != null && !IsFresh(path, hint.ScannedUtc)) hint = null;
            }
            if (hint?.Children != null && !query.CouldMatch(hint.Names))
            {
                lock (gate)
                {
                    if (records.TryGetValue(path, out var current))
                        MarkSearched(current);
                }
                scanned++; missing += hint.Skipped;
                foreach (var child in hint.Children)
                    if (child.Traverse && FileVisibility.Includes(child.Attributes, hidden, system)) pending.Push(child.Entry.FullPath);
                PublishProgress();
                continue;
            }
            if (preferCache && hint?.Children != null && (preload != null || reader != null && query.StorageLiteral != null))
            {
                IndexedDirectory? selected = null;
                BrowserEntry[]? prepared = null;
                bool indexed, verified;
                lock (gate)
                {
                    indexed = records.TryGetValue(path, out var live) && live.ScannedUtc == hint.ScannedUtc
                        && revisions.GetValueOrDefault(path) == 0;
                    verified = validated.Contains(path);
                }
                if (indexed)
                    try
                    {
                        prepared = preload?.Find(hint, query, hidden, system, verified, token);
                        if (prepared == null && reader != null && query.StorageLiteral is { } literal)
                            selected = candidates != null && hint.StoreRevision <= candidateRevision
                                ? new(hint.Path, candidates.GetValueOrDefault(path)?.ToArray() ?? [], hint.Skipped, hint.ScannedUtc)
                                : SqliteIndexStore.Read(reader, hint, literal, token);
                    }
                    catch (Exception ex) when (StorageError(ex)) { }
                if (selected != null || prepared != null)
                {
                    lock (gate)
                        if (!records.TryGetValue(path, out var latest) || latest.StoreRevision != hint.StoreRevision || revisions.GetValueOrDefault(path) != 0)
                            { selected = null; prepared = null; }
                        else MarkSearched(latest);
                }
                if (selected != null || prepared != null)
                {
                    if (prepared != null)
                        SetMatches(path, excludedPath == null ? prepared : prepared.Where(item => !IsDevelopmentPath(item.FullPath)).ToArray());
                    else Collect(selected!, !verified, checkPaths: true);
                    scanned++; missing += hint.Skipped;
                    foreach (var child in hint.Children)
                        if (child.Traverse && FileVisibility.Includes(child.Attributes, hidden, system)) pending.Push(child.Entry.FullPath);
                    PublishProgress();
                    continue;
                }
            }
            var snapshot = Cached(path, true, reader, token);
            bool fresh; long revision;
            lock (gate)
            {
                fresh = snapshot != null && (preferCache && revisions.GetValueOrDefault(path) == 0 || validated.Contains(path) && IsFresh(path, snapshot.ScannedUtc));
                revision = Revision(path);
            }
            if (snapshot != null && !fresh)
            {
                Collect(snapshot, true);
                if (scanned == 0) Emit(false, true);
                else PublishProgress(verifying: true);
            }
            bool offline = false;
            if (!fresh)
            {
                if (retries.Deferred(path)) { missing++; offline = true; }
                else
                {
                    try
                    {
                        snapshot = Read(path, token);
                        retries.Succeed(path);
                        lock (gate) unavailablePaths.Remove(path);
                        Save(snapshot, true, revision);
                    }
                    catch (Exception ex) when (StorageError(ex))
                    {
                        retries.Fail(path, ex);
                        missing++; offline = true;
                        lock (gate) unavailablePaths.Add(path);
                    }
                }
            }
            scanned++;
            if (snapshot != null)
            {
                bool uncheckedCache; lock (gate) uncheckedCache = preferCache && !validated.Contains(path);
                Collect(snapshot, offline || uncheckedCache);
                missing += snapshot.Skipped;
                foreach (var child in snapshot.Entries)
                    if (child.Traverse && FileVisibility.Includes(child.Attributes, hidden, system)) pending.Push(child.Entry.FullPath);
            }
            PublishProgress();
        }
        Emit(true, false);
    }
    public void Invalidate(string path)
    {
        path = Normalize(path);
        if (IsExcluded(path)) return;
        lock (gate) { validated.Remove(path); revisions[path] = revisions.GetValueOrDefault(path) + 1; }
        changes.TryAdd(path, 0);
        Changed?.Invoke(path);
    }
    public void InvalidateScope(string path, bool retryImmediately = false)
    {
        lock (gate)
        {
            validated.RemoveWhere(p => InteractionRules.IsInsideOrSame(p, path));
            foreach (var key in records.Keys)
                if (InteractionRules.IsInsideOrSame(key, path)) revisions[key] = revisions.GetValueOrDefault(key) + 1;
            generation++;
        }
        if (retryImmediately)
            foreach (string directory in retries.AllowScope(path)) changes.TryAdd(directory, 0);
    }
    public void RequestScopeRefresh(string path)
    {
        path = Normalize(path);
        if (IsExcluded(path)) return;
        scopeRepairs.TryAdd(path, 0);
        lock (gate) error = WatchRepair;
        Changed?.Invoke(path);
    }
    public void Clear()
    {
        lock (gate)
        {
            retries.Clear();
            File.Delete(Path.Combine(cachePath, CheckpointFile));
            generation++;
            error = cacheWriteError = null;
            initialComplete = false; processed = 0; currentPath = null; activeSource = null;
            completedRoots.Clear();
            changes.Clear(); scopeRepairs.Clear();
            checkpointEnabled = false;
            foreach (var source in sourceProgress.Values) { source.Complete = source.HadIndex = source.Unavailable = false; }
            try { File.Delete(Path.Combine(cachePath, "completed-roots.json")); } catch (Exception ex) when (StorageError(ex)) { }
            bool clearedDatabase = sqlite == null;
            if (sqlite != null)
                try { sqlite.Clear(); clearedDatabase = true; }
                catch (IOException) { error = "Cache konnte nicht vollständig gelöscht werden."; }
            foreach (var record in records.Values.ToArray())
            {
                try
                {
                    if (sqlite == null) File.Delete(DataPath(record.Path));
                    else if (!clearedDatabase) continue;
                    pendingUsage.Remove(record.Path);
                    records.Remove(record.Path); reserves.Remove(record.Path); bytes -= record.Bytes;
                }
                catch (Exception ex) when (StorageError(ex)) { error = "Cache konnte nicht vollständig gelöscht werden."; }
            }
            validated.Clear(); revisions.Clear(); memory = NewMemory();
            manifestReserve = reserves.Values.Sum(); dirty = true;
        }
        Flush();
    }
    private IReadOnlyList<IndexSourceStatus> SourceStatuses() => sourceProgress
        .OrderBy(pair => pair.Value.Priority).ThenBy(pair => pair.Value.Name, StringComparer.CurrentCultureIgnoreCase)
        .Select(pair =>
        {
            var source = pair.Value;
            bool isActive = StringComparer.OrdinalIgnoreCase.Equals(activeSource, pair.Key) && source.PendingInitial + source.PendingUpdates > 0;
            var state = paused && (!source.Complete || source.PendingUpdates > 0 || isActive) ? IndexSourceState.Paused
                : isActive ? (source.HadIndex ? IndexSourceState.Updating : IndexSourceState.Indexing)
                : source.Unavailable ? (source.HadIndex ? IndexSourceState.Stale : IndexSourceState.Unavailable)
                : !source.Complete ? IndexSourceState.Pending
                : source.PendingUpdates > 0 ? IndexSourceState.Stale : IndexSourceState.Ready;
            return new IndexSourceStatus(pair.Key, source.Name, state);
        }).ToArray();

    private void RegisterRoot(SearchRoot root)
    {
        registeredRoots.Add(root.Path, root);
        string sourcePath = root.SourcePath!;
        if (!sourceProgress.TryGetValue(sourcePath, out var source))
            sourceProgress.Add(sourcePath, source = new(root.DisplayName ?? sourcePath, root.Priority));
        source.Priority = Math.Min(source.Priority, root.Priority);
        source.HadIndex |= completedRoots.Contains(root.Path);
        if (retries.Deferred(root.Path))
        {
            unavailablePaths.Add(root.Path);
            if (StringComparer.OrdinalIgnoreCase.Equals(root.Path, sourcePath)) source.Unavailable = true;
        }
        source.Complete = source.HadIndex && registeredRoots.Values
            .Where(item => StringComparer.OrdinalIgnoreCase.Equals(sourcePath, item.SourcePath))
            .All(item => completedRoots.Contains(item.Path));
    }

    private void SaveCompletedSources()
    {
        try
        {
            string temporary = Path.Combine(cachePath, "completed-roots.part");
            File.WriteAllText(temporary, JsonSerializer.Serialize(completedRoots.Order(StringComparer.OrdinalIgnoreCase)));
            File.Move(temporary, Path.Combine(cachePath, "completed-roots.json"), overwrite: true);
        }
        catch (Exception ex) when (StorageError(ex)) { error = "Abschlussstatus konnte nicht gespeichert werden."; }
    }

    private static bool SameScanRoot(SearchRoot root, SearchRoot saved) =>
        root.Priority == saved.Priority && StringComparer.OrdinalIgnoreCase.Equals(root.Path, saved.Path) &&
        StringComparer.OrdinalIgnoreCase.Equals(root.SourcePath, saved.SourcePath);

    private ScanCheckpoint? LoadCheckpoint(SearchRoot[] roots)
    {
        try
        {
            string path = Path.Combine(cachePath, CheckpointFile);
            if (!File.Exists(path)) return null;
            using var input = File.OpenRead(path);
            var checkpoint = JsonSerializer.Deserialize<ScanCheckpoint>(input);
            if (checkpoint is not { Format: 1, Processed: > 0, Roots: not null, Seen: not null, Queue: not null, Unavailable: not null }) return null;
            return roots.Any(root => checkpoint.Roots.Any(saved => saved != null && SameScanRoot(root, saved))) ? checkpoint : null;
        }
        catch (Exception ex) when (StorageError(ex)) { return null; }
    }

    private void SaveCheckpoint(ScanCheckpoint checkpoint)
    {
        string temp = Path.Combine(cachePath, Guid.NewGuid().ToString("N") + ".part");
        try
        {
            using (var output = File.Create(temp)) JsonSerializer.Serialize(output, checkpoint);
            lock (gate)
                if (checkpointEnabled && !disposed)
                    File.Move(temp, Path.Combine(cachePath, CheckpointFile), overwrite: true);
        }
        catch (Exception ex) when (StorageError(ex))
        {
            lock (gate) if (checkpointEnabled && !disposed) error = "Scanfortschritt konnte nicht gespeichert werden.";
        }
        finally { try { File.Delete(temp); } catch (Exception ex) when (StorageError(ex)) { } }
    }

    public void Start(IEnumerable<SearchRoot> sources, bool pause = false)
    {
        var roots = sources.Where(r => Path.IsPathFullyQualified(r.Path)).Select(r => r with { Path = Normalize(r.Path) }).Where(r => !IsExcluded(r.Path))
            .Select(r => r with { SourcePath = Path.IsPathFullyQualified(r.SourcePath ?? "") ? Normalize(r.SourcePath!) : r.Path })
            .OrderBy(r => r.Priority).DistinctBy(r => r.Path, StringComparer.OrdinalIgnoreCase).ToArray();
        ScanCheckpoint? resume;
        lock (gate)
        {
            if (disposed) return;
            if (worker != null)
            {
                foreach (var root in roots)
                    if (!registeredRoots.ContainsKey(root.Path)) { RegisterRoot(root); addedRoots.Enqueue(root); initialComplete = false; }
                _ = Task.Run(() => WatchRoots(roots));
                return;
            }
            paused = pause; working = true;
            try
            {
                string state = Path.Combine(cachePath, "completed-roots.json");
                if (File.Exists(state)) completedRoots.UnionWith(JsonSerializer.Deserialize<string[]>(File.ReadAllText(state)) ?? []);
                initialComplete = roots.All(root => completedRoots.Contains(root.Path));
            }
            catch (Exception ex) when (StorageError(ex)) { initialComplete = false; }
            foreach (var root in roots) RegisterRoot(root);
            resume = checkpointEnabled && records.Count > 0 ? LoadCheckpoint(roots) : null;
            if (resume != null)
            {
                initialComplete |= resume.InitialComplete && roots.All(root =>
                    resume.Roots.Any(saved => saved != null && SameScanRoot(root, saved)));
                processed = resume.Processed;
                unavailablePaths.UnionWith(resume.Unavailable.Where(path => path != null && Path.IsPathFullyQualified(path)
                    && roots.Any(root => InteractionRules.IsInsideOrSame(path, root.Path))));
                foreach (string path in unavailablePaths)
                    if (sourceProgress.TryGetValue(path, out var source)) source.Unavailable = true;
            }
        }
        _ = Task.Run(() => WatchRoots(roots));
        worker = Task.Run(async () =>
        {
            var firstQueue = new PriorityQueue<(string Path, bool Force, string? Source), int>();
            var updates = new PriorityQueue<(string Path, bool Force, string? Source), int>();
            var queuedFirst = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var queuedChanges = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var boundaries = roots.ToDictionary(root => root.Path, StringComparer.OrdinalIgnoreCase);
            SearchRoot? Boundary(string path)
            {
                for (string? current = path; current != null; current = Path.GetDirectoryName(current))
                    if (boundaries.TryGetValue(current, out var root)) return root;
                return null;
            }
            void Enqueue(string path, bool force, int priority, string? source = null)
            {
                if (IsExcluded(path) || retries.Deferred(path)) return;
                if (force ? !queuedChanges.Add(path) : seen.Contains(path) || !queuedFirst.Add(path)) return;
                source ??= Boundary(path)?.SourcePath;
                if (source == null)
                {
                    (force ? queuedChanges : queuedFirst).Remove(path);
                    return;
                }
                lock (gate)
                    if (source != null && sourceProgress.TryGetValue(source, out var progress))
                    {
                        if (force) progress.PendingUpdates++; else progress.PendingInitial++;
                    }
                (force ? updates : firstQueue).Enqueue((path, force, source), priority);
            }
            bool FinishSource(string key, SourceProgress source)
            {
                if (source.PendingInitial != 0 || source.Complete || source.Unavailable ||
                    registeredRoots.Values.Any(root => StringComparer.OrdinalIgnoreCase.Equals(key, root.SourcePath) && !boundaries.ContainsKey(root.Path))) return false;
                source.Complete = source.HadIndex = true;
                foreach (var root in registeredRoots.Values.Where(root => StringComparer.OrdinalIgnoreCase.Equals(key, root.SourcePath)))
                    completedRoots.Add(root.Path);
                return true;
            }
            void Complete(string? key, bool forced, int workGeneration)
            {
                lock (gate)
                {
                    if (key == null || !sourceProgress.TryGetValue(key, out var source)) return;
                    if (forced) source.PendingUpdates--; else source.PendingInitial--;
                    if (generation == workGeneration && FinishSource(key, source)) SaveCompletedSources();
                }
            }
            if (resume != null)
            {
                var savedRoots = resume.Roots.Where(root => root != null && root.Path != null && Path.IsPathFullyQualified(root.Path))
                    .DistinctBy(root => root.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(root => root.Path, StringComparer.OrdinalIgnoreCase);
                bool IsUnchanged(SearchRoot root) => savedRoots.TryGetValue(root.Path, out var saved) && SameScanRoot(root, saved);
                bool sameRoots = savedRoots.Count == roots.Length && roots.All(IsUnchanged);
                bool FromUnchangedRoot(string path)
                {
                    if (path == null || !Path.IsPathFullyQualified(path) || IsExcluded(path)) return false;
                    if (sameRoots) return true;
                    var root = Boundary(path);
                    if (root == null || !IsUnchanged(root)) return false;
                    for (string? current = path; current != null; current = Path.GetDirectoryName(current))
                        if (savedRoots.TryGetValue(current, out var saved)) return SameScanRoot(root, saved);
                    return false;
                }
                seen.UnionWith(resume.Seen.Where(FromUnchangedRoot));
                foreach (var saved in resume.Queue)
                {
                    if (saved == null || !FromUnchangedRoot(saved.Path) || Boundary(saved.Path) == null) continue;
                    Enqueue(saved.Path, saved.Force, saved.Priority);
                }
                foreach (var root in roots.Where(root => !IsUnchanged(root))) Enqueue(root.Path, false, root.Priority);
                foreach (string repair in resume.Repairs ?? [])
                    if (repair != null && Path.IsPathFullyQualified(repair) && !IsExcluded(repair) && Boundary(repair) != null)
                        scopeRepairs.TryAdd(repair, 0);
                if (resume.ExcludedPath is { } previousExclusion && Path.IsPathFullyQualified(previousExclusion) && !IsExcluded(previousExclusion)
                    && Boundary(previousExclusion) is { } restoredRoot)
                    Enqueue(previousExclusion, false, restoredRoot.Priority, restoredRoot.SourcePath);
                foreach (var removed in savedRoots.Values.Where(root => !boundaries.ContainsKey(root.Path)))
                    if (Boundary(removed.Path) is { } parent) Enqueue(removed.Path, false, parent.Priority, parent.SourcePath);
            }
            else foreach (var root in roots) Enqueue(root.Path, false, root.Priority);

            var reconcile = Stopwatch.StartNew();
            var retryPoll = Stopwatch.StartNew();
            var checkpointTimer = Stopwatch.StartNew();
            long checkpointProcessed = resume?.Processed ?? 0;
            var sessionAge = Stopwatch.StartNew();
            int catchUpOffset = 0;
            void PersistProgress(bool force = false)
            {
                long count; string[] unavailable; bool complete;
                lock (gate)
                {
                    count = processed;
                    if (disposed || !checkpointEnabled || count == 0 || (!force && count == checkpointProcessed)) return;
                    unavailable = unavailablePaths.ToArray();
                    complete = initialComplete;
                }
                var jobs = firstQueue.UnorderedItems.Concat(updates.UnorderedItems).Select(x => new ScanJob(x.Element.Path, x.Element.Force, x.Priority))
                    .Concat(changes.Keys.Where(path => !queuedChanges.Contains(path)).Select(path => new ScanJob(path, true, -1))).ToArray();
                SaveCheckpoint(new(1, boundaries.Values.ToArray(), seen.ToArray(), jobs, unavailable, count, complete, scopeRepairs.Keys.ToArray(), excludedPath));
                checkpointProcessed = count;
                checkpointTimer.Restart();
            }
            try
            {
                while (!lifetime.IsCancellationRequested)
                {
                    if (checkpointTimer.Elapsed >= TimeSpan.FromSeconds(15)) PersistProgress();
                    bool wait;
                    int workGeneration;
                    lock (gate) wait = paused || !checkpointEnabled;
                    if (wait) { await Task.Delay(250, lifetime.Token); continue; }
                    while (addedRoots.TryDequeue(out var addition))
                    {
                        boundaries[addition.Path] = addition;
                        Enqueue(addition.Path, false, addition.Priority);
                    }
                    bool processUpdates;
                    lock (gate)
                    {
                        if (!initialComplete && firstQueue.Count == 0 && addedRoots.IsEmpty)
                        {
                            foreach (var pair in sourceProgress) FinishSource(pair.Key, pair.Value);
                            initialComplete = true;
                            SaveCompletedSources();
                        }
                        processUpdates = initialComplete;
                    }
                    if (processUpdates && firstQueue.Count == 0)
                    {
                        foreach (var repair in scopeRepairs)
                        {
                            if (!scopeRepairs.TryRemove(repair.Key, out _)) continue;
                            InvalidateScope(repair.Key);
                            lock (gate)
                                foreach (string path in records.Keys)
                                    if (InteractionRules.IsInsideOrSame(path, repair.Key)) changes.TryAdd(path, 0);
                            changes.TryAdd(repair.Key, 0);
                        }
                        if (retryPoll.Elapsed >= TimeSpan.FromSeconds(10))
                        {
                            foreach (string retryPath in retries.DueDirectories(DateTime.UtcNow)) Enqueue(retryPath, true, -2);
                            retryPoll.Restart();
                        }
                        // Keep newly reported changes coalesced until queued updates are nearly drained.
                        if (updates.Count < 256)
                        {
                            int admitted = 0;
                            foreach (var change in changes)
                                if (changes.TryRemove(change.Key, out _))
                                {
                                    Enqueue(change.Key, true, -1);
                                    if (++admitted >= 512) break;
                                }
                        }
                        if (reconcile.Elapsed > TimeSpan.FromMinutes(5))
                        {
                            lock (gate)
                            {
                                foreach (var record in records.Values)
                                    if (!monitoredRoots.Any(root => InteractionRules.IsInsideOrSame(record.Path, root))) Enqueue(record.Path, true, 30);
                                foreach (var path in unavailablePaths) Enqueue(path, true, 30);
                            }
                            reconcile.Restart();
                        }
                        if (updates.Count == 0 && resume != null && catchUpOffset < resume.Seen.Length && sessionAge.Elapsed >= TimeSpan.FromMinutes(5))
                        {
                            int end = Math.Min(catchUpOffset + 512, resume.Seen.Length);
                            for (; catchUpOffset < end; catchUpOffset++)
                            {
                                string path = resume.Seen[catchUpOffset];
                                if (path != null && Path.IsPathFullyQualified(path)) Enqueue(path, true, 30);
                            }
                        }
                    }
                    lock (gate)
                    {
                        if (paused || !checkpointEnabled) continue;
                        workGeneration = generation;
                    }
                    var queue = firstQueue.Count > 0 || !processUpdates ? firstQueue : updates;
                    if (!queue.TryDequeue(out var item, out int priority))
                    {
                        lock (gate)
                        {
                            working = false; currentPath = null; activeSource = null;
                            if (processUpdates && error == WatchRepair && scopeRepairs.IsEmpty && changes.IsEmpty) error = null;
                        }
                        await Task.Delay(250, lifetime.Token); continue;
                    }
                    if (!item.Force && boundaries.TryGetValue(item.Path, out var boundary) && boundary.Priority != priority)
                    {
                        queue.Enqueue(item, boundary.Priority);
                        continue;
                    }
                    (item.Force ? queuedChanges : queuedFirst).Remove(item.Path);
                    if (IsExcluded(item.Path) || retries.Deferred(item.Path) || (!item.Force && !seen.Add(item.Path))) { Complete(item.Source, item.Force, workGeneration); continue; }
                    lock (gate) { working = true; currentPath = item.Path; activeSource = item.Source; }
                    long revision; lock (gate) revision = ((long)workGeneration << 32) | (uint)revisions.GetValueOrDefault(item.Path);
                    bool interrupted = false;
                    try
                    {
                        var snapshot = Read(item.Path, lifetime.Token);
                        retries.Succeed(item.Path);
                        lock (gate)
                        {
                            unavailablePaths.Remove(item.Path);
                            if (item.Source != null && StringComparer.OrdinalIgnoreCase.Equals(item.Path, item.Source)) sourceProgress[item.Source].Unavailable = false;
                        }
                        Save(snapshot, false, revision);
                        if (item.Force) seen.Add(item.Path);
                        foreach (var child in snapshot.Entries.Where(e => e.Traverse))
                        {
                            var childBoundary = boundaries.GetValueOrDefault(child.Entry.FullPath);
                            int childPriority = childBoundary?.Priority ?? (item.Force ? (Boundary(child.Entry.FullPath)?.Priority ?? 0) : priority);
                            Enqueue(child.Entry.FullPath, false, childPriority, childBoundary?.SourcePath ?? item.Source);
                        }
                    }
                    catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
                    {
                        interrupted = true;
                        if (!item.Force) seen.Remove(item.Path);
                        (item.Force ? queuedChanges : queuedFirst).Add(item.Path);
                        queue.Enqueue(item, priority);
                        throw;
                    }
                    catch (Exception ex) when (StorageError(ex))
                    {
                        retries.Fail(item.Path, ex);
                        lock (gate)
                        {
                            unavailablePaths.Add(item.Path);
                            if (item.Source != null && StringComparer.OrdinalIgnoreCase.Equals(item.Path, item.Source)) sourceProgress[item.Source].Unavailable = true;
                        }
                    }
                    finally { if (!interrupted) Complete(item.Source, item.Force, workGeneration); }
                    lock (gate) processed++;
                    // Yield in batches, rather than delaying every directory.
                    if (processed % 64 == 0) await Task.Delay(1, lifetime.Token);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) when (StorageError(ex)) { lock (gate) { activeSource = null; working = false; error = "Automatische Indexierung unterbrochen; die direkte Suche bleibt verfügbar."; } }
            finally { PersistProgress(force: true); }
        });
    }
    private void WatchRoots(SearchRoot[] roots)
    {
        foreach (var root in roots.Where(r => !roots.Any(other => !InteractionRules.SamePath(other.Path, r.Path) && InteractionRules.IsInsideOrSame(r.Path, other.Path))))
        {
            if (lifetime.IsCancellationRequested) return;
            if (!watchAttempts.TryAdd(root.Path, 0)) continue;
            try
            {
                lock (gate) if (monitoredRoots.Any(active => InteractionRules.IsInsideOrSame(root.Path, active))) continue;
                var watcher = new FileSystemWatcher(root.Path) { IncludeSubdirectories = true, InternalBufferSize = 64 * 1024, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.Attributes | NotifyFilters.CreationTime };
                void ChangedPath(string path)
                {
                    if (!IsExcluded(path) && Path.GetDirectoryName(path) is { } parent) Invalidate(parent);
                }
                watcher.Changed += (_, e) => ChangedPath(e.FullPath);
                watcher.Created += (_, e) => ChangedPath(e.FullPath);
                void RemovedPath(string path)
                {
                    if (IsExcluded(path)) return;
                    bool knownDirectory;
                    lock (gate) knownDirectory = records.ContainsKey(path);
                    if (knownDirectory) InvalidateScope(path);
                    ChangedPath(path);
                }
                watcher.Deleted += (_, e) => RemovedPath(e.FullPath);
                watcher.Renamed += (_, e) => { RemovedPath(e.OldFullPath); ChangedPath(e.FullPath); };
                watcher.Error += (_, _) =>
                {
                    lock (gate) { monitoredRoots.Remove(root.Path); watchers.Remove(watcher); }
                    watcher.Dispose();
                    RequestScopeRefresh(root.Path);
                };
                watcher.EnableRaisingEvents = true;
                lock (gate)
                {
                    if (disposed || lifetime.IsCancellationRequested) watcher.Dispose();
                    else { watchers.Add(watcher); monitoredRoots.Add(root.Path); }
                }
            }
            catch (Exception ex) when (StorageError(ex) || ex is ArgumentException or ObjectDisposedException) { lock (gate) error = "Einige Quellen werden bei der Suche direkt aktualisiert."; }
            finally { watchAttempts.TryRemove(root.Path, out _); }
        }
    }
    public void Dispose()
    {
        lifetime.Cancel();
        lock (gate)
        {
            if (disposed) return;
            foreach (var watcher in watchers) watcher.Dispose();
        }
        try { worker?.Wait(TimeSpan.FromSeconds(2)); }
        catch (AggregateException) { } // The last periodic checkpoint remains usable if the worker stopped unexpectedly.
        flushTimer.Dispose();
        Flush();
        lock (flushGate)
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            sqlite?.Dispose();
        }
    }
}
