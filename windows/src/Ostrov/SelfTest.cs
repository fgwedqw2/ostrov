// Ostrov.exe --selftest <dir>: shows the island with sample data, saves each page as PNG
// (on a sample wallpaper, so translucency shows) and exits. Used by CI on a real Windows.
// Settings go to <dir>/home, never to the user's own. Nothing is fetched from the network.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ostrov.Core;
using Ostrov.Island;
using Ostrov.Panels;
using Ostrov.Services;
using Ostrov.Settings;

namespace Ostrov;

public static class SelfTest
{
    public static async Task Run(IslandWindow island, string dir)
    {
        var results = new List<string>();
        var ok = true;
        try
        {
            Directory.CreateDirectory(dir);
            Levels.SamplePeak = () => 0.8;
            Store.Set("weatherShownDay", DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));   // no morning card in the shots
            // which font families Windows sees in the app, and whether the icon fonts have their glyphs
            foreach (var fam in Fonts.GetFontFamilies(new Uri("pack://application:,,,/"), "./Assets/Fonts/"))
                results.Add("font " + string.Join("/", fam.FamilyNames.Values));
            foreach (var (name, fam) in new[] { ("Icons", Theme.Icons), ("IconsBold", Theme.IconsBold), ("Font", Theme.Font), ("Display", Theme.Display) })
            {
                var has = fam.GetTypefaces().Any(tf => tf.TryGetGlyphTypeface(out var gt) && gt.CharacterToGlyphMap.ContainsKey(name.StartsWith("Icons") ? 0xe4f6 : 'A'));
                ok &= has;
                results.Add((has ? "ok   " : "FAIL ") + "glyphs " + name);
            }
            ok &= await GsiTest(dir, results);
            ok &= await IdentityTest(dir, results);
            var cover = SampleCover();
            await Task.Delay(800);
            foreach (var lang in new[] { "ru", "en" })
            {
                Config.Set("language", lang, save: false);
                foreach (var shot in Shots(island, cover))
                {
                    shot.Setup();
                    await Task.Delay(1000);                // springs and fades settle
                    var file = Path.Combine(dir, $"{lang}-{shot.Name}.png");
                    Save(island, file);
                    var line = $"{lang}-{shot.Name}: mode={island.Mode} pill={island.PillSize.Width:0}x{island.PillSize.Height:0}";
                    var good = island.Mode == shot.Mode;
                    ok &= good;
                    results.Add((good ? "ok   " : "FAIL ") + line + (good ? "" : $" (want {shot.Mode})"));
                }
                Timers.Stop(); Timers.Dismiss(); Pops.Dismiss(); Notifs.Close();
                Dota.Sample(null); Cs2.Sample(null);
                island.ResetState();
                await Windows(dir, lang, island, results);
            }
        }
        catch (Exception e)
        {
            ok = false;
            results.Add("FAIL " + e);
            Log.Error("selftest", e);
        }
        File.WriteAllLines(Path.Combine(dir, "results.txt"), results);
        foreach (var line in results) Console.WriteLine(line);
        Application.Current.Shutdown(ok ? 0 : 1);
    }

    sealed record Shot(string Name, string Mode, Action Setup);

    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("2e941141-7f97-4756-ba1d-9decde894a3d"),
     System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    interface IApplicationActivationManager
    {
        void ActivateApplication([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string appUserModelId,
            [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string arguments, int options, out uint processId);
    }
    [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
    class ApplicationActivationManager { }

    // Ostrov.exe --identity-probe FILE, started by IdentityTest: what a fresh copy gets from Windows
    public static void Probe(string file)
    {
        var lines = new List<string> { "identity=" + (Identity.Current ?? "none") };
        try { lines.Add("access=" + global::Windows.UI.Notifications.Management.UserNotificationListener.Current.GetAccessStatus()); }
        catch (Exception e) { lines.Add($"access=error 0x{e.HResult:X8} {e.Message.Trim()}"); }
        // writes to AppData must land in the real AppData (no package virtualization: config stays where it was)
        try
        {
            var probe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ostrov-identity-probe.txt");
            File.WriteAllText(probe, "probe");
            lines.Add("wrote=" + probe);
        }
        catch (Exception e) { lines.Add("wrote=error " + e.Message); }
        File.WriteAllLines(file, lines);
    }

    // The identity package on a real Windows: register it for this exe's folder, start a copy and
    // see that it has the identity, then remove it again. Windows Server and Windows 10 may refuse
    // an unsigned package: that is reported, not failed. What must hold everywhere is checked.
    static async Task<bool> IdentityTest(string dir, List<string> results)
    {
        var good = true;
        void Check(bool cond, string what) { good &= cond; results.Add((cond ? "ok   " : "FAIL ") + "identity " + what); }
        void Info(string what) => results.Add("info identity " + what);
        Info($"windows {Environment.OSVersion.Version}, supported={Identity.Supported}");
        Check(!Identity.Has, "none at start");
        Check(Identity.Shipped, "package in the exe");
        Check(Identity.ShippedVersion == App.Version + ".0", $"version {Identity.ShippedVersion} = app {App.Version}");
        try { Info("listener without identity: " + global::Windows.UI.Notifications.Management.UserNotificationListener.Current.GetAccessStatus()); }
        catch (Exception e) { Info($"listener without identity: 0x{e.HResult:X8} {e.Message.Trim()}"); }
        Info("state " + Identity.State());
        var error = await Identity.Register();
        Info("register: " + (error ?? "ok"));
        if (error != null) return good;
        Check(Identity.State() == "restart", "registered for this folder (state " + Identity.State() + ")");
        var reg = Identity.Registered();
        if (reg != null) Info($"registered {reg.Id.FullName}, publisher {reg.Id.Publisher}");
        var file = Path.Combine(dir, "probe.txt");
        try
        {
            using var child = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Paths.Exe, new[] { "--identity-probe", file }) { UseShellExecute = false })!;
            await child.WaitForExitAsync(new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(30)).Token);
        }
        catch (Exception e) { Info("probe: " + e.Message); }
        var probe = File.Exists(file) ? File.ReadAllLines(file) : Array.Empty<string>();
        foreach (var l in probe) Info("probe " + l);
        Check(probe.Any(l => l.StartsWith("identity=Ostrov_")), "a started copy has it");
        // the other way in: started by Windows through the package (activation), not by the exe's manifest
        if (reg != null)
        {
            var file2 = Path.Combine(dir, "probe-activated.txt");
            try
            {
                var aam = (IApplicationActivationManager)new ApplicationActivationManager();
                aam.ActivateApplication(reg.Id.FamilyName + "!Ostrov", "--identity-probe \"" + file2 + "\"", 0, out var pid);
                Info("activated pid " + pid);
                for (var i = 0; i < 60 && !File.Exists(file2); i++) await Task.Delay(500);
            }
            catch (Exception e) { Info($"activate: 0x{e.HResult:X8} {e.Message.Trim()}"); }
            foreach (var l in File.Exists(file2) ? File.ReadAllLines(file2) : Array.Empty<string>()) Info("activated " + l);
        }
        var wrote = probe.FirstOrDefault(l => l.StartsWith("wrote="))?[6..] ?? "";
        Check(wrote != "" && File.Exists(wrote), "its AppData is the real one");
        try { if (wrote != "") File.Delete(wrote); } catch { }
        error = await Identity.Remove();
        Check(error == null && Identity.Registered() == null, "removed" + (error != null ? ": " + error : ""));
        return good;
    }

    // Game State Integration end to end on a real Windows: the GSI files go into a fake Steam
    // (one game in Steam itself, one in a second library from libraryfolders.vdf), then posts
    // go through the loopback listener like the games send them.
    static async Task<bool> GsiTest(string dir, List<string> results)
    {
        var good = true;
        void Check(bool cond, string what) { good &= cond; results.Add((cond ? "ok   " : "FAIL ") + "gsi " + what); }
        var steam = Path.Combine(dir, "home", "steam");
        var lib2 = Path.Combine(dir, "home", "library 2");
        var dotaCfg = Path.Combine(steam, "steamapps", "common", "dota 2 beta", "game", "dota", "cfg");
        var csCfg = Path.Combine(lib2, "steamapps", "common", "Counter-Strike Global Offensive", "game", "csgo", "cfg");
        Directory.CreateDirectory(dotaCfg);
        Directory.CreateDirectory(csCfg);
        static string Esc(string s) => s.Replace("\\", "\\\\");
        File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"),
            $"\"libraryfolders\"\n{{\n\t\"0\"\n\t{{\n\t\t\"path\"\t\t\"{Esc(steam)}\"\n\t}}\n\t\"1\"\n\t{{\n\t\t\"path\"\t\t\"{Esc(lib2)}\"\n\t}}\n}}\n");
        Environment.SetEnvironmentVariable("OSTROV_STEAM", steam);
        Config.Set("games.port", 53799, save: false);
        Dota.Start(); Cs2.Start();
        Gsi.Start();
        await Task.Delay(400);                             // the token is made, then the files are written
        var dotaFile = Path.Combine(dotaCfg, "gamestate_integration", "gamestate_integration_ostrov.cfg");
        var csFile = Path.Combine(csCfg, "gamestate_integration_ostrov.cfg");
        var token = Gsi.Token;
        Check(token.StartsWith("ostrov-") && token.Length == 31, "token made");
        Check(Gsi.Installs["dota"] == 1 && Gsi.Installs["cs2"] == 1, $"installs dota={Gsi.Installs["dota"]} cs2={Gsi.Installs["cs2"]}");
        Check(File.Exists(dotaFile) && File.ReadAllText(dotaFile).Contains(token) && File.ReadAllText(dotaFile).Contains("\"roshan\" \"1\""), "dota file");
        Check(File.Exists(csFile) && File.ReadAllText(csFile).Contains("127.0.0.1:53799") && File.ReadAllText(csFile).Contains("player_match_stats"), "cs2 file");
        Check(Gsi.Listening, "listening");

        using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        async Task Post(string json)
        {
            using var r = await http.PostAsync("http://127.0.0.1:53799/", new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json"));
            await Task.Delay(150);
        }
        const string me = "76561190000000001";
        string Cs(string phase, string rphase, int ct, int tt, string extra = "", string auth = "") =>
            "{\"provider\":{\"appid\":730,\"steamid\":\"" + me + "\"},\"map\":{\"mode\":\"competitive\",\"name\":\"de_mirage\",\"phase\":\"" + phase
            + "\",\"round\":" + (ct + tt) + ",\"team_ct\":{\"score\":" + ct + "},\"team_t\":{\"score\":" + tt + "}},\"round\":{\"phase\":\"" + rphase + "\"" + extra
            + "},\"player\":{\"steamid\":\"" + me + "\",\"team\":\"CT\",\"state\":{\"health\":100,\"money\":4250},\"match_stats\":{\"kills\":20,\"assists\":3,\"deaths\":14,\"mvps\":4,\"score\":48}},"
            + "\"auth\":{\"token\":\"" + (auth == "" ? token : auth) + "\"}}";
        try
        {
            await Post(Cs("live", "live", 3, 2, auth: "ostrov-wrong"));
            Check(Cs2.Match == null, "wrong token ignored");
            await Post(Cs("live", "freezetime", 3, 2));
            Check(Cs2.Live && Cs2.Match!.Us == 3 && Cs2.Match.Them == 2 && Cs2.Match.Money == 4250, "cs2 live");
            await Post(Cs("live", "live", 3, 2, ",\"bomb\":\"planted\""));
            Check(Cs2.BombLeft is > 35 and <= 40, $"bomb countdown {Cs2.BombLeft}");
            Check(Pops.Current?.Title == I18n.Tr("cs2.planted"), "bomb pop");
            await Post(Cs("gameover", "over", 13, 9));
            Check(Cs2.Result is { Win: true, Us: 13, Them: 9, K: 20 } && Cs2.Today.Wins == 1, "cs2 result and today");
            await Post(Cs("gameover", "over", 13, 9));
            Check(File.ReadAllText(Path.Combine(Paths.Local, "cs2.json")).Split("de_mirage-").Length == 2, "one record per match");
            await Post("{\"provider\":{\"appid\":570},\"map\":{\"matchid\":\"42\",\"game_state\":\"DOTA_GAMERULES_STATE_GAME_IN_PROGRESS\",\"clock_time\":600},"
                + "\"player\":{\"kills\":3,\"deaths\":1,\"assists\":7,\"team_name\":\"radiant\"},\"hero\":{\"name\":\"npc_dota_hero_zuus\",\"level\":12,\"alive\":true},"
                + "\"auth\":{\"token\":\"" + token + "\"}}");
            Check(Dota.Live && Dota.Match!.Name == "Zeus" && Dota.Match.K == 3 && Dota.Match.Clock == 600, "dota live");
        }
        catch (Exception e) { Check(false, "posts: " + e.Message); }
        Pops.Dismiss();
        Cs2.DismissResult();
        Dota.Sample(null); Cs2.Sample(null);
        return good;
    }

    // the Control Center, the settings pages and the setup, each saved as it looks on screen
    static async Task Windows(string dir, string lang, IslandWindow island, List<string> results)
    {
        var cc = new ControlCenter(fn => island.Call(fn, ""));
        foreach (var timer in new[] { false, true })
        {
            cc.Open(timer);
            cc.PrepareForShot(timer);
            await Task.Delay(500);
            var name = $"{lang}-cc{(timer ? "-timer" : "")}";
            SaveElement(cc.Panel, Path.Combine(dir, name + ".png"), wallpaper: true);
            results.Add("ok   " + name);
        }
        cc.Close();
        cc.Hide();

        SettingsWindow.Open("general");
        var sw = SettingsWindow.Current!;
        foreach (var page in new[] { "general", "appearance", "notifications", "weather", "timer", "games", "about" })
        {
            sw.Go(page);
            await Task.Delay(400);
            SaveElement(sw.Shot, Path.Combine(dir, $"{lang}-settings-{page}.png"), wallpaper: false);
            results.Add($"ok   {lang}-settings-{page}");
        }
        sw.Close();

        Wizard.Open();
        var wz = Wizard.Current!;
        foreach (var step in new[] { 0, 1, 4 })
        {
            wz.GoTo(step);
            await Task.Delay(400);
            SaveElement(wz.Shot, Path.Combine(dir, $"{lang}-welcome-{step}.png"), wallpaper: false);
            results.Add($"ok   {lang}-welcome-{step}");
        }
        wz.Close();
        await Task.Delay(200);
    }

    static void SaveElement(FrameworkElement el, string file, bool wallpaper)
    {
        double wd = el.ActualWidth, ht = el.ActualHeight;
        var bg = new DrawingVisual();
        using (var dc = bg.RenderOpen())
        {
            Brush b = wallpaper
                ? new LinearGradientBrush(Color.FromRgb(0x3a, 0x2f, 0x6e), Color.FromRgb(0xe0, 0x8a, 0x5a), 0)
                : new SolidColorBrush(Theme.Bg);
            dc.DrawRectangle(b, null, new Rect(0, 0, wd, ht));
        }
        var bmp = new RenderTargetBitmap((int)Math.Ceiling(wd), (int)Math.Ceiling(ht), 96, 96, PixelFormats.Pbgra32);
        bmp.Render(bg);
        bmp.Render(el);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(file);
        enc.Save(fs);
    }

    // made-up tracks and lines, nothing real
    static IEnumerable<Shot> Shots(IslandWindow island, BitmapSource cover)
    {
        yield return new Shot("idle", "idle", () => { Media.SampleClear(); Lyrics.Sample(); Weather.Sample(null); island.ResetState(); });
        yield return new Shot("idle-weather", "idle", () =>
        {
            Config.Set("weather.city", "Reykjavik", save: false);
            Weather.Sample(new Weather.Now(-4.4, -9.2, 2, true, 6, -2, -7, new List<Weather.Hour>
            {
                new("11", -4, 2, true, 0), new("12", -3, 3, true, 10), new("13", -2, 71, true, 40),
                new("14", -2, 73, true, 70), new("15", -3, 3, true, 20), new("16", -5, 0, false, 0),
            }));
        });
        yield return new Shot("weather", "weather", () => island.Call("weather", ""));
        yield return new Shot("compact", "compact", () =>
        {
            island.ResetState();
            Media.Sample("Northern Lights over the Harbour", "Island Echo", true, 62, 214, cover);
            Timers.Sample("timer", 300, 245, open: false);       // the bubble next to the capsule
        });
        yield return new Shot("peek", "peek", () => island.Call("peek", ""));
        yield return new Shot("player-lyrics", "player", () =>
        {
            Lyrics.Sample((48, "Paper boats along the shore"), (58, "We were drifting past the harbour lights"), (66, "Counting waves until the morning"));
            island.Call("expand", "");
        });
        yield return new Shot("player", "player", () =>
        {
            Lyrics.Sample();
            Media.Sample("Slow Tide", "", false, 95, 181, null);
        });
        yield return new Shot("osd", "osd", () =>
        {
            island.Call("collapse", "");
            Media.Sample("Slow Tide", "Island Echo", true, 95, 181, cover);
            Audio.Sample(0.64, false);
        });
        yield return new Shot("osd-muted", "osd", () => Audio.Sample(0.64, true));
        yield return new Shot("timer", "timer", () => Timers.Sample("timer", 300, 245, open: true));
        yield return new Shot("stopwatch", "timer", () => Timers.Sample("stopwatch", 754, 0, open: true));
        yield return new Shot("timerdone", "timerdone", () => Timers.Sample("timer", 300, 12, open: false, done: true));
        yield return new Shot("pop", "pop", () =>
        {
            Timers.Dismiss();
            Pops.Show("\ue1b8", Theme.Hex("#bfe6ff"), I18n.Tr("weather.snowSoon1"), I18n.Tr("weather.chance", ("p", 70)) + "  ·  " + Weather.Deg(-2));
        });
        yield return new Shot("notif", "notif", () =>
        {
            Pops.Dismiss();
            Notifs.Sample(I18n.Lang == "ru" ? "Аня" : "Anna", I18n.Lang == "ru" ? "Скинь потом фотки с выходных, хочу посмотреть" : "Send me the weekend photos later, I want to see them", cover);
        });
        yield return new Shot("dota", "dota", () =>
        {
            Pops.Dismiss(); Notifs.Close();
            Dota.Sample(new DotaLive("zuus", "Zeus", null, 7, 2, 11, 120, 8, 520, 610, 16, 1520, "radiant", 1300, "dire", 1310, true, 0, false, 21, 15));
        });
        yield return new Shot("dota-dead", "dota", () =>
            Dota.Sample(new DotaLive("zuus", "Zeus", null, 7, 3, 11, 120, 8, 520, 610, 16, 1640, "radiant", null, "", null, false, 23, false, 21, 17), respawn: 23));
        yield return new Shot("dotaend", "dotaend", () =>
            Dota.Sample(null, new DotaEnd("42", 0, true, 2312, "zuus", "Zeus", null, 12, 4, 19, 214, 11, 612, 703, 25, new Today(3, 2, 1))));
        yield return new Shot("cs2", "cs2", () =>
        {
            Dota.Sample(null);
            Cs2.Sample(new CsLive("de_mirage", "Mirage", "competitive", "CT", 7, 5, 14, 9, 3, 3, 38, "live", "freezetime", "", "", null, true, 64, 4250));
        });
        yield return new Shot("cs2-bomb", "cs2", () =>
            Cs2.Sample(new CsLive("de_mirage", "Mirage", "competitive", "T", 7, 5, 15, 9, 3, 3, 40, "live", "live", "", "planted", Cs2.Now() + 31.5, true, 64, 900)));
        yield return new Shot("cs2end", "cs2end", () =>
            Cs2.Sample(null, new CsEnd("x", 0, 2290, "de_inferno", "Inferno", "competitive", "CT", 13, 9, 20, 14, 3, 4, 48, true, false, new Today(2, 2, 0))));
    }

    static BitmapSource SampleCover()
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var sky = new LinearGradientBrush(Color.FromRgb(0x1d, 0x4e, 0x89), Color.FromRgb(0x8a, 0x3f, 0xb8), 90);
            dc.DrawRectangle(sky, null, new Rect(0, 0, 256, 256));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xff, 0x9a, 0x4d)), null, new Point(170, 110), 46, 46);
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(0xcc, 0x0b, 0x1a, 0x33)), null, new Rect(0, 170, 256, 86));
        }
        var bmp = new RenderTargetBitmap(256, 256, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        bmp.Freeze();
        return bmp;
    }

    // the window's content on a sample wallpaper, at 2x
    static void Save(IslandWindow island, string file)
    {
        var root = (FrameworkElement)island.Content;
        double wd = island.ActualWidth, ht = island.ActualHeight;
        const double scale = 2;
        var wall = new DrawingVisual();
        using (var dc = wall.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x3a, 0x2f, 0x6e), Color.FromRgb(0xe0, 0x8a, 0x5a), 0), null, new Rect(0, 0, wd, ht));
        }
        var bmp = new RenderTargetBitmap((int)(wd * scale), (int)(ht * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bmp.Render(wall);       // a RenderTargetBitmap adds up what is rendered into it
        bmp.Render(root);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(file);
        enc.Save(fs);
    }
}
