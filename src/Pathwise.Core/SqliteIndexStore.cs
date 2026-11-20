using System.Runtime.InteropServices;
using System.Text.Json;

namespace Pathwise.Core;

internal sealed class SqliteIndexStore : IDisposable
{
    private readonly SqliteConnection writer;
    private readonly string path;
    private readonly bool hasTrigramIndex;
    private const string TrigramSchema = """
        CREATE VIRTUAL TABLE IF NOT EXISTS names USING fts5(name, content='files', content_rowid='id', tokenize='trigram case_sensitive 1');
        CREATE TRIGGER IF NOT EXISTS files_added AFTER INSERT ON files BEGIN
            INSERT INTO names(rowid,name) VALUES(new.id,new.name);
        END;
        CREATE TRIGGER IF NOT EXISTS files_removed AFTER DELETE ON files BEGIN
            INSERT INTO names(names,rowid,name) VALUES('delete',old.id,old.name);
        END;
        CREATE INDEX IF NOT EXISTS files_nonascii ON files(folder) WHERE asciiName=0;
        """;

    public SqliteIndexStore(string path)
    {
        this.path = path;
        writer = new(path);
        try
        {
            writer.Execute("""
                PRAGMA auto_vacuum=INCREMENTAL;
                PRAGMA journal_mode=WAL;
                PRAGMA synchronous=NORMAL;
                PRAGMA foreign_keys=ON;
                CREATE TABLE IF NOT EXISTS folders(
                    id INTEGER PRIMARY KEY, key TEXT NOT NULL UNIQUE, record TEXT NOT NULL,
                    lastSearch INTEGER NOT NULL, searches INTEGER NOT NULL);
                CREATE TABLE IF NOT EXISTS files(
                    id INTEGER PRIMARY KEY, folder INTEGER NOT NULL REFERENCES folders(id) ON DELETE CASCADE,
                    position INTEGER NOT NULL, name TEXT NOT NULL, asciiName INTEGER NOT NULL, payload TEXT NOT NULL,
                    UNIQUE(folder, position));
                """);
            try
            {
                writer.Execute(TrigramSchema);
                hasTrigramIndex = true;
            }
            catch (IOException ex) when (ex.Message.Contains("no such module", StringComparison.Ordinal) ||
                                         ex.Message.Contains("no such tokenizer", StringComparison.Ordinal)) { }
        }
        catch { writer.Dispose(); throw; }
    }

    internal static string Key(string path) => path.ToUpperInvariant();

    public IEnumerable<IndexRecord> Records()
    {
        using var items = writer.Prepare("SELECT record,lastSearch,searches FROM folders");
        while (items.Next())
        {
            var record = JsonSerializer.Deserialize<IndexRecord>(items.Text(0))
                ?? throw new JsonException("Index record missing");
            yield return record with { LastSearchUtc = new DateTime(items.Long(1), DateTimeKind.Utc), Searches = items.Long(2) };
        }
    }

    internal static long Estimate(IndexedDirectory directory, string[] entries)
    {
        // Includes keys and page/row overhead. The inexpensive reservation is used for eviction.
        return 512 + entries.Select((entry, i) =>
            (long)System.Text.Encoding.UTF8.GetByteCount(entry) +
            System.Text.Encoding.UTF8.GetByteCount(directory.Entries[i].Entry.Name) + 64).Sum();
    }

