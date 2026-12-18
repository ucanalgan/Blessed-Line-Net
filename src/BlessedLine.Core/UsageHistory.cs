using System.Runtime.InteropServices;
using System.Text;

namespace BlessedLine.Core;

[Flags]
public enum UsageQuality { Complete = 0, Unavailable = 1, EventsLost = 2, Discontinuous = 4, Aggregated = 8 }

public readonly record struct UsagePoint(int Day, long Minute, string Category, long Download, long Upload, UsageQuality Quality)
{
    public static int LocalDay(DateTimeOffset time) => time.Year * 10000 + time.Month * 100 + time.Day;
}

// Uses the SQLite library provided by Windows; no runtime package is added to the distribution.
public sealed class UsageHistory(string path)
{
    private readonly object _gate = new();
    private int _lastMaintenance;

    public void Write(IEnumerable<UsagePoint> points, DateTimeOffset now)
    {
        lock (_gate)
        {
            using var db = new Database(path);
            db.Execute("BEGIN IMMEDIATE");
            try
            {
                using (var row = db.Prepare("""
                    INSERT INTO usage VALUES(0,?1,?2,?3,?4,?5,?6)
                    ON CONFLICT(resolution,day,minute,category) DO UPDATE SET
                    download=download+excluded.download,upload=upload+excluded.upload,quality=quality|excluded.quality
                    """))
                {
                    foreach (var point in points)
                    {
                        row.Number(1, point.Day); row.Number(2, point.Minute); row.Text(3, point.Category);
                        row.Number(4, point.Download); row.Number(5, point.Upload); row.Number(6, (long)point.Quality);
                        row.Done();
                        row.Reset();
                    }
                }
                var day = UsagePoint.LocalDay(now);
                if (day != _lastMaintenance)
                {
                    using var merge = db.Prepare("""
                        INSERT INTO usage
                        SELECT ?1,day,CASE WHEN ?1=1 THEN (minute/60)*60 ELSE 0 END,category,
                               SUM(download),SUM(upload),8|MAX(quality&1)|MAX(quality&2)|MAX(quality&4)
                        FROM usage WHERE resolution=?2 AND day < ?3
                        GROUP BY day,CASE WHEN ?1=1 THEN (minute/60)*60 ELSE 0 END,category
                        ON CONFLICT(resolution,day,minute,category) DO UPDATE SET
                        download=download+excluded.download,upload=upload+excluded.upload,quality=quality|excluded.quality
                        """);
                    using var remove = db.Prepare("DELETE FROM usage WHERE resolution=?1 AND day < ?2");
                    void Move(int source, int target, int cutoff)
                    {
                        merge.Number(1, target); merge.Number(2, source); merge.Number(3, cutoff); merge.Done(); merge.Reset();
                        remove.Number(1, source); remove.Number(2, cutoff); remove.Done(); remove.Reset();
                    }
                    Move(0, 1, UsagePoint.LocalDay(now.AddDays(-2)));
                    Move(1, 2, UsagePoint.LocalDay(now.AddDays(-45)));
                    remove.Number(1, 2); remove.Number(2, UsagePoint.LocalDay(now.AddDays(-365))); remove.Done();
                }
                db.Execute("COMMIT");
                _lastMaintenance = day;
            }
            catch
            {
                db.Execute("ROLLBACK");
                throw;
            }
        }
    }

