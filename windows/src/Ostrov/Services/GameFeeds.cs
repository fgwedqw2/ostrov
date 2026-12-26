// What Dota 2 and Counter-Strike 2 send through Game State Integration, turned into match state.
// The same rules as tools/gsi.py on Linux: a "live" state while a match is on, "idle" in the
// menu, one "end" per finished match (kept for today's record, a day runs 06:00 -> 06:00).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Ostrov.Core;

namespace Ostrov.Services;

public sealed record Today(int Games, int Wins, int Losses);

public sealed record DotaLive(string Hero, string Name, string? Img, int K, int D, int A, int Lh, int Dn, int Gpm, int Xpm, int Lvl,
    int Clock, string Team, int? Rk, string Rt, int? Ak, bool Alive, int Resp, bool Paused, int Rs, int Ds);

public sealed record DotaEnd(string Id, long Ts, bool Win, int Dur, string Hero, string Name, string? Img,
    int K, int D, int A, int Lh, int Dn, int Gpm, int Xpm, int Lvl, Today Today);

public sealed record CsLive(string Map, string Name, string Mode, string Team, int Us, int Them, int K, int D, int A, int Mvps, int Score,
    string Phase, string RPhase, string Rw, string Bomb, double? Boom, bool Alive, int Hp, int Money);

public sealed record CsEnd(string Id, long Ts, int Dur, string Map, string Name, string Mode, string Team, int Us, int Them,
    int K, int D, int A, int Mvps, int Score, bool? Win, bool Draw, Today Today);

static class J
{
    public static JsonObject Obj(JsonNode? n, string key) => n?[key] as JsonObject ?? new JsonObject();
    public static string Str(JsonNode? n, string key)
    {
        try { return n?[key] is JsonValue v ? v.ToString() : ""; } catch { return ""; }
    }
    public static double Num(JsonNode? n, string key, double fallback = 0)
    {
        if (n?[key] is not JsonValue v) return fallback;
        if (v.TryGetValue<double>(out var d)) return d;
        if (v.TryGetValue<string>(out var s) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
        if (v.TryGetValue<bool>(out var b)) return b ? 1 : 0;
        return fallback;
    }
    public static int Int(JsonNode? n, string key) => (int)Num(n, key);
    public static bool Bool(JsonNode? n, string key, bool fallback = false)
    {
        if (n?[key] is not JsonValue v) return fallback;
        if (v.TryGetValue<bool>(out var b)) return b;
        return Num(n, key, fallback ? 1 : 0) != 0;
    }
    public static bool Has(JsonNode? n, string key) => n is JsonObject o && o.ContainsKey(key);
}

/// <summary>Finished matches of one game (dota.json / cs2.json), for today's wins and losses.</summary>
public sealed class MatchLog
{
    readonly string file;
    public MatchLog(string name) => file = Path.Combine(Paths.Local, name);

    static DateOnly GameDay(long ts) => DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(ts).LocalDateTime.AddHours(-6));

    JsonArray Load()
    {
        try { return JsonNode.Parse(File.ReadAllText(file))?["matches"] as JsonArray ?? new JsonArray(); }
        catch { return new JsonArray(); }
    }

