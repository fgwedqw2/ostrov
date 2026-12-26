// Live match state the island shows, fed by Gsi: Dota 2 (hero, K/D/A, clock, respawn, Roshan and
// Aegis timers) and Counter-Strike 2 (score, K/D/A, buy time, health, bomb). Pops for the moments
// worth a glance; a result card when a match ends. Ported from services/Dota.qml and Cs2.qml.
using System;
using System.Windows.Media;
using System.Windows.Threading;
using Ostrov.Core;

namespace Ostrov.Services;

public static class Dota
{
    public static DotaLive? Match { get; private set; }
    public static DotaEnd? Result { get; private set; }
    public static Today Today { get; private set; } = new(0, 0, 0);
    public static bool Live => Match != null && stale.IsEnabled;
    public static event Action? Changed;
    public static readonly Color RoshColor = Theme.Hex("#ff9f0a"), AegisColor = Theme.Hex("#ffd60a");

    static readonly DispatcherTimer stale = new() { Interval = TimeSpan.FromSeconds(45) };       // heartbeat every 30 s
    static readonly DispatcherTimer resultTimer = new() { Interval = TimeSpan.FromSeconds(9) };
    static DateTime respawnAt;

    public static void Start()
    {
        stale.Tick += (_, _) => { stale.Stop(); Changed?.Invoke(); };
        resultTimer.Tick += (_, _) => { resultTimer.Stop(); Result = null; Changed?.Invoke(); };
        var f = Gsi.DotaFeed;
        f.OnLive = OnLive;
        f.OnIdle = () => { Match = null; Changed?.Invoke(); };
        f.OnEnd = e => { Match = null; Result = e; Today = e.Today; Changed?.Invoke(); };
        Today = f.Log.Today();
    }

    public static void ShowResult() { resultTimer.Stop(); resultTimer.Start(); }
    public static void PauseResult() => resultTimer.Stop();
    public static void DismissResult() { resultTimer.Stop(); Result = null; Changed?.Invoke(); }

    public static int Respawn => Match is { Alive: false } ? Math.Max(0, (int)Math.Ceiling((respawnAt - DateTime.Now).TotalSeconds)) : 0;
    public static int RoshMin => Match?.Rk is int rk ? rk + 480 - Match.Clock : -9999;
    public static int RoshMax => Match?.Rk is int rk ? rk + 660 - Match.Clock : -9999;
    public static int AegisLeft => Match?.Ak is int ak ? ak + 300 - Match.Clock : -9999;
    public static string Team(string t) => t == "radiant" ? I18n.Tr("dota.radiant") : t == "dire" ? I18n.Tr("dota.dire") : "";

    public static string Clock(int s)
    {
        var neg = s < 0; s = Math.Abs(s);
        return (neg ? "−" : "") + s / 60 + ":" + (s % 60).ToString("00");
    }

    static void OnLive(DotaLive x)
    {
        var m = Match;
        if (m == null || m.Alive != x.Alive || m.Resp != x.Resp) respawnAt = DateTime.Now.AddSeconds(x.Resp);
        if (m is { Alive: false } && x.Alive)
            Pops.ShowGame("\ue3d0", Theme.Hex("#30d158"), I18n.Tr("dota.respawned"), I18n.Tr("dota.toBattle", ("hero", x.Name)), x.Img);
        if (x.Rk != null && (m == null || m.Rk != x.Rk))
            Pops.ShowGame("\ue916", RoshColor, I18n.Tr("dota.roshKilled"),
                (x.Rt != "" ? Team(x.Rt) + "  ·  " : "") + I18n.Tr("dota.roshRespawn", ("a", Clock(x.Rk.Value + 480)), ("b", Clock(x.Rk.Value + 660))));
        else if (m != null && x.Rk is int rk && m.Rk == rk && m.Clock < rk + 480 && x.Clock >= rk + 480)
            Pops.ShowGame("\ue916", RoshColor, I18n.Tr("dota.roshMaybe"), I18n.Tr("dota.windowUntil", ("t", Clock(rk + 660))));
        if (x.Ak != null && (m == null || m.Ak != x.Ak))
            Pops.ShowGame("\ue40a", AegisColor, I18n.Tr("dota.aegis"), I18n.Tr("dota.aegisBurns", ("t", Clock(x.Ak.Value + 300))));
        Match = x;
        Result = null;
        stale.Stop(); stale.Start();
        Changed?.Invoke();
    }

