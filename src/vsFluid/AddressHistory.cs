using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using VsFluid.Core;

namespace VsFluid;

internal sealed record Visit(string Url, string Title, int Hits, DateTimeOffset Last);
internal sealed record Suggestion(Visit Visit, string? Completion);

internal sealed class AddressHistory
{
    readonly List<Visit> visits = new();
    readonly string file;
    readonly string profile;
    bool cleared;
    bool loaded;
    Task writer = Task.CompletedTask;
    internal AddressHistory(string directory)
    {
        file = Path.Combine(directory, "autocomplete.json");
        profile = Path.Combine(directory,"Personal","EBWebView","WV2Profile_personal","History");
    }

    internal async Task Load()
    {
        if (loaded) return;
        loaded = true;
        bool seed = !File.Exists(file);
        try
        {
            var saved = await Task.Run(() => seed ? WebHistory.Read(profile) :
                JsonSerializer.Deserialize<Visit[]>(File.ReadAllBytes(file)) ?? []);
            if (cleared) return;
            foreach (var v in saved)
                if (v != null && v.Url != null) Add(v.Url, v.Title, v.Hits, v.Last);
            if (seed || visits.Count > saved.Length) Save();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or
            DllNotFoundException or EntryPointNotFoundException) { /* New visits still work. */ }
    }

    internal static string? SafeUrl(string raw)
    {
        try
        {
            var uri = new Uri(AddressRouter.ValidateUrl(raw));
            return uri.Query.Length > 0 || uri.Fragment.Length > 0 || Encoding.UTF8.GetByteCount(uri.AbsolutePath) > 512
                ? uri.GetLeftPart(UriPartial.Authority) + "/" : uri.AbsoluteUri;
        }
        catch (ArgumentException) { return null; }
    }

    void Add(string raw, string? title, int hits, DateTimeOffset last)
    {
        string? url = SafeUrl(raw);
        if (url == null) return;
        var prior = visits.FirstOrDefault(v => v.Url == url);
        string label = url == raw && !string.IsNullOrWhiteSpace(title)
            ? new string(title.Where(c => !char.IsControl(c)).Take(160).ToArray()) : "";
        if (prior != null)
        {
            visits.Remove(prior);
            if (label == "" || prior.Last > last) label = prior.Title;
            if (prior.Last > last) last = prior.Last;
        }
        visits.Add(new Visit(url, label, Math.Min(100000, Math.Clamp(hits,1,100000) + (prior?.Hits ?? 0)), last));
        if (visits.Count > 500) visits.Remove(visits.MinBy(v => v.Last)!);
    }

    internal void Record(string url, string title)
    {
        if (!App.Preferences.AddressHistory) return;
        Add(url, title, 1, DateTimeOffset.UtcNow);
        Save();
    }

    internal Suggestion[] Find(string input)
    {
        if (!App.Preferences.AddressHistory || string.IsNullOrWhiteSpace(input)) return [];
        string query = input.Trim();
        var now = DateTimeOffset.UtcNow;
        bool scheme = query.Contains(':');
        // Keep only the five displayed visits. Allocate completion strings after ranking.
        Span<(int Index, int Prefix, double Score)> best = stackalloc (int, int, double)[5];
        int count = 0;
        for (int i = 0; i < visits.Count; i++)
        {
            var visit = visits[i];
            string url = visit.Url;
            int hostStart = url.IndexOf("://",StringComparison.Ordinal)+3;
            var host = url.AsSpan(hostStart);
            int prefix = scheme && url.StartsWith(query,StringComparison.OrdinalIgnoreCase) ? 0 :
                host.StartsWith(query,StringComparison.OrdinalIgnoreCase) ? hostStart :
                host.StartsWith("www.",StringComparison.OrdinalIgnoreCase) && host[4..].StartsWith(query,StringComparison.OrdinalIgnoreCase) ? hostStart+4 : -1;
            if (prefix < 0 && !host.Contains(query,StringComparison.OrdinalIgnoreCase) &&
                !visit.Title.Contains(query,StringComparison.OrdinalIgnoreCase)) continue;
            var score = (prefix < 0 ? 0 : 100) + Math.Log2(1 + visit.Hits) +
                5 / (1 + Math.Max(0,(now - visit.Last).TotalDays) / 7);
            int pos = count;
            while (pos > 0)
            {
                var prev = best[pos-1];
                if (prev.Score > score || (prev.Score == score && visits[prev.Index].Last >= visit.Last)) break;
                if (pos < best.Length) best[pos] = prev;
                pos--;
            }
            if (pos == best.Length) continue;
            best[pos] = (i, prefix, score);
            if (count < best.Length) count++;
        }
        if (count == 0) return [];
        var matches = new Suggestion[count];
        for (int i = 0; i < count; i++)
        {
            var (index, prefix, _) = best[i];
            var visit = visits[index];
            matches[i] = new Suggestion(visit, prefix < 0 ? null : visit.Url[prefix..]);
        }
        return matches;
    }
    internal Task Clear()
    {
        cleared = true;
        visits.Clear();
        Save();
        return writer;
    }