    public Today Today(JsonArray? all = null)
    {
        all ??= Load();
        var day = GameDay(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        int games = 0, wins = 0, losses = 0;
        foreach (var m in all)
        {
            if (m == null || GameDay((long)J.Num(m, "ts")) != day || m["win"] is not JsonValue w || !w.TryGetValue<bool>(out var win)) continue;
            games++;
            if (win) wins++;
            else if (!J.Bool(m, "draw")) losses++;
        }
        return new Today(games, wins, losses);
    }

    /// <summary>Keep a finished match; null if it was already there.</summary>
    public Today? Add(JsonObject match)
    {
        try
        {
            var all = Load();
            var id = J.Str(match, "id");
            if (all.Any(m => J.Str(m, "id") == id)) return null;
            all.Add(match);
            while (all.Count > 300) all.RemoveAt(0);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var tmp = file + ".part";
            File.WriteAllText(tmp, new JsonObject { ["matches"] = all }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, file, true);
            return Today(all);
        }
        catch (Exception e) { Log.Error("games: save " + file, e); return null; }
    }
}

// ------------------------------------------------------------------------------------- Dota 2
public sealed class DotaFeed
{
    static readonly Dictionary<string, string> Names = new()
    {
        ["antimage"] = "Anti-Mage", ["abyssal_underlord"] = "Underlord", ["centaur"] = "Centaur Warrunner",
        ["doom_bringer"] = "Doom", ["furion"] = "Nature's Prophet", ["life_stealer"] = "Lifestealer",
        ["magnataur"] = "Magnus", ["necrolyte"] = "Necrophos", ["nevermore"] = "Shadow Fiend",
        ["obsidian_destroyer"] = "Outworld Destroyer", ["queenofpain"] = "Queen of Pain",
        ["rattletrap"] = "Clockwerk", ["shredder"] = "Timbersaw", ["skeleton_king"] = "Wraith King",
        ["treant"] = "Treant Protector", ["wisp"] = "Io", ["windrunner"] = "Windranger", ["zuus"] = "Zeus",
        ["vengefulspirit"] = "Vengeful Spirit", ["keeper_of_the_light"] = "Keeper of the Light",
    };
    static readonly HashSet<string> LiveStates = new() { "DOTA_GAMERULES_STATE_PRE_GAME", "DOTA_GAMERULES_STATE_GAME_IN_PROGRESS" };
    static readonly Dictionary<string, string> Generic = new()
    {
        ["CHAT_MESSAGE_ROSHAN_KILL"] = "roshan_killed", ["CHAT_MESSAGE_AEGIS"] = "aegis_picked_up",
        ["CHAT_MESSAGE_AEGIS_STOLEN"] = "aegis_picked_up", ["CHAT_MESSAGE_DENIED_AEGIS"] = "aegis_denied",
    };
    const int RoshMax = 660, AegisTime = 300;
    const string Cdn = "https://cdn.cloudflare.steamstatic.com/apps/dota2/images/dota_react/heroes/{0}.png";
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public readonly MatchLog Log = new("dota.json");
    public Action<DotaLive>? OnLive;
    public Action? OnIdle;
    public Action<DotaEnd>? OnEnd;

    string id = "", hero = "";
    int maxClock;
    bool done;
    int? rk, ak;
    string rt = "";
    readonly HashSet<string> seen = new();
    readonly HashSet<string> fetching = new();
    object? last;
    JsonNode? lastPost;

    void Emit(object state)
    {
        if (Equals(state, last)) return;
        last = state;
        switch (state)
        {
            case DotaLive l: OnLive?.Invoke(l); break;
            case DotaEnd e: OnEnd?.Invoke(e); break;
            default: OnIdle?.Invoke(); break;
        }
    }

    static string HeroName(string s) => Names.TryGetValue(s, out var n) ? n
        : string.Join(" ", s.Split('_').Select(w => w is "of" or "the" ? w : w.Length > 0 ? char.ToUpperInvariant(w[0]) + w[1..] : w));

    string? HeroImg(string s)
    {
        if (s == "" || s.Contains('/') || s.Contains('\\') || s.Contains("..")) return null;
        var path = Path.Combine(Paths.Cache, "heroes", s + ".png");
        if (File.Exists(path)) return path;
        if (fetching.Add(s) && !Sounds.Muted)          // no downloads in the self-test
            _ = Task.Run(async () =>
            {
                try
                {
                    var data = await http.GetByteArrayAsync(string.Format(Cdn, s));
                    if (data.Length < 8 || data.Length > 2_000_000 || data[0] != 0x89 || data[1] != (byte)'P') return;
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    await File.WriteAllBytesAsync(path + ".part", data);
                    File.Move(path + ".part", path, true);
                    if (lastPost != null) Gsi.Post(() => Handle(lastPost));
                }
                catch { }
            });
        return null;
    }