    public List<UsagePoint> Read(int firstDay, int lastDay, string categoryPrefix, bool hourly = false, long? since = null, bool byCategory = false)
    {
        if (!File.Exists(path)) return [];
        lock (_gate)
        {
            using var db = new Database(path);
            using var query = db.Prepare(since is not null
                ? """
                  SELECT 0,0,category,SUM(download),SUM(upload),MAX(quality&1)|MAX(quality&2)|MAX(quality&4)|MAX(quality&8)
                  FROM usage WHERE day BETWEEN ?1 AND ?2 AND category LIKE ?3 AND minute>=?4
                  GROUP BY category ORDER BY SUM(download)+SUM(upload) DESC
                  """
                : byCategory
                ? """
                  SELECT 0,0,category,SUM(download),SUM(upload),MAX(quality&1)|MAX(quality&2)|MAX(quality&4)|MAX(quality&8)
                  FROM usage WHERE day BETWEEN ?1 AND ?2 AND category LIKE ?3
                  GROUP BY category ORDER BY SUM(download)+SUM(upload) DESC
                  """
                : """
                  SELECT day,CASE WHEN ?4=1 AND resolution<>2 THEN (minute/60)*60 ELSE 0 END, '',
                         SUM(download),SUM(upload),MAX(quality&1)|MAX(quality&2)|MAX(quality&4)|MAX(quality&8)
                  FROM usage WHERE day BETWEEN ?1 AND ?2 AND category LIKE ?3
                  GROUP BY day,CASE WHEN ?4=1 AND resolution<>2 THEN (minute/60)*60 ELSE 0 END
                  ORDER BY day,2
                  """);
            query.Number(1, firstDay); query.Number(2, lastDay); query.Text(3, categoryPrefix + "%");
            if (!byCategory || since is not null) query.Number(4, since ?? (hourly ? 1 : 0));
            var result = new List<UsagePoint>();
            while (query.Read())
                result.Add(new((int)query.Number(0), query.Number(1), query.Text(2), query.Number(3), query.Number(4),
                    (UsageQuality)query.Number(5)));
            return result;
        }
    }

    public string? TopDownloader(DateTimeOffset now)
    {
        if (!File.Exists(path)) return null;
        var start = now.AddHours(-1);
        lock (_gate)
        {
            using var db = new Database(path);
            using var query = db.Prepare("""
                SELECT category FROM usage
                WHERE day BETWEEN ?1 AND ?2 AND minute BETWEEN ?3 AND ?4
                  AND category LIKE 'a:%' AND category NOT IN ('a:', 'a:(unattributed)', 'a:(system)')
                  AND minute > COALESCE((
                    SELECT MAX(minute) FROM usage WHERE day BETWEEN ?1 AND ?2 AND minute BETWEEN ?3 AND ?4
                      AND category = 'q:apps' AND (quality & 7) <> 0
                  ), ?3 - 1)
                GROUP BY category HAVING SUM(download) > 0
                ORDER BY SUM(download) DESC, category LIMIT 1
                """);
            query.Number(1, UsagePoint.LocalDay(start));
            query.Number(2, UsagePoint.LocalDay(now));
            query.Number(3, start.ToUnixTimeSeconds() / 60);
            query.Number(4, now.ToUnixTimeSeconds() / 60);
            return query.Read() ? query.Text(0)[2..] : null;
        }
    }

    private sealed class Database : IDisposable
    {
        internal nint Handle;
        internal Database(string file)
        {
            var code = Native.Open(Utf8(file), out Handle, 6, 0);
            if (code != 0)
            {
                var error = Failure();
                Dispose();
                throw error;
            }
            try
            {
                Execute("PRAGMA busy_timeout=1500; PRAGMA journal_mode=WAL; PRAGMA journal_size_limit=262144; PRAGMA cache_size=-512; PRAGMA max_page_count=8192;");
                Execute("""
                    CREATE TABLE IF NOT EXISTS usage(resolution INTEGER, day INTEGER, minute INTEGER, category TEXT,
                    download INTEGER, upload INTEGER, quality INTEGER, PRIMARY KEY(resolution,day,minute,category)) WITHOUT ROWID;
                    CREATE INDEX IF NOT EXISTS usage_day ON usage(day,category,minute);
                    """);
            }
            catch { Dispose(); throw; }
        }

        internal void Execute(string sql) { if (Native.Exec(Handle, Utf8(sql), 0, 0, 0) != 0) throw Failure(); }
        internal Statement Prepare(string sql)
        {
            if (Native.Prepare(Handle, Utf8(sql), -1, out var statement, 0) != 0) throw Failure();
            return new(this, statement);
        }
        internal IOException Failure() => new(Handle == 0 ? "Could not open usage history." :
            Marshal.PtrToStringUTF8(Native.Error(Handle)) ?? "Usage history error.");
        public void Dispose() { if (Handle != 0) { Native.Close(Handle); Handle = 0; } }
    }

    private sealed class Statement(Database database, nint handle) : IDisposable
    {
        internal void Number(int index, long value) { if (Native.BindNumber(handle, index, value) != 0) throw database.Failure(); }
        internal void Text(int index, string value) { if (Native.BindText(handle, index, Utf8(value), -1, -1) != 0) throw database.Failure(); }
        internal long Number(int index) => Native.Number(handle, index);
        internal string Text(int index) => Marshal.PtrToStringUTF8(Native.Text(handle, index)) ?? "";
        internal void Reset() { if (Native.Reset(handle) != 0) throw database.Failure(); }
        internal void Done() { if (Native.Step(handle) != 101) throw database.Failure(); }
        internal bool Read() => Native.Step(handle) switch { 100 => true, 101 => false, _ => throw database.Failure() };
        public void Dispose() => Native.Finalize(handle);
    }

