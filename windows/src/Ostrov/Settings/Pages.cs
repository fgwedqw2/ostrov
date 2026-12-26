// The settings pages. Rows use the same config keys as the Linux version where they apply.
using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ostrov.Core;
using Ostrov.Services;

namespace Ostrov.Settings;

public static class Pages
{
    static string T(string key) => I18n.Tr(key);
    static string Pct(double v) => Math.Round(v).ToString(CultureInfo.InvariantCulture) + "%";
    static SSwitch Sw(Painters p, string key) => new(p, () => Config.Bool(key, true), v => Config.Set(key, v));

    public static void Build(string page, Pb b, Painters p, SettingsWindow w)
    {
        switch (page)
        {
            case "general": General(b, p); break;
            case "appearance": Appearance(b, p); break;
            case "island": Island(b, p); break;
            case "music": Music(b, p); break;
            case "notifications": Notifications(b, p, w); break;
            case "weather": WeatherPage(b, p); break;
            case "timer": Timer(b, p); break;
            case "games": Games(b, p); break;
            case "about": About(b, p, w); break;
        }
    }

    static void General(Pb b, Painters p)
    {
        b.Section(T("settings.general.language"));
        b.Row(T("settings.general.languageLabel"), null, new SSegment(p,
            new[] { ("auto", T("settings.general.langAuto")), ("ru", "Русский"), ("en", "English") },
            () => Config.Str("language", "auto"), v => Config.Set("language", v)));

        b.Section(T("win.settings.startup"));
        b.Row(T("win.tray.autostart"), T("win.settings.autostartDesc"), new SSwitch(p, () => Autostart.Enabled, v => Autostart.Enabled = v));

        b.Section(T("settings.general.screen"));
        b.Row(T("settings.general.offset"), T("settings.general.offsetDesc"),
            new SSlider(p, 0, 40, 1, () => Config.Num("appearance.offsetY", 6), v => Config.Set("appearance.offsetY", v), v => Math.Round(v) + " px"));
        b.Row(T("settings.general.hideFullscreen"), T("win.settings.hideFullscreenDesc"), Sw(p, "behavior.hideOnFullscreen"));

        b.Section(T("win.settings.hotkeys"));
        foreach (var (key, label) in new[] { ("player", "win.settings.hkPlayer"), ("controlCenter", "win.settings.hkCc") })
            b.Row(T(label), Hotkeys.Failed.Contains(key) ? T("win.settings.taken") : null, new HotkeyBox(p, "hotkeys." + key));
        b.Footer(T("win.settings.hkFooter"));
    }

    static void Appearance(Pb b, Painters p)
    {
        b.Section(T("settings.appearance.theme"));
        b.Block(new ThemeGrid(p));
        var theme = Config.Str("appearance.theme", "auto");
        if (theme == "auto") b.Footer(T("win.settings.autoDesc"));
        if (theme == "custom")
        {
            b.Section(T("settings.appearance.custom"));
            foreach (var (k, label) in new[] { ("bg", "settings.appearance.colorBg"), ("text", "settings.appearance.colorText"), ("accent", "settings.appearance.colorAccent") })
            {
                var key = "appearance.customColors." + k;
                var f = new SField(p, "#rrggbb", 120);
                f.Box.Text = Config.Str(key);
                f.Box.TextChanged += (_, _) =>
                {
                    var s = f.Box.Text.Trim();
                    if (System.Text.RegularExpressions.Regex.IsMatch(s, "^#[0-9a-fA-F]{6}$") && s != Config.Str(key)) Config.Set(key, s);
                };
                b.Row(T(label), null, f);
            }
        }

        b.Section(T("settings.appearance.capsule"));
        b.Row(T("settings.appearance.opacity"), T("settings.appearance.opacityDesc"),
            new SSlider(p, 5, 100, 1, () => Config.Num("appearance.opacity", 88), v => Config.Set("appearance.opacity", v), Pct));
        b.Row(T("settings.appearance.cover"), T("settings.appearance.coverDesc"), Sw(p, "appearance.accentFromCover"));
        b.Row(T("win.settings.eco"), T("win.settings.ecoDesc"), new SSwitch(p, () => Config.Bool("effects.eco"), v => Config.Set("effects.eco", v)));
    }

