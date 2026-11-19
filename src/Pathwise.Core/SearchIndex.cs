using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Pathwise.Core;

public sealed record IndexedEntry(BrowserEntry Entry, FileAttributes Attributes, bool Traverse);
public sealed record IndexedDirectory(string Path, IndexedEntry[] Entries, int Skipped, DateTime ScannedUtc);
public sealed record SearchBatch(BrowserEntry[] Entries, int Directories, int Unavailable, bool Finished, bool Verifying);
public sealed record SearchRoot(string Path, int Priority = 0);
public sealed record IndexStatistics(long Bytes, long LimitBytes, int Directories, bool Paused, bool Working, int Unavailable, string? Error, long Files = 0, bool CountsPending = false, bool InitialComplete = false, long Processed = 0, string? CurrentPath = null);
public sealed record IndexRecord(string Path, long Bytes, DateTime ScannedUtc, DateTime LastSearchUtc, long Searches, IndexedEntry[]? Children = null, string? Names = null, int Skipped = 0, long? Files = null);

public sealed class SearchIndex : IDisposable
{
    private readonly object gate = new();
    private readonly string cachePath;
    private readonly string cachePrefix;
    private readonly Dictionary<string, IndexRecord> records = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> validated = new(StringComparer.OrdinalIgnoreCase);
    private BoundedCache<string, IndexedDirectory> memory = NewMemory();
    private readonly ConcurrentDictionary<string, byte> changes = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentQueue<SearchRoot> addedRoots = new();
    private readonly Dictionary<string, int> registeredRoots = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<FileSystemWatcher> watchers = [];
    private readonly HashSet<string> monitoredRoots = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> watchAttempts = new(StringComparer.OrdinalIgnoreCase);
    private const string WatchRepair = "Änderungsüberwachung unterbrochen; betroffene Metadaten werden abgeglichen.";
    private bool IsFresh(string path, DateTime scannedUtc) => scannedUtc >= DateTime.UtcNow.AddMinutes(-2)
        || monitoredRoots.Any(root => InteractionRules.IsInsideOrSame(path, root));
    private readonly CancellationTokenSource lifetime = new();
    private readonly SemaphoreSlim searchSlots = new(2);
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
    private string[] startedRoots = [];
    public event Action<string>? Changed;