    public void Save(IndexRecord record, IndexedDirectory directory, string[] payloads)
    {
        writer.Transaction(() =>
        {
            long id;
            using (var folder = writer.Prepare("""
                INSERT INTO folders(key,record,lastSearch,searches) VALUES(?,?,?,?)
                ON CONFLICT(key) DO UPDATE SET record=excluded.record,lastSearch=excluded.lastSearch,searches=excluded.searches
                """))
            {
                folder.Bind(1, Key(record.Path));
                folder.Bind(2, JsonSerializer.Serialize(record));
                folder.Bind(3, record.LastSearchUtc.Ticks);
                folder.Bind(4, record.Searches);
                folder.Run();
            }
            using (var folderId = writer.Prepare("SELECT id FROM folders WHERE key=?"))
            {
                folderId.Bind(1, Key(record.Path));
                if (!folderId.Next()) throw new IOException("SQLite did not return a folder id.");
                id = folderId.Long(0);
            }
            using (var delete = writer.Prepare("DELETE FROM files WHERE folder=?"))
            {
                delete.Bind(1, id);
                delete.Run();
            }
            using var insert = writer.Prepare("INSERT INTO files(folder,position,name,asciiName,payload) VALUES(?,?,?,?,?)");
            for (int i = 0; i < directory.Entries.Length; i++)
            {
                string name = directory.Entries[i].Entry.Name;
                insert.Bind(1, id);
                insert.Bind(2, i);
                insert.Bind(3, name.ToUpperInvariant());
                insert.Bind(4, name.All(c => c <= 127) ? 1 : 0);
                insert.Bind(5, payloads[i]);
                insert.Run();
                insert.Reset();
            }
        });
    }

    public void Delete(string key)
    {
        using var statement = writer.Prepare("DELETE FROM folders WHERE key=?");
        statement.Bind(1, Key(key));
        statement.Run();
    }

    public void Clear()
    {
        writer.Transaction(() =>
        {
            if (hasTrigramIndex) writer.Execute("DROP TRIGGER files_added; DROP TRIGGER files_removed; DROP TABLE names;");
            writer.Execute("DELETE FROM files; DELETE FROM folders;");
            if (hasTrigramIndex) writer.Execute(TrigramSchema);
        });
    }

    public SqliteConnection OpenReader() => new(path, readOnly: true);

    public static IndexedDirectory? Read(SqliteConnection reader, IndexRecord record, string? literal, CancellationToken token)
    {
        string sql = literal == null
            ? "SELECT payload FROM folders LEFT JOIN files ON files.folder=folders.id WHERE key=? ORDER BY position"
            : "SELECT payload FROM folders LEFT JOIN files ON files.folder=folders.id AND (asciiName=0 OR instr(name,?2)>0) WHERE key=?1 ORDER BY position";
        using var progress = reader.WatchCancellation(token);
        using var items = reader.Prepare(sql);
        items.Bind(1, Key(record.Path));
        if (literal != null) items.Bind(2, literal);
        var entries = new List<IndexedEntry>();
        if (!items.Next(token)) return null;
        do
        {
            string payload = items.Text(0);
            if (payload.Length != 0)
                entries.Add(JsonSerializer.Deserialize<IndexedEntry>(payload) ?? throw new JsonException("Index entry missing"));
        } while (items.Next(token));
        return new(record.Path, entries.ToArray(), record.Skipped, record.ScannedUtc);
    }

    public static void FillPreload(SqliteConnection reader, SearchScopePreload preload, CancellationToken token)
    {
        const string sql = """
            SELECT f.id, f.key, json_extract(e.payload,'$.Entry.Name'), json_extract(e.payload,'$.Attributes'),
                   coalesce(json_extract(e.payload,'$.Entry.Length'),-1),
                   json_extract(e.payload,'$.Entry.Modified'), json_extract(e.payload,'$.Entry.Created')
            FROM folders f JOIN files e ON e.folder=f.id
            WHERE f.key>=?1 AND f.key<?2 AND (f.key=?1 OR f.key>=?3)
            ORDER BY f.key
            """;
        using var progress = reader.WatchCancellation(token);
        using var statement = reader.Prepare(sql);
        string key = Key(preload.Scope);
        string prefix = Path.EndsInDirectorySeparator(key) ? key : key + Path.DirectorySeparatorChar;
        statement.Bind(1, key);
        statement.Bind(2, prefix[..^1] + (char)(prefix[^1] + 1));
        statement.Bind(3, prefix);
        string? current = null;
        long currentId = 0;
        List<PreloadedSearchRow>? entries = null;
        while (statement.Next(token))
        {
            long id = statement.Long(0);
            if (current == null || currentId != id)
            {
                if (current != null && entries != null) preload.Publish(current, entries);
                current = statement.Text(1);
                currentId = id;
                entries = null;
                if (!preload.Index.IsExcluded(current) && !preload.BeginDirectory(current, out entries)) return;
            }
            if (entries == null) continue;
            string name = statement.Text(2);
            if (name.Length == 0 || name is "." or ".." || name.Contains('\\') || name.Contains('/') || name.Contains(':') || name.Contains('\0'))
                throw new JsonException("Invalid entry name in search cache.");
            long size = statement.Long(4);
            if (!preload.Add(entries, new(name, (FileAttributes)statement.Long(3), size < 0 ? null : size,
                ReadDate(statement.Text(5)), ReadDate(statement.Text(6))))) return;
        }
        if (current != null && entries != null) preload.Publish(current, entries);
    }