    public void Handle(JsonNode d)
    {
        lastPost = d;
        var m = d["map"] as JsonObject;
        var p = J.Obj(d, "player");
        var h = J.Obj(d, "hero");
        var state = J.Str(m, "game_state");
        if (m == null || !J.Has(p, "kills") || J.Str(p, "activity") == "menu") { Emit("idle"); return; }
        var mid = J.Str(m, "matchid");
        if (id != mid || (done && LiveStates.Contains(state)))
        {
            id = mid; hero = ""; maxClock = 0; done = false; rk = ak = null; rt = ""; seen.Clear();
        }
        var clock = J.Int(m, "clock_time");
        maxClock = Math.Max(maxClock, clock);
        var shortName = J.Str(h, "name");
        if (shortName.StartsWith("npc_dota_hero_")) shortName = shortName["npc_dota_hero_".Length..];
        if (shortName != "") hero = shortName;
        var img = HeroImg(hero);
        var team = J.Str(p, "team_name");
        var name = hero != "" ? HeroName(hero) : "";
        int k = J.Int(p, "kills"), de = J.Int(p, "deaths"), a = J.Int(p, "assists"), lh = J.Int(p, "last_hits"), dn = J.Int(p, "denies");
        int gpm = J.Int(p, "gpm"), xpm = J.Int(p, "xpm"), lvl = J.Int(h, "level");

        var winTeam = J.Str(m, "win_team");
        if (state == "DOTA_GAMERULES_STATE_POST_GAME" && winTeam is "radiant" or "dire" && team != "")
        {
            if (!done)
            {
                done = true;
                var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var win = winTeam == team;
                var rec = new JsonObject
                {
                    ["id"] = mid, ["ts"] = ts, ["win"] = win, ["dur"] = maxClock, ["hero"] = hero, ["name"] = name,
                    ["k"] = k, ["d"] = de, ["a"] = a, ["lh"] = lh, ["dn"] = dn, ["gpm"] = gpm, ["xpm"] = xpm, ["lvl"] = lvl,
                };
                var today = (mid != "" && mid != "0" ? Log.Add(rec) : null) ?? Log.Today();
                Emit(new DotaEnd(mid, ts, win, maxClock, hero, name, img, k, de, a, lh, dn, gpm, xpm, lvl, today));
            }
            return;
        }
        if (!LiveStates.Contains(state)) { Emit("idle"); return; }
        Roshan(d, m, clock);
        Emit(new DotaLive(hero, name, img, k, de, a, lh, dn, gpm, xpm, lvl, clock, team, rk, rt, ak,
            J.Bool(h, "alive", true), J.Int(h, "respawn_seconds"), J.Bool(m, "paused"), J.Int(m, "radiant_score"), J.Int(m, "dire_score")));
    }

    void Roshan(JsonNode d, JsonObject m, int clock)
    {
        var offset = (int)J.Num(m, "game_time", clock) - clock;
        if (d["events"] is JsonArray events)
            foreach (var ev in events)
            {
                var kind = J.Str(ev, "event_type");
                JsonNode? extra = null;
                if (kind == "generic_event")
                {
                    try { extra = JsonNode.Parse(J.Str(ev, "data") is { Length: > 0 } s ? s : "{}"); } catch { extra = null; }
                    kind = Generic.TryGetValue(J.Str(extra, "type"), out var g) ? g : "";
                }
                var key = kind + "|" + J.Str(ev, "game_time");
                if (!seen.Add(key)) continue;
                var at = J.Int(ev, "game_time") - offset;
                if (kind == "roshan_killed")
                {
                    rk = at;
                    rt = J.Str(ev, "killed_by_team") is { Length: > 0 } t1 ? t1 : J.Str(ev, "team") is { Length: > 0 } t2 ? t2
                        : J.Int(extra, "playerid1") switch { 2 => "radiant", 3 => "dire", _ => "" };
                }
                else if (kind == "aegis_picked_up") ak = at;
                else if (kind == "aegis_denied") ak = null;
            }
        var rosh = d["roshan"];
        var rs = J.Str(m, "roshan_state") is { Length: > 0 } s1 ? s1 : J.Str(rosh, "state");
        if (rs == "alive" || (rosh?["alive"] is JsonValue av && av.TryGetValue<bool>(out var alive) && alive)) rk = null;
        if (rk != null && clock > rk + RoshMax) rk = null;
        if (ak != null && clock > ak + AegisTime) ak = null;
    }
}

// --------------------------------------------------------------------------------- CS2
public sealed class CsFeed
{
    const double BombTime = 40;                 // mp_c4timer
    static readonly HashSet<string> NoTeams = new() { "deathmatch", "gungameprogressive", "gungametrbomb", "training", "custom", "survival" };

    public readonly MatchLog Log = new("cs2.json");
    public Action<CsLive>? OnLive;
    public Action? OnIdle;
    public Action<CsEnd>? OnEnd;
    public Func<double> Now = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;

    string map = "", id = "", team = "";
    double start;
    bool done, seenLive, alive = true;
    int k, de, a, mvps, score, hp, money;
    double? boom;
    object? last;

