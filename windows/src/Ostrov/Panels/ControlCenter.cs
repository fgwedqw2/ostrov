// The Control Center: a panel under the island (right click on it, a click on the plain clock,
// or Ctrl+Alt+Shift+M). A 4x5 grid like the Linux one: player, round toggles, volume and
// opacity sliders, timer / weather / fullscreen / autostart tiles, a row for the island, and a
// caption that names what is under the pointer. The timer page picks a time or runs one.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Ostrov.Core;
using Ostrov.Island;
using Ostrov.Services;

namespace Ostrov.Panels;

public sealed class ControlCenter : Window
{
    const double U = 72, G = 14, Pad = 18;
    static double Cell(int i) => Pad + i * (U + G);
    const double Span2 = 2 * U + G;
    public const double PanelW = 4 * U + 3 * G + 2 * Pad, PanelH = 5 * U + 4 * G + 2 * Pad + 26;

    static ControlCenter? current;
    readonly Border panel = new() { Width = PanelW, Height = PanelH, CornerRadius = new CornerRadius(36), RenderTransformOrigin = new Point(0.5, 0) };
    readonly ScaleTransform panelScale = new(1, 1);
    readonly Canvas grid = new() { Width = PanelW, Height = PanelH };
    readonly Canvas timerPage = new() { Width = PanelW, Height = PanelH, Opacity = 0, Visibility = Visibility.Hidden };
    readonly TextBlock caption = Ui.Text(12, FontWeights.Medium);
    readonly List<Action> painters = new();
    readonly Action<string> openPlayer;
    string? hint;
    DateTime closedAt;
    bool open;

    public static double PanelTop => Config.Num("appearance.offsetY", 6) + 46;

    public ControlCenter(Action<string> islandCall)
    {
        current = this;
        openPlayer = islandCall;
        Title = "Ostrov";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        Width = PanelW; Height = PanelH;
        FontFamily = Theme.Font;
        UseLayoutRounding = true;
        TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);

        panel.RenderTransform = panelScale;
        var layers = new Grid();
        layers.Children.Add(grid);
        layers.Children.Add(timerPage);
        panel.Child = layers;
        Content = panel;
        caption.Width = PanelW - 2 * Pad;
        caption.TextAlignment = TextAlignment.Center;
        Ui.Place(caption, Pad, PanelH - Pad - 24);
        grid.Children.Add(caption);

        BuildGrid();
        BuildTimerPage();