    private static DateTime? ReadDate(string text) =>
        DateTime.TryParse(text, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.RoundtripKind, out var parsed) ? parsed : null;

    public Dictionary<string, List<IndexedEntry>>? FindMatches(SqliteConnection reader, string scope, string literal, CancellationToken token)
    {
        if (!hasTrigramIndex || literal.Length < 3) return null;
        const int limit = 2048;
        const string sql = """
            SELECT f.key, e.payload FROM names JOIN files e ON e.id=names.rowid JOIN folders f ON f.id=e.folder
            WHERE names MATCH ?1 AND (f.key=?2 OR (f.key>=?3 AND f.key<?4))
            UNION ALL
            SELECT f.key, e.payload FROM folders f JOIN files e ON e.folder=f.id
            WHERE e.asciiName=0 AND (f.key=?2 OR (f.key>=?3 AND f.key<?4)) AND instr(e.name,?5)=0
            LIMIT 2049
            """;
        string key = Key(scope);
        string prefix = Path.EndsInDirectorySeparator(key) ? key : key + Path.DirectorySeparatorChar;
        using var progress = reader.WatchCancellation(token);
        using var query = reader.Prepare(sql);
        query.Bind(1, "\"" + literal.Replace("\"", "\"\"") + "\"");
        query.Bind(2, key);
        query.Bind(3, prefix);
        query.Bind(4, prefix[..^1] + (char)(prefix[^1] + 1));
        query.Bind(5, literal);
        var output = new Dictionary<string, List<IndexedEntry>>(StringComparer.OrdinalIgnoreCase);
        int count = 0;
        while (query.Next(token))
        {
            if (++count > limit) return null; // Keep broad searches streaming by folder.
            var path = query.Text(0);
            var entry = JsonSerializer.Deserialize<IndexedEntry>(query.Text(1)) ?? throw new JsonException("Index entry missing");
            if (!output.TryGetValue(path, out var entries)) output[path] = entries = [];
            entries.Add(entry);
        }
        return output;
    }

    public void PersistUsage(IndexRecord[] records)
    {
        writer.Transaction(() =>
        {
            using var usage = writer.Prepare("UPDATE folders SET lastSearch=?, searches=? WHERE key=?");
            foreach (var record in records)
            {
                usage.Bind(1, record.LastSearchUtc.Ticks);
                usage.Bind(2, record.Searches);
                usage.Bind(3, Key(record.Path));
                usage.Run();
                usage.Reset();
            }
        });
    }

    public long FileBytes
    {
        get
        {
            long Length(string file)
            {
                try { return new FileInfo(file).Length; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return 0; }
            }
            return Length(path) + Length(path + "-wal") + Length(path + "-shm");
        }
    }

    public void Reclaim()
    {
        writer.Execute("PRAGMA incremental_vacuum(1024); PRAGMA wal_checkpoint(PASSIVE)");
    }

    public void Dispose() => writer.Dispose();
}

internal sealed class SqliteConnection : IDisposable
{
    private IntPtr db;

    public SqliteConnection(string path, bool readOnly = false)
    {
        const int read = 1, write = 2, create = 4, fullMutex = 0x10000, noFollow = 0x1000000;
        try
        {
            Check(SqliteNative.sqlite3_open_v2(path, out db, (readOnly ? read : write | create) | fullMutex | noFollow, IntPtr.Zero));
            Check(SqliteNative.sqlite3_busy_timeout(db, readOnly ? 100 : 500));
        }
        catch { Dispose(); throw; }
    }