    void Save()
    {
        var snapshot = visits.ToArray();
        writer = writer.ContinueWith(_ =>
        {
            var temp = file + "." + Environment.ProcessId + ".tmp";
            try
            {
                File.WriteAllBytes(temp,JsonSerializer.SerializeToUtf8Bytes(snapshot));
                File.Move(temp,file,true);
            }
            finally { File.Delete(temp); }
        }, TaskScheduler.Default);
    }

    internal void Flush()
    {
        try { writer.GetAwaiter().GetResult(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}

// Windows ships SQLite. Read the browser's named Personal profile only, once, before indexing new visits.
internal static class WebHistory
{
    [DllImport("winsqlite3")] static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out IntPtr db, int flags, IntPtr vfs);
    [DllImport("winsqlite3")] static extern int sqlite3_prepare_v2(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int length, out IntPtr stmt, IntPtr tail);
    [DllImport("winsqlite3")] static extern int sqlite3_step(IntPtr stmt);
    [DllImport("winsqlite3")] static extern IntPtr sqlite3_column_text16(IntPtr stmt, int index);
    [DllImport("winsqlite3")] static extern long sqlite3_column_int64(IntPtr stmt, int index);
    [DllImport("winsqlite3")] static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport("winsqlite3")] static extern int sqlite3_close(IntPtr db);
    internal static Visit[] Read(string path)
    {
        if (!File.Exists(path)) return [];
        IntPtr db = default, stmt = default;
        try
        {
            const string sql = "SELECT url,substr(title,1,160),visit_count,last_visit_time FROM urls WHERE hidden=0 AND visit_count>0 AND length(url)<=8192 ORDER BY last_visit_time DESC LIMIT 500";
            if (sqlite3_open_v2(path,out db,1,IntPtr.Zero)!=0 || sqlite3_prepare_v2(db,sql,-1,out stmt,IntPtr.Zero)!=0)
                throw new IOException("Personal history unavailable");
            var rows = new List<Visit>();
            int result;
            while ((result = sqlite3_step(stmt)) == 100)
            {
                var stamp = sqlite3_column_int64(stmt,3);
                if (stamp <= 0 || stamp > DateTime.UtcNow.ToFileTimeUtc()/10) continue;
                rows.Add(new Visit(Marshal.PtrToStringUni(sqlite3_column_text16(stmt,0)) ?? "",
                    Marshal.PtrToStringUni(sqlite3_column_text16(stmt,1)) ?? "",
                    (int)Math.Clamp(sqlite3_column_int64(stmt,2),1,100000), DateTimeOffset.FromFileTime(stamp*10)));
            }
            if (result != 101) throw new IOException("Personal history busy");
            return rows.ToArray();
        }
        finally
        {
            if (stmt != IntPtr.Zero) sqlite3_finalize(stmt);
            if (db != IntPtr.Zero) sqlite3_close(db);
        }
    }
}