        SourceInitialized += (_, _) => Native.AddExStyle(new WindowInteropHelper(this).Handle, Native.WS_EX_TOOLWINDOW);
        Deactivated += (_, _) => Close(fromOutside: true);
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { e.Handled = true; if (timerPage.Visibility == Visibility.Visible) Page(false); else Close(); }
            if (e.Key == Key.Enter && timerPage.Visibility == Visibility.Visible && Timers.Kind == "" && pick > 0) { e.Handled = true; StartPicked(); }
        };
        // keep the panel current while it is open
        Media.Changed += () => { if (open) Paint(); };
        Audio.Changed += () => { if (open) Paint(); };
        Timers.Changed += () => { if (open) Paint(); };
        Timers.Tick += () => { if (open) PaintTimer(); };
        Theme.Changed += () => { if (open) Paint(); };
        I18n.Changed += () => { if (open) Paint(); };
    }

    public static void Hint(string? s)
    {
        if (current == null) return;
        current.hint = s;
        current.PaintCaption();
    }

    // ------------------------------------------------------------------ open / close
    public void Toggle()
    {
        if (open) { Close(); return; }
        // the click that closed it (outside) was on the island: leave it closed
        if ((DateTime.UtcNow - closedAt).TotalMilliseconds < 300) return;
        Open();
    }

    public void Open(bool timer = false)
    {
        open = true;
        Left = Math.Round((SystemParameters.PrimaryScreenWidth - Width) / 2);
        Top = PanelTop;
        Page(timer, instant: true);
        hint = null;
        Paint();
        Show();
        Activate();
        panel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase() });
        var a = new DoubleAnimation(0.92, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut } };
        panelScale.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        panelScale.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        Sounds.Play("tick", 0.2);
    }

    public void Close(bool fromOutside = false)
    {
        if (!open) return;
        open = false;
        if (fromOutside) closedAt = DateTime.UtcNow;
        var f = new DoubleAnimation(0, TimeSpan.FromMilliseconds(150)) { EasingFunction = new CubicEase() };
        f.Completed += (_, _) => { if (!open) Hide(); };
        panel.BeginAnimation(OpacityProperty, f);
        var a = new DoubleAnimation(0.95, TimeSpan.FromMilliseconds(150));
        panelScale.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        panelScale.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }

    void Page(bool timer, bool instant = false)
    {
        var show = timer ? timerPage : (FrameworkElement)grid;
        var hide = timer ? (FrameworkElement)grid : timerPage;
        show.Visibility = Visibility.Visible;
        show.IsHitTestVisible = true; hide.IsHitTestVisible = false;
        if (instant)
        {
            show.BeginAnimation(OpacityProperty, null); hide.BeginAnimation(OpacityProperty, null);
            show.Opacity = 1; hide.Opacity = 0; hide.Visibility = Visibility.Hidden;
        }
        else
        {
            show.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(200)));
            var o = new DoubleAnimation(0, TimeSpan.FromMilliseconds(140));
            o.Completed += (_, _) => { if (!hide.IsHitTestVisible) hide.Visibility = Visibility.Hidden; };
            hide.BeginAnimation(OpacityProperty, o);
        }
        if (timer) { pick = Store.Num("timerPick", 300); PaintTimer(); }
    }

    void Paint()
    {
        panel.Background = Theme.Brush(Theme.Alpha(Theme.Bg, Math.Max(0.9, Theme.Opacity)));
        panel.BorderBrush = Theme.Brush(Theme.Alpha(Theme.Text, 0.08));
        panel.BorderThickness = new Thickness(1);
        foreach (var p in painters) p();
        PaintTimer();
        PaintCaption();
    }

    void PaintCaption()
    {
        caption.Foreground = Theme.Brush(Theme.Dim);
        var s = hint;
        if (string.IsNullOrEmpty(s))
            s = Timers.Kind != "" ? I18n.Tr("timer.running", ("t", Timers.Text))
              : DateTime.Now.ToString(I18n.Lang == "ru" ? "dddd, d MMMM" : "dddd, MMMM d", I18n.Culture);
        caption.Text = s;
    }

    static string OnOff(bool on) => I18n.Tr(on ? "on" : "off");
    static void Flip(string key) => Config.Set(key, !Config.Bool(key, true));

    Toggle Add(Canvas c, Toggle t, double x, double y) { Ui.Place(t, x, y); c.Children.Add(t); painters.Add(t.Paint); return t; }

    // ------------------------------------------------------------------ the grid
    void BuildGrid()
    {
        // ---------- player (2x2)
        var player = new Border { Width = Span2, Height = Span2, CornerRadius = new CornerRadius(26), Cursor = Cursors.Hand };
        var pc = new Canvas();
        var cover = new Cover(44, 10);
        var source = Ui.Text(11, FontWeights.Medium);
        var title = Ui.Text(14, FontWeights.SemiBold);
        var artist = Ui.Text(12, FontWeights.Normal);
        var nothing = new TextBlock { FontFamily = Theme.Icons, FontSize = 30, Text = "\ue33e", IsHitTestVisible = false };
        title.Width = artist.Width = Span2 - 28;
        source.Width = Span2 - 14 - 44 - 10 - 14;
        Ui.Place(cover, 14, 14); Ui.Place(source, 14 + 44 + 10, 16);
        Ui.Place(title, 14, 66); Ui.Place(artist, 14, 86);
        Ui.Place(nothing, 14, 18);
        var prev = new IconButton("\ue5a4", 18) { };
        var play = new IconButton("\ue3d0", 24);
        var next = new IconButton("\ue5a6", 18);
        prev.Clicked = Media.Previous; play.Clicked = Media.TogglePlay; next.Clicked = Media.Next;
        var ctl = new StackPanel { Orientation = Orientation.Horizontal, Width = Span2 - 20, HorizontalAlignment = HorizontalAlignment.Center };
        ctl.Children.Add(prev); ctl.Children.Add(play); ctl.Children.Add(next);
        ctl.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Ui.Place(ctl, (Span2 - prev.Width - play.Width - next.Width) / 2, Span2 - 12 - play.Height);
        foreach (UIElement el in new UIElement[] { cover, source, title, artist, nothing, ctl }) pc.Children.Add(el);
        player.Child = pc;
        player.MouseEnter += (_, _) => { player.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.12)); };
        player.MouseLeave += (_, _) => { player.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.07)); };
        player.MouseLeftButtonUp += (_, e) => { if (!Media.HasMusic) return; e.Handled = true; Close(); openPlayer("expand"); };
        Ui.Place(player, Cell(0), Cell(0));
        grid.Children.Add(player);
        painters.Add(() =>
        {
            var has = Media.HasMusic;
            player.Background = Theme.Brush(Theme.Alpha(Theme.Text, player.IsMouseOver ? 0.12 : 0.07));
            cover.Visibility = source.Visibility = ctl.Visibility = has ? Visibility.Visible : Visibility.Hidden;
            nothing.Visibility = has ? Visibility.Collapsed : Visibility.Visible;
            nothing.Foreground = Theme.Brush(Theme.Faint);
            cover.Show(Media.Cover);
            source.Text = Media.Source;
            source.Foreground = Theme.Brush(Theme.Faint);
            title.Text = has ? Media.Title : I18n.Tr("win.cc.nothing");
            artist.Text = has ? Media.Artist : "";
            title.Foreground = Theme.Brush(has ? Theme.Text : Theme.Dim);
            artist.Foreground = Theme.Brush(Theme.Dim);
            play.Glyph = Media.Playing ? "\ue39e" : "\ue3d0";
            prev.EnabledLook = Media.CanPrevious; next.EnabledLook = Media.CanNext;
            play.Paint();
        });

        // ---------- round toggles on a platter (2x2)
        var platter = new Border { Width = Span2, Height = Span2, CornerRadius = new CornerRadius(26) };
        Ui.Place(platter, Cell(2), Cell(0));
        grid.Children.Add(platter);
        painters.Add(() => platter.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.06)));
        double s = 56, m = (Span2 - 2 * s) / 3;
        var rounds = new (string glyph, string key, string hintKey)[]
        {
            ("\ue44a", "modules.volumeOsd", "cc.volumeOsd"),
            ("\ue6a2", "behavior.peekOnTrackChange", "cc.peek"),
            ("\ue6de", "sounds.enabled", "cc.sounds"),
            ("\ue0ce", "modules.notifications", "cc.notifs"),
        };
        for (var i = 0; i < 4; i++)
        {
            var (glyph, key, hk) = rounds[i];
            var t = new Toggle(glyph, s, true) { On = () => Config.Bool(key, true), Clicked = () => Flip(key) };
            t.Hint = () => I18n.Tr(hk) + " · " + OnOff(Config.Bool(key, true));
            Add(grid, t, Cell(2) + m + (i % 2) * (s + m), Cell(0) + m + (i / 2) * (s + m));
        }

        // ---------- sliders (1x2 each)
        var vol = new VSlider(U, Span2)
        {
            Value = () => Audio.Muted ? 0 : Audio.Volume,
            Glyph = () => Audio.Glyph,
            Changed = v => { Audio.SetVolume(v); if (Audio.Muted && v > 0) Audio.ToggleMute(); },
            Hint = () => I18n.Tr("cc.volume", ("n", Math.Round(Audio.Volume * 100))),
        };
        var opa = new VSlider(U, Span2)
        {
            Value = () => (Theme.Opacity - 0.05) / 0.95,
            Glyph = () => "\ue566",
            Changed = v => Config.Set("appearance.opacity", Math.Round(5 + v * 95)),
            Hint = () => I18n.Tr("cc.opacity", ("n", Math.Round(Theme.Opacity * 100))),
        };
        Ui.Place(vol, Cell(0), Cell(2)); Ui.Place(opa, Cell(1), Cell(2));
        grid.Children.Add(vol); grid.Children.Add(opa);
        painters.Add(vol.Paint); painters.Add(opa.Paint);

        // ---------- tiles next to the sliders (2x2)
        var timer = Add(grid, new Toggle("\ue492", U, false)
        {
            On = () => Timers.Kind != "",
            OnColor = Theme.Alpha(Theme.Orange, 0.9),
            Clicked = () => Page(true),
            Hint = () => Timers.Kind != "" ? I18n.Tr("timer.running", ("t", Timers.Text)) : I18n.Tr("timer.timer"),
        }, Cell(2), Cell(2));
        Add(grid, new Toggle("\ue540", U, false)
        {
            On = () => false,
            Clicked = () => { Close(); openPlayer("weather"); },
            Hint = () => Weather.Ok ? I18n.Tr("weather.on") + " · " + Weather.Deg(Weather.Current!.Temp) + ", " + Weather.Name(Weather.Current.Code)
                                    : I18n.Tr("weather.on") + " · " + I18n.Tr("settings.weather.noCity"),
        }, Cell(3), Cell(2));
        Add(grid, new Toggle("\ue26e", U, false)
        {
            On = () => Config.Bool("behavior.hideOnFullscreen", true),
            Clicked = () => Flip("behavior.hideOnFullscreen"),
            Hint = () => I18n.Tr("win.cc.hideFullscreen") + " · " + OnOff(Config.Bool("behavior.hideOnFullscreen", true)),
        }, Cell(2), Cell(3));
        Add(grid, new Toggle("\ue692", U, false)
        {
            On = () => Autostart.Enabled,
            Clicked = () => Autostart.Enabled = !Autostart.Enabled,
            Hint = () => I18n.Tr("win.tray.autostart") + " · " + OnOff(Autostart.Enabled),
        }, Cell(3), Cell(3));

        // ---------- the island
        Add(grid, new Toggle("\ue7c8", U, false)
        {
            On = () => Config.Bool("behavior.hoverExpand", true),
            Clicked = () => Flip("behavior.hoverExpand"),
            Hint = () => I18n.Tr("cc.hover") + " · " + OnOff(Config.Bool("behavior.hoverExpand", true)),
        }, Cell(0), Cell(4));
        Add(grid, new Toggle("\ue332", U, false)
        {
            On = () => Config.Bool("behavior.scrollVolume", true),
            Clicked = () => Flip("behavior.scrollVolume"),
            Hint = () => I18n.Tr("cc.scrollVolume") + " · " + OnOff(Config.Bool("behavior.scrollVolume", true)),
        }, Cell(1), Cell(4));
        Add(grid, new Toggle("\ue6c8", U, false)
        {
            On = () => false,
            Clicked = () => CycleTheme(1),
            Wheel = up => CycleTheme(up ? -1 : 1),
            Hint = () => I18n.Tr("cc.theme", ("name", I18n.Tr("themes." + Config.Str("appearance.theme", "auto")))),
        }, Cell(2), Cell(4));
        Add(grid, new Toggle("\ue270", U, false)
        {
            On = () => false,
            Clicked = () => { Close(); App.OpenSettings(""); },
            Hint = () => I18n.Tr("win.tray.settings"),
        }, Cell(3), Cell(4));
    }

    static readonly string[] themes = { "auto", "dark", "graphite", "ocean", "rose", "forest", "custom" };
    static void CycleTheme(int d)
    {
        var i = Array.IndexOf(themes, Config.Str("appearance.theme", "auto"));
        Config.Set("appearance.theme", themes[((i < 0 ? 0 : i) + d + themes.Length) % themes.Length]);
    }

    // ------------------------------------------------------------------ the timer page
    double pick = 300;
    readonly TextBlock tTitle = Ui.Text(17, FontWeights.SemiBold, display: true);
    readonly Canvas idleBox = new(), runBox = new();
    readonly TextBlock[] wheels = new TextBlock[3];
    readonly TextBlock[] units = new TextBlock[3];
    readonly Border startBtn = new() { Height = 50, CornerRadius = new CornerRadius(25), Cursor = Cursors.Hand };
    readonly TextBlock startText = Ui.Text(16, FontWeights.SemiBold);
    readonly List<(Border b, TextBlock t, int min)> presets = new();
    readonly CapsuleButton stopwatch = new("\ue492", false);
    readonly Ring runRing = new(150, 8);
    readonly TextBlock runTime = Ui.Text(34, FontWeights.SemiBold, display: true, tabular: true);
    readonly TextBlock runLabel = Ui.Text(13, FontWeights.Medium);
    readonly CapsuleButton runPause = new("\ue39e", true), runStop = new("\ue4f6", false);
    readonly IconButton back = new("\ue058", 18);

    void BuildTimerPage()
    {
        double w = PanelW - 2 * Pad;
        Ui.Place(back, Pad - 8, Pad - 4);
        back.Clicked = () => Page(false);
        Ui.Place(tTitle, Pad + 30, Pad);
        timerPage.Children.Add(back); timerPage.Children.Add(tTitle);

        // idle: hours / minutes / seconds wheels, start, presets, stopwatch
        Ui.Place(idleBox, Pad, 64);
        idleBox.Width = w;
        var wheelBox = new Border { Width = w, Height = 120, CornerRadius = new CornerRadius(22) };
        idleBox.Children.Add(wheelBox);
        painters.Add(() => wheelBox.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.06)));
        var limits = new[] { 23, 59, 59 };
        var steps = new[] { 3600, 60, 1 };
        for (var i = 0; i < 3; i++)
        {
            var k = i;
            var col = new Border { Width = w / 3, Height = 120, Background = Brushes.Transparent, Cursor = Cursors.SizeNS };
            var st = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var up = new TextBlock { Text = "+", FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, Cursor = Cursors.Hand, Padding = new Thickness(14, 0, 14, 0) };
            var dn = new TextBlock { Text = "−", FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, Cursor = Cursors.Hand, Padding = new Thickness(14, 0, 14, 0) };
            wheels[i] = Ui.Text(34, FontWeights.SemiBold, display: true, tabular: true);
            wheels[i].HorizontalAlignment = HorizontalAlignment.Center;
            units[i] = Ui.Text(11, FontWeights.Medium);
            units[i].HorizontalAlignment = HorizontalAlignment.Center;
            st.Children.Add(up); st.Children.Add(wheels[i]); st.Children.Add(units[i]); st.Children.Add(dn);
            col.Child = st;
            void Step(int d)
            {
                var parts = new[] { (int)(pick / 3600), (int)(pick % 3600 / 60), (int)(pick % 60) };
                parts[k] = (parts[k] + d + limits[k] + 1) % (limits[k] + 1);
                pick = parts[0] * 3600 + parts[1] * 60 + parts[2];
                PaintTimer();
            }
            col.MouseWheel += (_, e) => { e.Handled = true; Step(e.Delta > 0 ? 1 : -1); };
            up.MouseLeftButtonUp += (_, e) => { e.Handled = true; Step(1); };
            dn.MouseLeftButtonUp += (_, e) => { e.Handled = true; Step(-1); };
            painters.Add(() => { up.Foreground = dn.Foreground = Theme.Brush(Theme.Faint); up.FontFamily = dn.FontFamily = Theme.Font; });
            Ui.Place(col, k * w / 3, 0);
            idleBox.Children.Add(col);
            _ = steps;
        }
        startBtn.Width = w;
        startText.HorizontalAlignment = HorizontalAlignment.Center; startText.VerticalAlignment = VerticalAlignment.Center;
        startBtn.Child = startText;
        startBtn.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (pick > 0) StartPicked(); };
        startBtn.MouseEnter += (_, _) => PaintTimer(); startBtn.MouseLeave += (_, _) => PaintTimer();
        Ui.Place(startBtn, 0, 132);
        idleBox.Children.Add(startBtn);
        var mins = new[] { 1, 3, 5, 10, 15, 20, 30, 60 };
        double pw = (w - 30) / 4;
        for (var i = 0; i < mins.Length; i++)
        {
            var min = mins[i];
            var b = new Border { Width = pw, Height = 42, CornerRadius = new CornerRadius(21), Cursor = Cursors.Hand };
            var t = Ui.Text(14, FontWeights.SemiBold);
            t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center;
            b.Child = t;
            b.MouseEnter += (_, _) => PaintTimer(); b.MouseLeave += (_, _) => PaintTimer();
            b.MouseLeftButtonUp += (_, e) => { e.Handled = true; Timers.Start(min * 60); Close(); };
            Ui.Place(b, (i % 4) * (pw + 10), 194 + (i / 4) * 52);
            idleBox.Children.Add(b);
            presets.Add((b, t, min));
        }
        stopwatch.Width = w;
        stopwatch.Clicked = () => { Timers.StartStopwatch(); Close(); };
        Ui.Place(stopwatch, 0, 300);
        idleBox.Children.Add(stopwatch);
        timerPage.Children.Add(idleBox);

        // running: a big ring with the time, pause and stop
        Ui.Place(runBox, Pad, 64);
        runBox.Width = w;
        Ui.Place(runRing, (w - 150) / 2, 10);
        runTime.Width = runLabel.Width = w;
        runTime.TextAlignment = runLabel.TextAlignment = TextAlignment.Center;
        runTime.TextTrimming = TextTrimming.None;
        Ui.Place(runLabel, 0, 52); Ui.Place(runTime, 0, 68);
        runPause.Width = runStop.Width = (w - 10) / 2;
        Ui.Place(runPause, 0, 190); Ui.Place(runStop, runPause.Width + 10, 190);
        runPause.Clicked = Timers.Pause;
        runStop.Clicked = () => { Timers.Stop(); Sounds.Play("tick"); };
        foreach (UIElement el in new UIElement[] { runRing, runLabel, runTime, runPause, runStop }) runBox.Children.Add(el);
        timerPage.Children.Add(runBox);
    }

    void StartPicked()
    {
        Store.Set("timerPick", pick);
        Timers.Start(pick);
        Close();
    }

    void PaintTimer()
    {
        var c = Timers.Color;
        var running = Timers.Kind != "";
        idleBox.Visibility = running ? Visibility.Hidden : Visibility.Visible;
        runBox.Visibility = running ? Visibility.Visible : Visibility.Hidden;
        tTitle.Text = I18n.Tr(Timers.Kind == "stopwatch" ? "timer.stopwatch" : "timer.timer");
        tTitle.Foreground = Theme.Brush(Theme.Text);
        back.Paint();
        if (running)
        {
            runRing.Set(Timers.Frac, Timers.Paused ? Theme.Faint : c);
            runTime.Text = Timers.Text;
            runTime.Foreground = Theme.Brush(Timers.Paused ? Theme.Dim : c);
            runLabel.Text = Timers.Paused ? I18n.Tr("timer.paused") : Timers.Kind == "timer" ? Timers.FmtTotal(Timers.Total) : "";
            runLabel.Foreground = Theme.Brush(Theme.Dim);
            runPause.Set(I18n.Tr(Timers.Paused ? "win.cc.resume" : "win.cc.pause"), c);
            runStop.Set(I18n.Tr("timer.stop"), c);
            return;
        }
        var parts = new[] { (int)(pick / 3600), (int)(pick % 3600 / 60), (int)(pick % 60) };
        var unitKeys = new[] { "timer.unitH", "timer.unitMin", "timer.unitSec" };
        for (var i = 0; i < 3; i++)
        {
            wheels[i].Text = parts[i].ToString("00");
            wheels[i].Foreground = Theme.Brush(parts[i] > 0 ? Theme.Text : Theme.Faint);
            units[i].Text = I18n.Tr(unitKeys[i]);
            units[i].Foreground = Theme.Brush(Theme.Dim);
        }
        var ok = pick > 0;
        startBtn.Background = Theme.Brush(ok ? Theme.Alpha(c, startBtn.IsMouseOver ? 1 : 0.9) : Theme.Alpha(Theme.Text, 0.08));
        startText.Text = ok ? I18n.Tr("timer.start", ("t", Timers.Fmt(pick))) : I18n.Tr("timer.pick");
        startText.Foreground = Theme.Brush(ok ? Theme.Hex("#1c1c1e") : Theme.Faint);
        foreach (var (b, t, min) in presets)
        {
            b.Background = Theme.Brush(Theme.Alpha(Theme.Text, b.IsMouseOver ? 0.16 : 0.08));
            t.Text = min >= 60 ? I18n.Tr("timer.hours", ("n", min / 60)) : I18n.Tr("timer.min", ("n", min));
            t.Foreground = Theme.Brush(Theme.Text);
        }
        stopwatch.Set(I18n.Tr("timer.stopwatch"), c);
    }

    // ------------------------------------------------------------------ the self-test renders it without showing it
    public void PrepareForShot(bool timer)
    {
        open = true;
        Page(timer, instant: true);
        Paint();
        panel.BeginAnimation(OpacityProperty, null); panel.Opacity = 1;
        panelScale.BeginAnimation(ScaleTransform.ScaleXProperty, null); panelScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        panelScale.ScaleX = panelScale.ScaleY = 1;
    }
    public FrameworkElement Panel => panel;
}