    static void Island(Pb b, Painters p)
    {
        b.Section(T("settings.island.mouse"));
        b.Row(T("settings.island.hover"), T("settings.island.hoverDesc"), Sw(p, "behavior.hoverExpand"));
        b.Row(T("settings.island.scroll"), null, Sw(p, "behavior.scrollVolume"));
        b.Row(T("settings.island.middle"), null, Sw(p, "behavior.middleClickPlayPause"));
        b.Footer(T("win.settings.mouseFooter"));

        b.Section(T("settings.island.show"));
        b.Row(T("settings.island.peek"), T("settings.island.peekDesc"), Sw(p, "behavior.peekOnTrackChange"));
        b.Row(T("settings.island.volume"), T("win.settings.volumeDesc"), Sw(p, "modules.volumeOsd"));
    }

    static void Music(Pb b, Painters p)
    {
        b.Section(T("settings.pages.music"));
        b.Row(T("settings.music.music"), T("win.settings.musicDesc"), Sw(p, "modules.music"));
        b.Section(T("settings.music.lyrics"));
        b.Row(T("settings.music.lyricsOn"), T("settings.music.lyricsDesc"), Sw(p, "modules.lyrics"));
        b.Footer(T("settings.music.lyricsFooter"));
    }

    static void Notifications(Pb b, Painters p, SettingsWindow w)
    {
        b.Section(T("settings.pages.notifications"));
        b.Row(T("settings.notif.on"), T("settings.notif.onDesc"), Sw(p, "modules.notifications"));

        // access: the identity package, then Windows' own permission
        b.Section(T("win.notif.access"));
        var error = "";
        var busy = false;
        string State() => Identity.Has ? Notifs.Status : Identity.State();
        var main = new SButton(p, "", primary: true) { Margin = new Thickness(0, 0, 8, 0) };
        var off = new SButton(p, T("win.notif.disable"));
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        buttons.Children.Add(main); buttons.Children.Add(off);
        main.Clicked = async () =>
        {
            if (busy) return;
            switch (State())
            {
                case "off" or "stale" or "noIdentity":
                    busy = true; main.Text = T("win.notif.working");
                    error = await Identity.Register() ?? "";
                    busy = false;
                    if (error == "") App.Restart("--ask-notifications"); else p.Run();
                    break;
                case "restart": App.Restart("--ask-notifications"); break;
                case "ask": await Notifs.Init(true); break;
                case "denied": Notifs.OpenWindowsSettings("ms-settings:privacy-notifications"); break;
                case "error": error = ""; await Notifs.Init(true); break;
            }
        };
        off.Clicked = Identity.RemoveAndRestart;
        p.Add(() =>
        {
            if (busy) return;
            var s = State();
            main.Text = T(s switch
            {
                "off" or "stale" or "noIdentity" => "win.notif.enable",
                "restart" => "win.notif.restart",
                "ask" or "error" => "win.notif.allow",
                _ => "win.notif.openSettings",
            });
            main.Visibility = s is "on" or "missing" or "unsupported" ? Visibility.Collapsed : Visibility.Visible;
            off.Visibility = s is "on" or "ask" or "denied" or "restart" or "stale" or "error" ? Visibility.Visible : Visibility.Collapsed;
        });
        var mark = new TextBlock { FontFamily = Theme.Icons, FontSize = 20, VerticalAlignment = VerticalAlignment.Center };
        p.Add(() =>
        {
            var good = State() == "on";
            mark.Text = good ? "\ue184" : "\ue4e0";
            mark.Foreground = Theme.Brush(good ? Theme.Green : Theme.Orange);
        });
        b.StatusRow(T("win.notif.status"), () =>
        {
            if (error != "") return I18n.Tr("win.notif.s_error", ("e", error));
            var s = State();
            if (s == "noIdentity") s = "off";
            return s == "error" ? I18n.Tr("win.notif.s_error", ("e", Notifs.Error)) : T("win.notif.s_" + s);
        }, mark);
        b.Row("", null, buttons);
        b.Row(T("win.notif.banners"), T("win.notif.bannersDesc"),
            new SButton(p, T("win.notif.openSettings")) { Clicked = () => Notifs.OpenWindowsSettings() });
        b.Footer(T("win.notif.footer"));

        b.Section(T("settings.notif.look"));
        b.Row(T("settings.notif.click"), null, Sw(p, "notifications.clickToFocus"));
        b.Row(T("settings.notif.game"), T("settings.notif.gameDesc"), Sw(p, "notifications.gameDnd"));
        b.Row(T("settings.notif.timeout"), null, new SSlider(p, 2, 15, 1, () => Config.Num("notifications.timeout", 5),
            v => Config.Set("notifications.timeout", Math.Round(v)), v => I18n.Tr("settings.notif.seconds", ("n", Math.Round(v)))));
        b.Row(T("settings.notif.sample"), null, new SButton(p, T("settings.notif.sampleBtn"), glyph: "\ue3d0")
        {
            Clicked = () => Notifs.Sample(T("settings.notif.sampleTitle"), T("settings.notif.sampleBody"), SettingsWindow.AppIcon())
        });

        // block list: the apps whose notifications stay out of the island
        b.Section(T("settings.notif.block"));
        var block = (Config.Node("notifications.blocklist") as System.Text.Json.Nodes.JsonArray)?
            .Select(x => x?.ToString() ?? "").Where(s => s != "").ToList() ?? new();
        void Save(System.Collections.Generic.IEnumerable<string> list)
        {
            Config.Set("notifications.blocklist", new System.Text.Json.Nodes.JsonArray(
                list.Distinct(StringComparer.OrdinalIgnoreCase).Select(s => (System.Text.Json.Nodes.JsonNode?)s).ToArray()));
            w.Go("notifications", keepScroll: true);
        }
        var chips = new WrapPanel();
        if (block.Count == 0) chips.Children.Add(S.Text(T("settings.notif.blockEmpty"), 13, dim: true));
        foreach (var app in block)
        {
            var a = app;
            chips.Children.Add(new SButton(p, a, glyph: "\ue4f6") { Margin = new Thickness(0, 4, 8, 4), Clicked = () => Save(block.Where(x => x != a)) });
        }
        b.Block(chips);
        var field = new SField(p, T("settings.notif.blockAdd"), 220);
        var add = new SButton(p, T("settings.notif.blockBtn")) { Margin = new Thickness(8, 0, 0, 0) };
        void Add() { var s = field.Box.Text.Trim(); if (s != "") Save(block.Append(s)); }
        add.Clicked = Add;
        field.Box.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Add(); };
        var adder = new StackPanel { Orientation = Orientation.Horizontal };
        adder.Children.Add(field); adder.Children.Add(add);
        b.Block(adder);
        var recent = Notifs.RecentApps.Where(a => !block.Contains(a, StringComparer.OrdinalIgnoreCase)).ToList();
        if (recent.Count > 0)
        {
            var row = new WrapPanel();
            row.Children.Add(new TextBlock { Text = T("settings.notif.recent"), FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), Foreground = Theme.Brush(Theme.Dim) });
            foreach (var app in recent)
            {
                var a = app;
                row.Children.Add(new SButton(p, a, glyph: "\ue3d4") { Margin = new Thickness(0, 4, 8, 4), Clicked = () => Save(block.Append(a)) });
            }
            b.Block(row);
        }
        b.Footer(T("settings.notif.blockFooter"));
    }

    static void WeatherPage(Pb b, Painters p)
    {
        b.Section(T("settings.pages.weather"));
        b.Row(T("settings.weather.on"), T("settings.weather.onDesc"), Sw(p, "modules.weather"));
        b.Footer(T("settings.weather.footer"));
        if (!Weather.Enabled) return;

        b.Section(T("settings.weather.place"));
        var city = Config.Str("weather.city");
        var now = Weather.Current;
        b.Row(city != "" ? city : T("settings.weather.noCity"),
            city == "" ? T("settings.weather.noCityDesc") : now != null ? I18n.Tr("win.settings.weatherNow", ("t", Weather.Deg(now.Temp)), ("name", Weather.Name(now.Code))) : null,
            null);
        b.Block(new CitySearch(p));

        b.Section(T("settings.weather.show"));
        b.Row(T("settings.weather.units"), null, new SSegment(p,
            new[] { ("metric", "°C, " + I18n.Tr("win.settings.ms")), ("imperial", "°F, mph") },
            () => Config.Str("weather.units", "metric"), v => Config.Set("weather.units", v)));
        b.Row(T("settings.weather.morning"), T("settings.weather.morningDesc"), Sw(p, "weather.morningCard"));
        b.Row(T("settings.weather.rain"), T("settings.weather.rainDesc"), Sw(p, "weather.rainAlerts"));
        var show = new SButton(p, T("settings.weather.showBtn")) { Clicked = () => App.Call("weather") };
        b.Row(T("settings.weather.showNow"), null, show);
    }

    static void Timer(Pb b, Painters p)
    {
        b.Section(T("settings.timer.on"));
        b.Row(T("settings.timer.on"), T("settings.timer.onDesc"), Sw(p, "modules.timer"));
        b.Footer(T("win.settings.timerFooter"));

        b.Section(T("settings.timer.sounds"));
        b.Row(T("settings.timer.soundsOn"), T("settings.timer.soundsDesc"), Sw(p, "sounds.enabled"));
        b.Row(T("settings.timer.volume"), null,
            new SSlider(p, 0, 1, 0.05, () => Config.Num("sounds.volume", 1), v => Config.Set("sounds.volume", v), v => Pct(v * 100)));
        var row = new WrapPanel();
        foreach (var name in new[] { "chime", "pop", "tick", "ring" })
        {
            var n = name;
            var btn = new SButton(p, T("settings.timer.snd." + n), glyph: "\ue3d0") { Margin = new Thickness(0, 0, 8, 0) };
            btn.Clicked = () => Sounds.Play(n, n == "ring" ? 0.6 : 0.4, force: true);
            row.Children.Add(btn);
        }
        b.Row(T("settings.timer.test"), null, row);
    }

    static void Games(Pb b, Painters p)
    {
        b.Section(T("settings.pages.games"));
        b.Row(T("settings.games.on"), T("settings.games.onDesc"), Sw(p, "modules.games"));
        foreach (var (game, name) in new[] { ("dota", "Dota 2"), ("cs2", "Counter-Strike 2") })
        {
            var g = game;
            bool On() => g == "dota" ? Gsi.DotaOn : Gsi.Cs2On;
            b.Section(name);
            b.Row(name, T(g == "dota" ? "settings.games.dotaDesc" : "settings.games.cs2Desc"), Sw(p, "games." + g));
            var mark = new TextBlock { FontFamily = Theme.Icons, FontSize = 20, VerticalAlignment = VerticalAlignment.Center };
            p.Add(() =>
            {
                var good = On() && Gsi.Installs[g] > 0 && Gsi.Listening;
                mark.Text = good ? "\ue184" : "\ue4e0";
                mark.Foreground = Theme.Brush(Theme.Hex(good ? "#30d158" : "#ff9f0a"));
            });
            b.StatusRow(T("settings.games.status"), () =>
            {
                if (!On()) return T("off");
                var n = Gsi.Installs[g];
                var s = n < 0 ? T("settings.games.checking") : n == 0 ? T("settings.games.notFound_" + g)
                      : I18n.Tr("settings.games.installed_" + g, ("n", n));
                if (Gsi.Listening) s += "  ·  " + I18n.Tr("settings.games.listening", ("port", Gsi.Port));
                if (g == "dota" ? Dota.Live : Cs2.Live) s += "  ·  " + T("settings.games.live");
                return s;
            }, mark);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal };
            buttons.Children.Add(new SButton(p, T("settings.games.reinstall")) { Margin = new Thickness(0, 0, 8, 0), Clicked = Gsi.Reinstall });
            buttons.Children.Add(new SButton(p, T("settings.games.remove")) { Clicked = () => Gsi.RemoveFiles(g) });
            b.Row(T("settings.games.file"), T("settings.games.fileDesc_" + g), buttons);
        }
        b.Section(T("settings.games.connection"));
        var port = new SField(p, "53742", 100);
        port.Box.Text = Gsi.Port.ToString(CultureInfo.InvariantCulture);
        port.Box.KeyDown += (_, e) =>
        {
            if (e.Key != System.Windows.Input.Key.Enter) return;
            if (int.TryParse(port.Box.Text.Trim(), out var v) && v is >= 1024 and <= 65535 && v != Gsi.Port) Config.Set("games.port", v);
            else port.Box.Text = Gsi.Port.ToString(CultureInfo.InvariantCulture);
        };
        b.Row(T("settings.games.port"), T("settings.games.portDesc"), port);
        b.Footer(T("settings.games.footer"));
    }

    static void About(Pb b, Painters p, SettingsWindow w)
    {
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
        var logo = new Image { Source = SettingsWindow.AppIcon(), Width = 64, Height = 64, Margin = new Thickness(0, 0, 16, 0) };
        var col = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var name = S.Text("Ostrov", 22, FontWeights.SemiBold); name.FontFamily = Theme.Display;
        var tag = S.Text(T("win.settings.tagline"), 13);
        var ver = S.Text(I18n.Tr("win.settings.version", ("v", App.Version)), 12.5);
        col.Children.Add(name); col.Children.Add(tag); col.Children.Add(ver);
        head.Children.Add(logo); head.Children.Add(col);
        p.Add(() => { name.Foreground = Theme.Brush(Theme.Text); tag.Foreground = Theme.Brush(Theme.Dim); ver.Foreground = Theme.Brush(Theme.Faint); });
        b.Raw(head);

        b.Section(T("settings.about.files"));
        b.Row(T("settings.about.config"), Paths.ConfigFile, new SButton(p, T("settings.about.open")) { Clicked = () => { Config.SaveNow(); SettingsWindow.OpenPath(Paths.ConfigFile); } });
        b.Row(T("settings.about.log"), Paths.LogFile, new SButton(p, T("settings.about.folder")) { Clicked = () => SettingsWindow.OpenPath(Paths.Local) });

        b.Section(T("settings.about.service"));
        b.Row(T("settings.about.welcome"), T("win.settings.welcomeDesc"), new SButton(p, T("settings.about.welcomeBtn")) { Clicked = () => Wizard.Open() });
        var reset = new SButton(p, T("settings.about.resetBtn"));
        var sure = false;
        reset.Clicked = () =>
        {
            if (!sure) { sure = true; reset.Text = T("settings.about.resetSure"); return; }
            Config.Reset();
            w.Go("about");
        };
        b.Row(T("settings.about.reset"), T("settings.about.resetDesc"), reset);
        b.Row(T("win.settings.github"), "github.com/fgwedqw2/ostrov",
            new SButton(p, T("settings.about.open")) { Clicked = () => SettingsWindow.OpenPath("https://github.com/fgwedqw2/ostrov") });
    }
}