    public void Execute(string sql) => Check(SqliteNative.sqlite3_exec(db, sql, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero));

    public void Transaction(Action operation)
    {
        Execute("BEGIN IMMEDIATE");
        try
        {
            operation();
            Execute("COMMIT");
        }
        catch
        {
            try { Execute("ROLLBACK"); } catch (IOException) { }
            throw;
        }
    }

    public SqliteStatement Prepare(string sql)
    {
        Check(SqliteNative.sqlite3_prepare_v2(db, sql, -1, out var stmt, IntPtr.Zero));
        return new(this, stmt);
    }

    public IDisposable? WatchCancellation(CancellationToken token)
    {
        if (!token.CanBeCanceled) return null;
        return new Progress(this, token);
    }

    private sealed class Progress : IDisposable
    {
        private readonly SqliteConnection connection;
        private readonly SqliteNative.ProgressCallback callback;

        public Progress(SqliteConnection connection, CancellationToken token)
        {
            this.connection = connection;
            callback = _ => token.IsCancellationRequested ? 1 : 0;
            SqliteNative.sqlite3_progress_handler(connection.db, 256, callback, IntPtr.Zero);
        }

        public void Dispose()
        {
            SqliteNative.sqlite3_progress_handler(connection.db, 0, null, IntPtr.Zero);
            GC.KeepAlive(callback);
        }
    }

    public void Check(int code)
    {
        if (code == 0) return;
        string? message = db != IntPtr.Zero ? Marshal.PtrToStringUTF8(SqliteNative.sqlite3_errmsg(db)) : null;
        throw new IOException($"SQLite {code}: {message}", unchecked((int)0x80132000) | code);
    }

    public void Dispose()
    {
        if (db == IntPtr.Zero) return;
        SqliteNative.sqlite3_close_v2(db);
        db = IntPtr.Zero;
    }
}

internal sealed class SqliteStatement(SqliteConnection connection, IntPtr statement) : IDisposable
{
    public void Bind(int index, string value) => connection.Check(SqliteNative.sqlite3_bind_text(statement, index, value, -1, new IntPtr(-1)));
    public void Bind(int index, long value) => connection.Check(SqliteNative.sqlite3_bind_int64(statement, index, value));
    public string Text(int column) => Marshal.PtrToStringUTF8(SqliteNative.sqlite3_column_text(statement, column)) ?? "";
    public long Long(int column) => SqliteNative.sqlite3_column_int64(statement, column);
    public bool Next(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        int result = SqliteNative.sqlite3_step(statement);
        token.ThrowIfCancellationRequested();
        if (result == 100) return true;
        if (result != 101) connection.Check(result);
        return false;
    }

    public void Run()
    {
        if (Next()) throw new IOException("Unexpected SQLite result row.");
    }

    public void Reset()
    {
        connection.Check(SqliteNative.sqlite3_reset(statement));
        connection.Check(SqliteNative.sqlite3_clear_bindings(statement));
    }

    public void Dispose() => SqliteNative.sqlite3_finalize(statement);
}

internal static class SqliteNative
{
    private const string Dll = "winsqlite3.dll";
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal delegate int ProgressCallback(IntPtr state);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out IntPtr db, int flags, IntPtr vfs);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_close_v2(IntPtr db);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr sqlite3_errmsg(IntPtr db);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_busy_timeout(IntPtr db, int milliseconds);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_exec(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, IntPtr callback, IntPtr arg, IntPtr error);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_prepare_v2(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int bytes, out IntPtr stmt, IntPtr tail);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void sqlite3_progress_handler(IntPtr db, int operations, ProgressCallback? callback, IntPtr state);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_step(IntPtr stmt);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_reset(IntPtr stmt);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_clear_bindings(IntPtr stmt);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_finalize(IntPtr stmt);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_bind_text(IntPtr stmt, int index, [MarshalAs(UnmanagedType.LPUTF8Str)] string value, int bytes, IntPtr destructor);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int sqlite3_bind_int64(IntPtr stmt, int index, long value);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr sqlite3_column_text(IntPtr stmt, int column);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    internal static extern long sqlite3_column_int64(IntPtr stmt, int column);
}
