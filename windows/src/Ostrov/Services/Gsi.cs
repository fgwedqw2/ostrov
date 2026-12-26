// Game State Integration for Dota 2 and Counter-Strike 2. Both games post their state to
// http://127.0.0.1:PORT/ as told by gamestate_integration_ostrov.cfg, which is written into every
// install found through Steam's library list. A small HTTP reader on a loopback TcpListener (no
// http.sys, so no admin rights and no firewall prompt) takes the posts that carry our token and
// hands them to the game feeds on the UI thread. One port and one token for both games.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Ostrov.Core;

namespace Ostrov.Services;

public static class Gsi
{
    public static readonly DotaFeed DotaFeed = new();
    public static readonly CsFeed CsFeed = new();
    public static bool DotaOn => Config.Bool("modules.games", true) && Config.Bool("games.dota", true);
    public static bool Cs2On => Config.Bool("modules.games", true) && Config.Bool("games.cs2", true);
    public static string Token => Config.Str("games.token");
    public static int Port => (int)Config.Num("games.port", 53742);
    /// <summary>Installs found per game: -1 not checked yet, 0 none.</summary>
    public static readonly Dictionary<string, int> Installs = new() { ["dota"] = -1, ["cs2"] = -1 };
    public static bool Listening { get; private set; }
    public static event Action? Changed;

    static TcpListener? listener;
    static int listenPort;
    static CancellationTokenSource? cts;
    static Dispatcher? ui;
    static readonly DispatcherTimer retry = new() { Interval = TimeSpan.FromSeconds(10) };

    public static void Start()
    {
        ui = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        retry.Tick += (_, _) => { retry.Stop(); Apply(); };
        Config.Changed += key => { if (key.StartsWith("games") || key.StartsWith("modules")) ui.BeginInvoke(Apply); };
        Apply();
    }

    /// <summary>Run on the UI thread.</summary>
    public static void Post(Action a) => (ui ?? Dispatcher.CurrentDispatcher).BeginInvoke(a);