    public SearchIndex(string cachePath, long limitBytes)
    {
        this.cachePath = Normalize(cachePath);
        cachePrefix = Path.EndsInDirectorySeparator(this.cachePath) ? this.cachePath : this.cachePath + Path.DirectorySeparatorChar;
        limit = Math.Max(1024, limitBytes);
        Directory.CreateDirectory(this.cachePath);
        var cacheFiles = Directory.EnumerateFiles(this.cachePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var knownFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            string manifest = Path.Combine(this.cachePath, "manifest.json");
            if (cacheFiles.Contains(manifest))
            {
                byte[] content = File.ReadAllBytes(manifest);
                manifestBytes = content.LongLength;
                var reader = new Utf8JsonReader(content);
                if (!reader.Read() || reader.TokenType != JsonTokenType.StartArray) throw new JsonException();
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    long start = reader.TokenStartIndex;
                    var entry = JsonSerializer.Deserialize<IndexRecord>(ref reader);
                    if (entry == null || !Path.IsPathFullyQualified(entry.Path) || entry.Bytes < 0) continue;
                    string shard = DataPath(entry.Path);
                    if (!cacheFiles.Contains(shard)) continue;
                    knownFiles.Add(shard);
                    var item = entry.Children?.All(child => IsDirectChild(child.Entry.FullPath, entry.Path)) == false
                        ? entry with { Children = null } : entry;
                    records[item.Path] = item;
                    reserves[item.Path] = reader.BytesConsumed - start + 128;
                }
                if (reader.TokenType != JsonTokenType.EndArray || reader.Read()) throw new JsonException();
            }
            bytes = records.Values.Sum(r => r.Bytes);
            manifestReserve = reserves.Values.Sum();
            Evict();
        }
        catch (Exception ex) when (StorageError(ex)) { error = "Indexübersicht wird neu erstellt."; records.Clear(); reserves.Clear(); knownFiles.Clear(); bytes = 0; manifestReserve = 0; manifestBytes = 0; }
        // Ignore incomplete writes and reconcile orphaned shards after an interrupted save.
        foreach (var file in cacheFiles)
        {
            string name = Path.GetFileName(file);
            if ((name.EndsWith(".part", StringComparison.Ordinal) || (name.EndsWith(".json", StringComparison.Ordinal) && name.Length == 69))
                && !knownFiles.Contains(file))
                try { File.Delete(file); } catch (Exception ex) when (StorageError(ex)) { }
        }
        flushTimer = new(_ => Flush(), null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
        // Migrate counts using local shards only, never the user's source files.
        _ = Task.Run(async () =>
        {
            IndexRecord[] legacy; lock (gate) legacy = records.Values.Where(r => r.Files == null).ToArray();
            foreach (var record in legacy)
            {
                if (lifetime.IsCancellationRequested) return;
                // Interactive queries take priority over this one-time legacy count migration.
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
        });
    }
    private static BoundedCache<string, IndexedDirectory> NewMemory() => new(128, 32 * 1024 * 1024, StringComparer.OrdinalIgnoreCase);
    private string DataPath(string path) => Path.Combine(cachePath, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(path).ToUpperInvariant()))) + ".json");
    private static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    private bool IsCachePath(string path) => path.Equals(cachePath, StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith(cachePrefix, StringComparison.OrdinalIgnoreCase);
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
                snapshot = records.Values.ToArray();
                state = new(bytes + manifestBytes, limit, 0, paused, working, unavailablePaths.Count, cacheWriteError ?? error,
                    InitialComplete: initialComplete, Processed: processed, CurrentPath: currentPath);
            }
            var folders = snapshot.Select(r => r.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var record in snapshot)
                foreach (var child in record.Children ?? [])
                    if (child.Entry.IsDirectory) folders.Add(child.Entry.FullPath);
            return state with { Directories = folders.Count, Files = snapshot.Sum(r => r.Files ?? 0), CountsPending = snapshot.Any(r => r.Files == null) };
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
            try { File.Delete(DataPath(item.Path)); }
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
        try { File.Delete(DataPath(record.Path)); }
        catch (Exception ex) when (StorageError(ex)) { error = "Ein veralteter Cacheeintrag konnte nicht entfernt werden."; return; }
        records.Remove(record.Path); memory.Remove(record.Path); validated.Remove(record.Path);
        bytes -= record.Bytes; manifestReserve -= reserves.GetValueOrDefault(record.Path); reserves.Remove(record.Path);
        dirty = true;
    }
    private readonly object flushGate = new();
    public void Flush()
    {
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
    private IndexedDirectory? Cached(string path, bool searched)
    {
        lock (gate)
        {
            if (!records.TryGetValue(path, out var record)) return null;
            if (searched) { records[path] = record with { LastSearchUtc = DateTime.UtcNow, Searches = record.Searches + 1 }; dirty = true; }
            if (memory.TryGet(path, out var saved)) return saved;
        }
        try
        {
            using var input = new FileStream(DataPath(path), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var value = JsonSerializer.Deserialize<IndexedDirectory>(input);
            if (value == null || value.Entries == null || !InteractionRules.SamePath(value.Path, path)
                || value.Entries.Any(e => !IsDirectChild(e.Entry.FullPath, path))) return null;
            lock (gate) memory.Set(path, value, Math.Max(1, value.Entries.LongLength * 512 + 1024));
            return value;
        }
        catch (Exception ex) when (StorageError(ex)) { return null; }
    }
    private void Save(IndexedDirectory value, bool searched, long expectedGeneration)
    {
        string temporary = Path.Combine(cachePath, Guid.NewGuid().ToString("N") + ".part");
        try
        {
            using (var stream = File.Create(temporary)) JsonSerializer.Serialize(stream, value);
            long size = new FileInfo(temporary).Length;
            var metadata = new IndexRecord(value.Path, size, value.ScannedUtc, DateTime.MinValue, 0,
                value.Entries.Where(e => e.Entry.IsDirectory).ToArray(), NameQuery.SummarizeNames(value.Entries.Select(e => e.Entry.Name)), value.Skipped, value.Entries.LongCount(e => !e.Entry.IsDirectory));
            long reserve = Reserve(metadata);
            lock (gate)
            {
                if (disposed || Revision(value.Path) != expectedGeneration) return;
                if (size > limit) { validated.Remove(value.Path); return; } // A huge directory is still searched directly.
                records.TryGetValue(value.Path, out var previous);
                if (previous != null && previous.ScannedUtc > value.ScannedUtc) return;
                string target = DataPath(value.Path);
                if (File.Exists(target)) File.Replace(temporary, target, null);
                else File.Move(temporary, target);
                cacheWriteError = null;
                // Drop cached descendants of children removed or renamed at this parent.
                var childPaths = metadata.Children!.Select(child => child.Entry.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var oldChild in previous?.Children ?? [])
                    if (!childPaths.Contains(oldChild.Entry.FullPath))
                        foreach (var stale in records.Values.Where(r => InteractionRules.IsInsideOrSame(r.Path, oldChild.Entry.FullPath)).ToArray())
                            RemoveRecord(stale);
                records[value.Path] = metadata with
                {
                    LastSearchUtc = searched ? DateTime.UtcNow : previous?.LastSearchUtc ?? DateTime.MinValue,
                    Searches = (previous?.Searches ?? 0) + (searched ? 1 : 0)
                };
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
        finally { try { File.Delete(temporary); } catch (Exception ex) when (StorageError(ex)) { } }
    }
    private IndexedDirectory Read(string path, CancellationToken token)
    {
        var entries = new List<IndexedEntry>();
        int skipped = 0;
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.ReparsePoint) != 0 && !FolderFilePresence.IsCloudDirectory(path))
            return new(path, [], 1, DateTime.UtcNow);
        var options = new EnumerationOptions { IgnoreInaccessible = false, AttributesToSkip = 0, RecurseSubdirectories = false };
        foreach (var info in new DirectoryInfo(path).EnumerateFileSystemInfos("*", options))
        {
            token.ThrowIfCancellationRequested();
            if (IsCachePath(info.FullName)) continue;
            try
            {
                var a = info.Attributes;
                bool directory = (a & FileAttributes.Directory) != 0;
                var entry = new BrowserEntry(info.Name, info.FullName, directory, directory ? null : ((FileInfo)info).Length, info.LastWriteTime, info.CreationTime);
                // Reparse metadata only; never open file contents or follow junctions.
                bool traverse = directory && ((a & FileAttributes.ReparsePoint) == 0 || FolderFilePresence.IsCloudDirectory(info.FullName));
                entries.Add(new(entry, a, traverse));
            }
            catch (Exception ex) when (StorageError(ex)) { skipped++; }
        }
        token.ThrowIfCancellationRequested();
        return new(path, entries.ToArray(), skipped, DateTime.UtcNow);
    }
    public async Task SearchAsync(string scope, string text, bool hidden, bool system, Action<SearchBatch> publish, CancellationToken token = default)
    {
        await searchSlots.WaitAsync(token);
        try { await Task.Run(() => Search(scope, text, hidden, system, publish, token), token); }
        finally { searchSlots.Release(); }
    }

    // Saved directories can be queried without reopening their original locations.
    public async Task SearchIndexedAsync(string scope, string text, bool hidden, bool system, Action<SearchBatch> publish, CancellationToken token = default)
    {
        await searchSlots.WaitAsync(token);
        try { await Task.Run(() => Search(scope, text, hidden, system, publish, token, true), token); }
        finally { searchSlots.Release(); }
    }
    private void Search(string scope, string text, bool hidden, bool system, Action<SearchBatch> publish, CancellationToken token, bool preferCache = false)
    {
        var query = new NameQuery(text);
        var pending = new Stack<string>();
        pending.Push(Normalize(scope));
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var matches = new Dictionary<string, BrowserEntry[]>(StringComparer.OrdinalIgnoreCase);
        int scanned = 0, missing = 0;
        var timer = Stopwatch.StartNew();
        long matchVersion = 0, publishedVersion = -1;
        BrowserEntry[] published = [];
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
            publish(new(published, scanned, missing, finished, verifying));
            timer.Restart();
        }
        void Collect(IndexedDirectory value, bool offline)
        {
            var found = new List<BrowserEntry>();
            foreach (var item in value.Entries)
            {
                token.ThrowIfCancellationRequested();
                if (FileVisibility.Includes(item.Attributes, hidden, system) && query.Matches(item.Entry.Name))
                    found.Add(item.Entry.IsOffline == offline ? item.Entry : item.Entry with { IsOffline = offline });
            }
            var next = found.ToArray();
            if (next.Length == 0)
            {
                if (matches.Remove(value.Path)) matchVersion++;
            }
            else if (!matches.TryGetValue(value.Path, out var previous) || !previous.SequenceEqual(next))
            {
                matches[value.Path] = next;
                matchVersion++;
            }
        }
        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            string path = pending.Pop();
            if (!seen.Add(path) || IsCachePath(path)) continue;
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
                    {
                        records[path] = current with { LastSearchUtc = DateTime.UtcNow, Searches = current.Searches + 1 };
                        dirty = true;
                    }
                }
                scanned++; missing += hint.Skipped;
                foreach (var child in hint.Children)
                    if (child.Traverse && FileVisibility.Includes(child.Attributes, hidden, system)) pending.Push(child.Entry.FullPath);
                if (timer.ElapsedMilliseconds >= 500) Emit(false, false);
                continue;
            }
            var snapshot = Cached(path, true);
            bool fresh; long revision;
            lock (gate)
            {
                fresh = snapshot != null && (preferCache && revisions.GetValueOrDefault(path) == 0 || validated.Contains(path) && IsFresh(path, snapshot.ScannedUtc));
                revision = Revision(path);
            }
            if (snapshot != null && !fresh)
            {
                Collect(snapshot, true);
                if (scanned == 0 || timer.ElapsedMilliseconds >= 500) Emit(false, true);
            }
            bool offline = false;
            if (!fresh)
            {
                try { snapshot = Read(path, token); lock (gate) unavailablePaths.Remove(path); Save(snapshot, true, revision); }
                catch (Exception ex) when (StorageError(ex)) { missing++; offline = true; lock (gate) unavailablePaths.Add(path); }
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
            if (timer.ElapsedMilliseconds >= 500) Emit(false, false);
        }
        Emit(true, false);
    }
    public void Invalidate(string path)
    {
        path = Normalize(path);
        lock (gate) { validated.Remove(path); revisions[path] = revisions.GetValueOrDefault(path) + 1; }
        changes.TryAdd(path, 0);
        Changed?.Invoke(path);
    }
    public void InvalidateScope(string path)
    {
        lock (gate)
        {
            validated.RemoveWhere(p => InteractionRules.IsInsideOrSame(p, path));
            foreach (var key in records.Keys)
                if (InteractionRules.IsInsideOrSame(key, path)) revisions[key] = revisions.GetValueOrDefault(key) + 1;
            generation++;
        }
    }
    public void RequestScopeRefresh(string path)
    {
        InvalidateScope(path);
        string[] affected;
        lock (gate) { affected = records.Keys.Where(p => InteractionRules.IsInsideOrSame(p, path)).ToArray(); error = WatchRepair; }
        foreach (var entry in affected) changes.TryAdd(entry, 0);
        changes.TryAdd(Normalize(path), 0);
        Changed?.Invoke(path);
    }
    public void Clear()
    {
        lock (gate)
        {
            generation++;
            error = cacheWriteError = null;
            initialComplete = false; processed = 0; currentPath = null;
            try { File.Delete(Path.Combine(cachePath, "completed-roots.json")); } catch (Exception ex) when (StorageError(ex)) { }
            foreach (var record in records.Values.ToArray())
            {
                try
                {
                    File.Delete(DataPath(record.Path));
                    records.Remove(record.Path); reserves.Remove(record.Path); bytes -= record.Bytes;
                }
                catch (Exception ex) when (StorageError(ex)) { error = "Cache konnte nicht vollständig gelöscht werden."; }
            }
            validated.Clear(); revisions.Clear(); memory = NewMemory();
            manifestReserve = reserves.Values.Sum(); dirty = true;
        }
        Flush();
    }
    public void Start(IEnumerable<SearchRoot> sources, bool pause = false)
    {
        var roots = sources.Where(r => Path.IsPathFullyQualified(r.Path)).Select(r => r with { Path = Normalize(r.Path) })
            .DistinctBy(r => r.Path, StringComparer.OrdinalIgnoreCase).ToArray();
        lock (gate)
        {
            if (disposed) return;
            if (worker != null)
            {
                foreach (var root in roots)
                    if (registeredRoots.TryAdd(root.Path, root.Priority)) { addedRoots.Enqueue(root); initialComplete = false; }
                startedRoots = registeredRoots.Keys.Order(StringComparer.OrdinalIgnoreCase).ToArray();
                _ = Task.Run(() => WatchRoots(roots));
                return;
            }
            foreach (var root in roots) registeredRoots.Add(root.Path, root.Priority);
            paused = pause; working = true;
            startedRoots = roots.Select(r => r.Path).Order(StringComparer.OrdinalIgnoreCase).ToArray();
            try
            {
                string state = Path.Combine(cachePath, "completed-roots.json");
                initialComplete = File.Exists(state) && (JsonSerializer.Deserialize<string[]>(File.ReadAllText(state)) ?? [])
                    .SequenceEqual(startedRoots, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (StorageError(ex)) { initialComplete = false; }
        }
        _ = Task.Run(() => WatchRoots(roots));
        worker = Task.Run(async () =>
        {
            var queue = new PriorityQueue<(string Path, bool Force), int>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var queuedChanges = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var boundaries = roots.ToDictionary(root => root.Path, root => root.Priority, StringComparer.OrdinalIgnoreCase);
            foreach (var root in roots) queue.Enqueue((root.Path, false), root.Priority);
            int InitialPriority(string path)
            {
                for (string? current = path; current != null; current = Path.GetDirectoryName(current))
                    if (boundaries.TryGetValue(current, out int stage)) return stage;
                return 0;
            }
            var reconcile = Stopwatch.StartNew();
            try
            {
                while (!lifetime.IsCancellationRequested)
                {
                    bool wait;
                    lock (gate) wait = paused;
                    if (wait) { await Task.Delay(250, lifetime.Token); continue; }
                    while (addedRoots.TryDequeue(out var addition))
                    {
                        boundaries[addition.Path] = addition.Priority;
                        queue.Enqueue((addition.Path, false), addition.Priority);
                    }
                    foreach (var path in changes.Keys)
                        if (changes.TryRemove(path, out _) && queuedChanges.Add(path))
                        {
                            bool completed;
                            lock (gate) completed = initialComplete;
                            int stage = completed || seen.Contains(path) ? -1 : InitialPriority(path);
                            queue.Enqueue((path, true), stage);
                        }
                    if (reconcile.Elapsed > TimeSpan.FromMinutes(5))
                    {
                        lock (gate) foreach (var record in records.Values)
                            if (!monitoredRoots.Any(root => InteractionRules.IsInsideOrSame(record.Path, root)) && queuedChanges.Add(record.Path)) queue.Enqueue((record.Path, true), 30);
                        lock (gate) foreach (var path in unavailablePaths)
                            if (queuedChanges.Add(path)) queue.Enqueue((path, true), 30);
                        reconcile.Restart();
                    }
                    if (!queue.TryDequeue(out var item, out int priority))
                    {
                        lock (gate)
                        {
                            working = false; currentPath = null;
                            if (error == WatchRepair) error = null;
                            if (!initialComplete)
                            {
                                initialComplete = true;
                                try { File.WriteAllText(Path.Combine(cachePath, "completed-roots.json"), JsonSerializer.Serialize(startedRoots)); }
                                catch (Exception ex) when (StorageError(ex)) { error = "Abschlussstatus konnte nicht gespeichert werden."; }
                            }
                        }
                        await Task.Delay(250, lifetime.Token); continue;
                    }
                    if (!item.Force && boundaries.TryGetValue(item.Path, out int boundary) && boundary != priority)
                    {
                        queue.Enqueue(item, boundary);
                        continue;
                    }
                    if (item.Force) queuedChanges.Remove(item.Path);
                    if (IsCachePath(item.Path) || (!item.Force && !seen.Add(item.Path))) continue;
                    lock (gate) { working = true; currentPath = item.Path; }
                    long revision; lock (gate) revision = Revision(item.Path);
                    try
                    {
                        var snapshot = Read(item.Path, lifetime.Token);
                        lock (gate) unavailablePaths.Remove(item.Path);
                        Save(snapshot, false, revision);
                        if (item.Force && priority >= 0 && priority < 30) seen.Add(item.Path);
                        foreach (var child in snapshot.Entries.Where(e => e.Traverse))
                        {
                            int childPriority = boundaries.GetValueOrDefault(child.Entry.FullPath, item.Force ? InitialPriority(child.Entry.FullPath) : priority);
                            queue.Enqueue((child.Entry.FullPath, false), childPriority);
                        }
                    }
                    catch (Exception ex) when (StorageError(ex)) { lock (gate) unavailablePaths.Add(item.Path); }
                    lock (gate) processed++;
                    // Yield in batches, rather than delaying every directory.
                    if (processed % 64 == 0) await Task.Delay(1, lifetime.Token);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) when (StorageError(ex)) { lock (gate) error = "Automatische Indexierung unterbrochen; die direkte Suche bleibt verfügbar."; }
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
                    if (!IsCachePath(path) && Path.GetDirectoryName(path) is { } parent) Invalidate(parent);
                }
                watcher.Changed += (_, e) => ChangedPath(e.FullPath);
                watcher.Created += (_, e) => ChangedPath(e.FullPath);
                void RemovedPath(string path)
                {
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
        lock (gate) foreach (var watcher in watchers) watcher.Dispose();
        flushTimer.Dispose();
        Flush();
        lock (gate) { disposed = true; }
    }
}
