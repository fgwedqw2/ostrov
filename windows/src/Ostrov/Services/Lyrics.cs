// Synced lyrics from lrclib.net, ported from the Linux version: only the cleaned-up title and
// artist are sent. A result has to be our song and match the track length within a few seconds;
// only slowed / sped-up uploads get line times stretched. Shift() moves lines earlier / later,
// Next() tries the next match, Reset() goes back. Choices are kept per track (lyrics.json).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Threading;
using Ostrov.Core;

namespace Ostrov.Services;

public static class Lyrics
{
    public record Line(double T, string S);
    record Cand(long Id, string Text, double Ratio, double Score);

    public static bool Enabled => Config.Bool("modules.lyrics", true) && Config.Bool("modules.music", true);
    public static List<Line> Lines { get; private set; } = new();
    public static bool HasLyrics => Lines.Count > 0;
    public static double Offset { get; private set; }      // seconds; > 0 shows lines earlier
    public static event Action? Changed;                     // lines or the hint changed

    static double scale = 1;
    static List<Cand> cands = new(), pool = new();
    static int idx, attempt;
    static string title = "", artist = "", hint = "";
    static bool busy;
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(10) };
    static readonly DispatcherTimer delay = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(1200) };
    static readonly DispatcherTimer hintTimer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(1500) };
    static JsonObject store = new();
    static string StoreFile => Path.Combine(Paths.Local, "lyrics.json");
    static string Key => (artist + " | " + title).ToLowerInvariant();

    public static void Start()
    {
        http.DefaultRequestHeaders.Add("Lrclib-Client", "Ostrov " + App.Version + " (Windows)");
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Ostrov/" + App.Version);
        try { if (File.Exists(StoreFile)) store = JsonNode.Parse(File.ReadAllText(StoreFile)) as JsonObject ?? new(); } catch { store = new(); }
        delay.Tick += (_, _) => { delay.Stop(); _ = Fetch(); };
        hintTimer.Tick += (_, _) => { hintTimer.Stop(); hint = ""; Changed?.Invoke(); };
        Media.Changed += () => { if (Media.Title != title || Media.Artist != artist) TrackChanged(); };
    }

    static void TrackChanged()
    {
        title = Media.Title; artist = Media.Artist;
        Lines = new(); scale = 1; attempt = 0; Offset = 0;
        cands = new(); pool = new(); idx = 0; hint = "";
        delay.Stop();
        if (title != "" && Enabled) delay.Start();
        Changed?.Invoke();
    }

    /// <summary>The line to show now (or a short hint after Shift / Next / Reset).</summary>
    public static string Current => hint != "" ? hint : LineAt(Media.Position);

    public static string LineAt(double pos)
    {
        if (Lines.Count == 0) return "";
        var p = pos / scale + 0.2 + Offset;
        var cur = "";
        foreach (var l in Lines) { if (l.T <= p) cur = l.S; else break; }
        return cur;
    }

    static void ShowHint(string s) { hint = s; hintTimer.Stop(); hintTimer.Start(); Changed?.Invoke(); }

    // ------------------------------------------------------------------ the query
    static readonly RegexOptions I = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static string CleanQuery(string t, string a)
    {
        var s = Regex.Replace(t ?? "", "[\uD800-\uDFFF]", " ");
        s = Regex.Replace(s, "[\u2600-\u27BF\uFE0F]", " ");
        s = Regex.Replace(s, @"[\(\[\{][^\)\]\}]*(slow|sped|speed|reverb|remix|bass|prod|edit|ultra|nightcore|8d|version|lyric|official|audio|video|mix|tiktok)[^\)\]\}]*[\)\]\}]", " ", I);
        s = Regex.Replace(s, @"\b(ultra |super )?(slowed|sped up|speed up|reverb|nightcore)\b.*$", " ", I);
        s = Regex.Replace(s, @"\bby\s+\S+\s*$", " ", I);
        s = Regex.Replace(s, @"\s[|｜]\s.*$", " ");
        if (attempt >= 2) s = Regex.Replace(s, @"(\S)[-–—](\S)", "$1 $2");
        s = Regex.Replace(s, @"\b(feat|ft)\.?\s", " ", I);
        s = Regex.Replace(s, @"[\(\)\[\]\{\}|_*""«»]", " ");
        if (!Regex.IsMatch(t ?? "", " [-–—] ") && !string.IsNullOrEmpty(a) && attempt == 0)
        {
            var ca = Regex.Replace(a, "[\uD800-\uDFFF]", " ");
            ca = Regex.Replace(ca, @"\b(official|music|records|topic)\b", " ", I);
            s = ca + " " + s;
        }
        s = Regex.Replace(s, " [-–—] ", " ");
        return Regex.Replace(s, @"\s+", " ").Trim();
    }

    static string SpeedKind(string t)
    {
        t = (t ?? "").ToLowerInvariant();
        if (Regex.IsMatch(t, "sped|speed ?up|nightcore")) return "fast";
        if (Regex.IsMatch(t, "slow|daycore")) return "slow";
        if (t.Contains("reverb")) return "reverb";
        return "";
    }

    static string NormName(string x)
    {
        var s = (x ?? "").ToLowerInvariant().Replace('ё', 'е');
        s = Regex.Replace(s, @"[\(\[\{][^\)\]\}]*[\)\]\}]", " ");
        s = Regex.Replace(s, @"\b(feat|ft)\.?\s.*$", " ", I);
        s = Regex.Replace(s, @"[^\p{L}\p{N}]+", " ");
        return Regex.Replace(s, @"\s+", " ").Trim();
    }

    // is this lrclib result really our song? (not just a song with the same word)
    static bool SameSong(string trackName, string artistName)
    {
        var keep = attempt; attempt = 2;
        var q = NormName(CleanQuery(title, artist));
        attempt = keep;
        string t = NormName(trackName), a = NormName(artistName);
        if (q == "" || t == "") return false;
        var aw = a.Split(' ');
        if (!q.Contains(' '))
        {
            var ours = NormName(artist).Split(' ').Where(w => w.Length >= 3);
            return t == q && ours.Any(w => aw.Contains(w));
        }
        if (t == q || a + " " + t == q || t + " " + a == q) return true;
        if (NormName(Regex.Replace(t, "^.*? [-–—] ", "")) == q) return true;
        if (q.EndsWith(" " + t))
        {
            var rest = q[..(q.Length - t.Length - 1)].Split(' ');
            if (rest.All(w => aw.Contains(w))) return true;
        }
        return t.Length >= 8 && q.StartsWith(t + " ");
    }

    // score lrclib results (lower is better), keep only plausible ones
    static List<Cand> Rank(JsonArray arr)
    {
        double len = Media.Length;
        var kind = SpeedKind(title);
        var remix = Regex.IsMatch(title, @"\b(remix|rmx|bootleg|flip|mashup|edit|cover|live)\b", I);
        var outList = new List<Cand>();
        for (var i = 0; i < arr.Count; i++)
        {
            if (arr[i] is not JsonObject r) continue;
            var synced = (string?)r["syncedLyrics"];
            if (string.IsNullOrEmpty(synced) || !SameSong((string?)r["trackName"] ?? "", (string?)r["artistName"] ?? "")) continue;
            var id = r["id"] is JsonValue iv && iv.TryGetValue<long>(out var l) ? l : i;
            var d = r["duration"] is JsonValue dv && dv.TryGetValue<double>(out var dd) ? dd : 0;
            if (len <= 0 || d <= 0) { outList.Add(new Cand(id, synced, 1, 200 + i)); continue; }
            double diff = Math.Abs(len - d), ratio = len / d;
            if (diff <= Math.Max(3, len * 0.02)) { outList.Add(new Cand(id, synced, 1, diff + i * 0.3)); continue; }
            if (kind != "")
            {
                var ok = kind == "fast" ? ratio is >= 0.6 and <= 0.97
                       : kind == "slow" ? ratio is >= 1.03 and <= 1.7
                       : ratio is >= 0.97 and <= 1.7;
                if (ok) { outList.Add(new Cand(id, synced, ratio, 50 + i + (SpeedKind((string?)r["trackName"] ?? "") != "" ? 20 : 0))); continue; }
            }
            if (diff <= 12) { outList.Add(new Cand(id, synced, 1, 100 + diff + i * 0.3)); continue; }
            if (!remix && ratio is >= 0.75 and <= 1.35)
                outList.Add(new Cand(id, synced, ratio, 150 + Math.Abs(Math.Log(ratio)) * 100 + i * 0.3));
        }
        return outList;
    }

    // ------------------------------------------------------------------ fetch
    static async Task Fetch()
    {
        if (title == "" || busy || !Enabled) return;
        // not a song: video files, voice messages ("today at 10:33 PM", artist "/")
        if (Regex.IsMatch(title, @"\.(mp4|mkv|webm|mov|avi|ogg|oga|opus|m4a|wav)$", I)) return;
        if (Regex.IsMatch(artist, @"^[\s/\-]*$") && Regex.IsMatch(title, @"\d{1,2}:\d{2}")) return;
        var forTitle = title;
        string body;
        busy = true;
        try { body = await http.GetStringAsync("https://lrclib.net/api/search?q=" + Uri.EscapeDataString(CleanQuery(title, artist))); }
        catch (Exception e) { Log.Warn("lyrics: " + e.Message); body = "[]"; }
        finally { busy = false; }
        if (forTitle != title) return;
        Got(body);
    }

    static void Got(string body)
    {
        JsonArray arr;
        try { arr = JsonNode.Parse(body) as JsonArray ?? new JsonArray(); } catch { arr = new JsonArray(); }
        var all = pool.Concat(Rank(arr).Select(c => c with { Score = c.Score + attempt * 0.5 })).OrderBy(c => c.Score).ToList();
        var seen = new HashSet<long>();
        var merged = all.Where(c => seen.Add(c.Id)).ToList();
        // nothing that matches the length well: also search by the title alone
        if (merged.Count == 0 || merged[0].Score >= 100)
        {
            var before = CleanQuery(title, artist);
            for (var t = attempt + 1; t <= 2; t++)
            {
                attempt = t;
                if (CleanQuery(title, artist) != before) { pool = merged; _ = Fetch(); return; }
            }
        }
        pool = new();
        if (merged.Count == 0) { Log.Info("lyrics: none for this track"); return; }
        cands = merged.Take(8).ToList();
        var i = 0;
        if (store[Key] is JsonObject saved)
        {
            var sid = saved["id"] is JsonValue v && v.TryGetValue<long>(out var x) ? x : -1;
            var j = cands.FindIndex(c => c.Id == sid);
            if (j >= 0) i = j;
            Offset = saved["off"] is JsonValue o && o.TryGetValue<double>(out var off) ? off : 0;
        }
        Apply(i);
    }

    static readonly Regex LrcLine = new(@"^\[(\d+):(\d+(?:\.\d+)?)\]\s*(.*)$");
    static void Apply(int i)
    {
        if (i < 0 || i >= cands.Count) return;
        var c = cands[i];
        var lines = new List<Line>();
        foreach (var raw in c.Text.Split('\n'))
        {
            var m = LrcLine.Match(raw.TrimEnd('\r'));
            if (m.Success)
                lines.Add(new Line(int.Parse(m.Groups[1].Value) * 60 + double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), m.Groups[3].Value.Trim()));
        }
        idx = i;
        scale = c.Ratio;
        Lines = lines.OrderBy(l => l.T).ToList();
        Log.Info($"lyrics: {Lines.Count} lines, variant {i + 1}/{cands.Count}");
        Changed?.Invoke();
    }

    // ------------------------------------------------------------------ adjust
    static string FmtOffset()
    {
        if (Math.Abs(Offset) < 0.01) return I18n.Tr("lyrics.noShift");
        var n = Math.Abs(Offset).ToString("0.0#", CultureInfo.InvariantCulture);
        if (I18n.Lang == "ru") n = n.Replace('.', ',');
        return I18n.Tr(Offset > 0 ? "lyrics.earlier" : "lyrics.later", ("n", n));
    }
    public static void Shift(double d)
    {
        if (!HasLyrics) return;
        Offset = Math.Clamp(Math.Round((Offset + d) * 100) / 100, -30, 30);
        ShowHint(FmtOffset());
        Save();
    }
    public static void Next()
    {
        if (!HasLyrics) return;
        if (cands.Count < 2) { ShowHint(I18n.Tr("lyrics.noOther")); return; }
        Apply((idx + 1) % cands.Count);
        ShowHint(I18n.Tr("lyrics.variant", ("i", idx + 1), ("n", cands.Count)));
        Save();
    }
    public static void Reset()
    {
        if (!HasLyrics) return;
        Offset = 0;
        Apply(0);
        ShowHint(I18n.Tr("lyrics.reset"));
        Save();
    }

    static void Save()
    {
        if (Math.Abs(Offset) < 0.01 && idx == 0) store.Remove(Key);
        else store[Key] = new JsonObject { ["off"] = Offset, ["id"] = idx < cands.Count ? cands[idx].Id : 0, ["at"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
        if (store.Count > 400)
        {
            var old = store.OrderBy(kv => kv.Value?["at"]?.GetValue<long>() ?? 0).Take(store.Count - 400).Select(kv => kv.Key).ToList();
            foreach (var k in old) store.Remove(k);
        }
        try { File.WriteAllText(StoreFile, store.ToJsonString() + "\n"); } catch { }
    }

    // ------------------------------------------------------------------ sample data for the self-test
    public static void Sample(params (double t, string s)[] lines)
    {
        title = Media.Title; artist = Media.Artist;
        Lines = lines.Select(l => new Line(l.t, l.s)).ToList();
        scale = 1; Offset = 0;
        Changed?.Invoke();
    }
}