    private static byte[] Utf8(string value) => Encoding.UTF8.GetBytes(value + "\0");

    private static class Native
    {
        private const string Sqlite = "blessedline-sqlite";
        static Native() => NativeLibrary.SetDllImportResolver(typeof(Native).Assembly, (name, assembly, _) =>
            name == Sqlite ? NativeLibrary.Load(OperatingSystem.IsWindows() ? "winsqlite3.dll" : "libsqlite3.so.0",
                assembly, OperatingSystem.IsWindows() ? DllImportSearchPath.System32 : DllImportSearchPath.SafeDirectories) : 0);

        // WinSQLite uses stdcall on Windows x86. The platform default uses cdecl on Linux.
        [DllImport(Sqlite, EntryPoint = "sqlite3_open_v2", CallingConvention = CallingConvention.Winapi)]
        internal static extern int Open(byte[] path, out nint db, int flags, nint vfs);
        [DllImport(Sqlite, EntryPoint = "sqlite3_close", CallingConvention = CallingConvention.Winapi)]
        internal static extern int Close(nint db);
        [DllImport(Sqlite, EntryPoint = "sqlite3_exec", CallingConvention = CallingConvention.Winapi)]
        internal static extern int Exec(nint db, byte[] sql, nint callback, nint user, nint error);
        [DllImport(Sqlite, EntryPoint = "sqlite3_prepare_v2", CallingConvention = CallingConvention.Winapi)]
        internal static extern int Prepare(nint db, byte[] sql, int length, out nint statement, nint tail);
        [DllImport(Sqlite, EntryPoint = "sqlite3_finalize", CallingConvention = CallingConvention.Winapi)]
        internal static extern int Finalize(nint statement);
        [DllImport(Sqlite, EntryPoint = "sqlite3_reset", CallingConvention = CallingConvention.Winapi)]
        internal static extern int Reset(nint statement);
        [DllImport(Sqlite, EntryPoint = "sqlite3_step", CallingConvention = CallingConvention.Winapi)]
        internal static extern int Step(nint statement);
        [DllImport(Sqlite, EntryPoint = "sqlite3_errmsg", CallingConvention = CallingConvention.Winapi)]
        internal static extern nint Error(nint db);
        [DllImport(Sqlite, EntryPoint = "sqlite3_bind_int64", CallingConvention = CallingConvention.Winapi)]
        internal static extern int BindNumber(nint statement, int index, long value);
        [DllImport(Sqlite, EntryPoint = "sqlite3_bind_text", CallingConvention = CallingConvention.Winapi)]
        internal static extern int BindText(nint statement, int index, byte[] text, int length, nint destroy);
        [DllImport(Sqlite, EntryPoint = "sqlite3_column_int64", CallingConvention = CallingConvention.Winapi)]
        internal static extern long Number(nint statement, int index);
        [DllImport(Sqlite, EntryPoint = "sqlite3_column_text", CallingConvention = CallingConvention.Winapi)]
        internal static extern nint Text(nint statement, int index);
    }
}

public static class UsageCsv
{
    public static void Write(TextWriter writer, IEnumerable<UsagePoint> points)
    {
        writer.WriteLine("scope,identifier,download_bytes,upload_bytes,quality");
        foreach (var point in points)
        {
            var network = point.Category.StartsWith("n:", StringComparison.Ordinal);
            var identifier = point.Category.Length > 2 ? point.Category[2..] : "";
            // Prevent exported text from being interpreted as a spreadsheet formula.
            if (identifier.TrimStart().StartsWithAny('=', '+', '-', '@')) identifier = "'" + identifier;
            writer.WriteLine(FormattableString.Invariant(
                $"{(network ? "network" : "application")},\"{identifier.Replace("\"", "\"\"")}\",{point.Download},{point.Upload},{(int)point.Quality}"));
        }
    }

    private static bool StartsWithAny(this string value, char a, char b, char c, char d) =>
        value.Length > 0 && (value[0] == a || value[0] == b || value[0] == c || value[0] == d);
}