    static void Apply()
    {
        if (!DotaOn && !Cs2On) { Stop(); Changed?.Invoke(); return; }
        if (Token == "") { Config.Set("games.token", "ostrov-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant()); return; }   // comes back here
        WriteFiles();
        if (listener == null || listenPort != Port) Listen();
        Changed?.Invoke();
    }

    // ------------------------------------------------------------------ GSI files
    static readonly (string game, string dir, string sub, string[] data)[] Games =
    {
        ("dota", @"steamapps\common\dota 2 beta\game\dota\cfg", "gamestate_integration", new[] { "provider", "map", "player", "hero", "events", "roshan" }),
        ("cs2", @"steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg", "", new[] { "provider", "map", "round", "player_id", "player_state", "player_match_stats", "phase_countdowns" }),
    };

    /// <summary>Steam and every library in its libraryfolders.vdf (OSTROV_STEAM replaces Steam, for the self-test).</summary>
    static List<string> Libraries()
    {
        var roots = new List<string>();
        var test = Environment.GetEnvironmentVariable("OSTROV_STEAM");
        if (!string.IsNullOrEmpty(test)) roots.Add(test);
        else
        {
            try { if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) is string s) roots.Add(s.Replace('/', '\\')); } catch { }
            try { if (Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) is string s) roots.Add(s); } catch { }
            roots.Add(@"C:\Program Files (x86)\Steam");
        }
        var libs = new List<string>();
        foreach (var r in roots)
        {
            if (Directory.Exists(Path.Combine(r, "steamapps"))) libs.Add(r);
            foreach (var vdf in new[] { Path.Combine(r, "steamapps", "libraryfolders.vdf"), Path.Combine(r, "config", "libraryfolders.vdf") })
            {
                try
                {
                    if (!File.Exists(vdf)) continue;
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\""))
                        libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                }
                catch { }
            }
        }
        return libs.Select(l => { try { return Path.GetFullPath(l).TrimEnd('\\'); } catch { return l; } })
                   .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    static IEnumerable<string> Folders(string game)
    {
        var g = Games.First(x => x.game == game);
        foreach (var lib in Libraries())
        {
            var d = Path.Combine(lib, g.dir);
            if (Directory.Exists(d)) yield return g.sub == "" ? d : Path.Combine(d, g.sub);
        }
    }

    static string FileText(string game)
    {
        var g = Games.First(x => x.game == game);
        var sb = new StringBuilder();
        sb.Append("\"ostrov\"\n{\n");
        sb.Append($"  \"uri\" \"http://127.0.0.1:{Port}/\"\n  \"timeout\" \"5.0\"\n  \"buffer\" \"0.1\"\n  \"throttle\" \"0.5\"\n  \"heartbeat\" \"30.0\"\n");
        sb.Append($"  \"auth\"\n  {{\n    \"token\" \"{Token}\"\n  }}\n  \"data\"\n  {{\n");
        foreach (var k in g.data) sb.Append($"    \"{k}\" \"1\"\n");
        sb.Append("  }\n}\n");
        return sb.ToString();
    }

    /// <summary>Write (or update) the file into every install of the games turned on.</summary>
    public static void WriteFiles()
    {
        if (!Regex.IsMatch(Token, "^[A-Za-z0-9-]+$")) return;
        foreach (var (game, on) in new[] { ("dota", DotaOn), ("cs2", Cs2On) })
        {
            if (!on) continue;
            var n = 0;
            foreach (var dir in Folders(game))
            {
                n++;
                var f = Path.Combine(dir, "gamestate_integration_ostrov.cfg");
                var text = FileText(game);
                try
                {
                    if (File.Exists(f) && File.ReadAllText(f) == text) continue;
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(f, text);
                    Log.Info($"gsi: written {game} {f}");
                }
                catch (Exception e) { Log.Error("gsi: write " + f, e); }
            }
            Installs[game] = n;
        }
    }

    public static void RemoveFiles(string game)
    {
        foreach (var dir in Folders(game))
        {
            var f = Path.Combine(dir, "gamestate_integration_ostrov.cfg");
            try { if (File.Exists(f)) { File.Delete(f); Log.Info($"gsi: removed {game} {f}"); } }
            catch (Exception e) { Log.Error("gsi: remove " + f, e); }
        }
        Installs[game] = 0;
        Changed?.Invoke();
    }

    public static void Reinstall() { WriteFiles(); Changed?.Invoke(); }

    // ------------------------------------------------------------------ listener
    static void Stop()
    {
        cts?.Cancel();
        try { listener?.Stop(); } catch { }
        listener = null;
        Listening = false;
    }

    static void Listen()
    {
        Stop();
        listenPort = Port;
        try
        {
            listener = new TcpListener(IPAddress.Loopback, listenPort);
            listener.Start();
            Listening = true;
            cts = new CancellationTokenSource();
            var l = listener; var token = cts.Token;
            _ = Task.Run(() => Accept(l, token));
            Log.Info($"gsi: listening on 127.0.0.1:{listenPort}");
        }
        catch (Exception e)
        {
            Log.Warn($"gsi: port {listenPort} busy ({e.Message}), trying again in 10 s");
            listener = null;
            Listening = false;
            retry.Start();
        }
    }

    static async Task Accept(TcpListener l, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            TcpClient c;
            try { c = await l.AcceptTcpClientAsync(stop); }
            catch { return; }
            _ = Task.Run(() => Serve(c, stop));
        }
    }

    static readonly byte[] Ok = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 0\r\n\r\n");

    // just enough HTTP/1.1 for the games: POST with Content-Length, keep-alive
    static async Task Serve(TcpClient c, CancellationToken stop)
    {
        using var _ = c;
        try
        {
            var s = c.GetStream();
            var buf = new byte[64 * 1024];
            var have = 0;
            while (!stop.IsCancellationRequested)
            {
                using var idle = CancellationTokenSource.CreateLinkedTokenSource(stop);
                idle.CancelAfter(TimeSpan.FromSeconds(90));
                int end;
                while ((end = IndexOf(buf, have, "\r\n\r\n"u8)) < 0)
                {
                    if (have == buf.Length) return;                  // headers too big
                    var n = await s.ReadAsync(buf.AsMemory(have), idle.Token);
                    if (n == 0) return;
                    have += n;
                }
                var head = Encoding.ASCII.GetString(buf, 0, end);
                var length = 0;
                var close = false;
                foreach (var line in head.Split("\r\n").Skip(1))
                {
                    var i = line.IndexOf(':');
                    if (i < 0) continue;
                    var name = line[..i].Trim();
                    var value = line[(i + 1)..].Trim();
                    if (name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) int.TryParse(value, out length);
                    if (name.Equals("Connection", StringComparison.OrdinalIgnoreCase) && value.Equals("close", StringComparison.OrdinalIgnoreCase)) close = true;
                }
                if (length < 0 || length > 4_000_000) return;
                var bodyStart = end + 4;
                var body = new byte[length];
                var got = Math.Min(length, have - bodyStart);
                Array.Copy(buf, bodyStart, body, 0, got);
                while (got < length)
                {
                    var n = await s.ReadAsync(body.AsMemory(got), idle.Token);
                    if (n == 0) return;
                    got += n;
                }
                // whatever came after this request stays for the next one
                var rest = Math.Max(0, have - bodyStart - length);
                if (rest > 0) Array.Copy(buf, bodyStart + length, buf, 0, rest);
                have = rest;
                Take(body);
                await s.WriteAsync(Ok, idle.Token);
                if (close) return;
            }
        }
        catch { }
    }

    static int IndexOf(byte[] buf, int len, ReadOnlySpan<byte> what) => buf.AsSpan(0, len).IndexOf(what);

    /// <summary>A post from a game: check the token, then hand it to its feed on the UI thread.</summary>
    public static void Take(byte[] body)
    {
        JsonNode? d;
        try { d = JsonNode.Parse(body); } catch { return; }
        if (d is not JsonObject o) return;
        var tok = J.Str(J.Obj(o, "auth"), "token");
        var want = Token;
        if (want == "" || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(tok), Encoding.UTF8.GetBytes(want))) return;
        o.Remove("auth");
        var appid = J.Int(J.Obj(o, "provider"), "appid");
        if (Environment.GetEnvironmentVariable("OSTROV_GSI_DEBUG") is { Length: > 0 })
            try { File.WriteAllText(Path.Combine(Paths.Local, $"gsi-last-{appid}.json"), o.ToJsonString()); } catch { }
        Post(() =>
        {
            try
            {
                if (appid == 730) { if (Cs2On) CsFeed.Handle(o); }
                else if (DotaOn) DotaFeed.Handle(o);
            }
            catch (Exception e) { Log.Error("gsi: handle", e); }
        });
    }
}