    // ------------------------------------------------------------------ self-test
    public static void Sample(DotaLive? live, DotaEnd? end = null, int respawn = 0)
    {
        Match = live; Result = end;
        if (end != null) Today = end.Today;
        respawnAt = DateTime.Now.AddSeconds(respawn + 0.9);
        if (live != null) { stale.Stop(); stale.Start(); } else stale.Stop();
        Changed?.Invoke();
    }
}

public static class Cs2
{
    public static CsLive? Match { get; private set; }
    public static CsEnd? Result { get; private set; }
    public static Today Today { get; private set; } = new(0, 0, 0);
    public static bool Live => Match != null && stale.IsEnabled;
    public static event Action? Changed;
    public static readonly Color CtColor = Theme.Hex("#8db4ff"), TColor = Theme.Hex("#f0b257");
    public static Func<double> Now = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;

    static readonly DispatcherTimer stale = new() { Interval = TimeSpan.FromSeconds(45) };
    static readonly DispatcherTimer resultTimer = new() { Interval = TimeSpan.FromSeconds(9) };

    public static void Start()
    {
        stale.Tick += (_, _) => { stale.Stop(); Changed?.Invoke(); };
        resultTimer.Tick += (_, _) => { resultTimer.Stop(); Result = null; Changed?.Invoke(); };
        var f = Gsi.CsFeed;
        f.OnLive = OnLive;
        f.OnIdle = () => { Match = null; Changed?.Invoke(); };
        f.OnEnd = e => { Match = null; Result = e; Today = e.Today; Changed?.Invoke(); };
        Today = f.Log.Today();
    }

    public static void ShowResult() { resultTimer.Stop(); resultTimer.Start(); }
    public static void PauseResult() => resultTimer.Stop();
    public static void DismissResult() { resultTimer.Stop(); Result = null; Changed?.Invoke(); }

    public static Color TeamColor(string? t) => t == "CT" ? CtColor : TColor;
    /// <summary>Seconds to the explosion while the bomb is planted, else -1.</summary>
    public static int BombLeft => Match is { Bomb: "planted", Boom: double b } ? Math.Max(0, (int)Math.Ceiling(b - Now())) : -1;
    public static string Money(int n) => "$" + n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ");
    public static string ModeName(string m)
    {
        var s = I18n.Tr("cs2.modes." + m);
        return s == "cs2.modes." + m ? m : s;
    }

    static void OnLive(CsLive x)
    {
        var m = Match;
        if (x is { Bomb: "planted", Boom: double boom } && m?.Bomb != "planted")
            Pops.ShowGame("\uee0a", Theme.Hex("#ff453a"), I18n.Tr("cs2.planted"), I18n.Tr("cs2.boomIn", ("n", Math.Max(0, (int)Math.Round(boom - Now())))));
        if (x.RPhase == "over" && x.Rw != "" && m?.RPhase != "over")
        {
            var won = x.Rw == x.Team;
            var how = x.Bomb == "defused" ? I18n.Tr("cs2.defused") : x.Bomb == "exploded" ? I18n.Tr("cs2.exploded") : "";
            Pops.ShowGame(won ? "\ue67e" : "\ue4f8", Theme.Hex(won ? "#30d158" : "#ff453a"), I18n.Tr(won ? "cs2.roundWon" : "cs2.roundLost"),
                $"{x.Us} : {x.Them}" + (how != "" ? "  ·  " + how : ""));
        }
        Match = x;
        Result = null;
        stale.Stop(); stale.Start();
        Changed?.Invoke();
    }

    // ------------------------------------------------------------------ self-test
    public static void Sample(CsLive? live, CsEnd? end = null)
    {
        Match = live; Result = end;
        if (end != null) Today = end.Today;
        if (live != null) { stale.Stop(); stale.Start(); } else stale.Stop();
        Changed?.Invoke();
    }
}