    void Emit(object state)
    {
        if (Equals(state, last)) return;
        last = state;
        switch (state)
        {
            case CsLive l: OnLive?.Invoke(l); break;
            case CsEnd e: OnEnd?.Invoke(e); break;
            default: OnIdle?.Invoke(); break;
        }
    }

    /// <summary>de_mirage -> Mirage, workshop/123/aim_map -> Aim Map.</summary>
    public static string MapName(string raw)
    {
        raw = raw[(raw.LastIndexOf('/') + 1)..];
        foreach (var pre in new[] { "de_", "cs_", "ar_", "dm_", "gd_", "dz_" })
            if (raw.StartsWith(pre)) { raw = raw[pre.Length..]; break; }
        if (raw == "dust2") return "Dust II";
        return string.Join(" ", raw.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
    }

    public void Handle(JsonNode d)
    {
        var m = d["map"] as JsonObject;
        var p = d["player"] as JsonObject;
        var me = J.Str(J.Obj(d, "provider"), "steamid");
        if (m == null) { Emit("idle"); return; }
        var name = J.Str(m, "name");
        var mode = J.Str(m, "mode");
        var phase = J.Str(m, "phase");
        var ct = J.Int(J.Obj(m, "team_ct"), "score");
        var t = J.Int(J.Obj(m, "team_t"), "score");
        var rnd = J.Int(m, "round");
        var now = Now();
        // a new match: another map, or a fresh start on the same one after the last ended
        var fresh = phase == "warmup" || (rnd == 0 && ct == 0 && t == 0);
        if (map != name || (done && phase != "gameover" && fresh))
        {
            map = name; start = now; id = $"{name}-{(long)now}";
            team = ""; done = seenLive = false; alive = true; k = de = a = mvps = score = hp = money = 0; boom = null;
        }
        if (phase is "warmup" or "live" or "intermission") seenLive = true;    // never record a match we only saw the end of
        // "player" is whoever the camera follows: our own numbers only when it is us
        if (p != null && J.Str(p, "steamid") == me && me != "")
        {
            var st = J.Obj(p, "state");
            var ms = J.Obj(p, "match_stats");
            if (J.Str(p, "team") is "CT" or "T") team = J.Str(p, "team");
            k = J.Int(ms, "kills"); de = J.Int(ms, "deaths"); a = J.Int(ms, "assists");
            mvps = J.Int(ms, "mvps"); score = J.Int(ms, "score");
            hp = J.Int(st, "health"); money = J.Int(st, "money");
            alive = hp > 0;
        }
        else if (p != null) alive = false;      // watching someone else: we are dead
        if (team == "") { Emit("idle"); return; }   // spectating a match we don't play in
        var (us, them) = team == "CT" ? (ct, t) : (t, ct);
        var pretty = MapName(name);

        if (phase == "gameover")
        {
            if (!done && seenLive)
            {
                done = true;
                var teams = !NoTeams.Contains(mode);
                bool? win = teams ? us > them : null;
                var draw = teams && us == them;
                var ts = (long)now;
                var dur = (int)(now - start);
                var rec = new JsonObject
                {
                    ["id"] = id, ["ts"] = ts, ["dur"] = dur, ["map"] = name, ["name"] = pretty, ["mode"] = mode, ["team"] = team,
                    ["us"] = us, ["them"] = them, ["k"] = k, ["d"] = de, ["a"] = a, ["mvps"] = mvps, ["score"] = score,
                    ["win"] = win, ["draw"] = draw,
                };
                var today = Log.Add(rec) ?? Log.Today();
                Emit(new CsEnd(id, ts, dur, name, pretty, mode, team, us, them, k, de, a, mvps, score, win, draw, today));
            }
            return;
        }

        var r = J.Obj(d, "round");
        var bomb = J.Str(r, "bomb");
        if (bomb == "planted")
        {
            if (boom == null)
            {
                var left = BombTime;
                var pc = J.Obj(d, "phase_countdowns");
                if (J.Str(pc, "phase") == "bomb") left = Math.Clamp(J.Num(pc, "phase_ends_in", BombTime), 0, BombTime);
                boom = Math.Round(now + left, 1);
            }
        }
        else boom = null;
        Emit(new CsLive(name, pretty, mode, team, us, them, k, de, a, mvps, score, phase, J.Str(r, "phase"), J.Str(r, "win_team"),
            bomb, boom, alive, hp, money));
    }
}
