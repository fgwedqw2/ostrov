// The island window: top centre of the primary screen, always on top, never takes focus.
// Which page is shown (Mode) is decided from the services' state, most urgent first; the
// capsule's width, height and corner radius follow the page on springs.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using Ostrov.Core;
using Ostrov.Services;

namespace Ostrov.Island;

public partial class IslandWindow : Window
{
    // ------------------------------------------------------------------ pages
    sealed record Page(FrameworkElement View, Func<double> Width, Func<double> Height, bool Solid = false, bool Big = false);
    readonly Dictionary<string, Page> pages = new();
    readonly CompactPage compact = new();
    readonly PeekPage peekPage = new();
    readonly PlayerPage player = new();
    readonly OsdPage osdPage = new();
    readonly WeatherPage weatherPage = new();
    readonly TimerPage timerPage = new();
    readonly TimerDonePage timerDonePage = new();
    readonly PopPage popPage = new();
    readonly NotifPage notifPage = new();
    readonly DotaLivePage dotaLive = new();
    readonly DotaEndPage dotaEnd = new();
    readonly Cs2LivePage csLive = new();
    readonly Cs2EndPage csEnd = new();
    PageView[] views = Array.Empty<PageView>();

    // the timer's small round bubble next to the capsule while it runs
    readonly Border bubble = new() { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Cursor = Cursors.Hand, Opacity = 0, IsHitTestVisible = false };
    readonly Ring bubbleRing = new(22, 2.5);
    readonly TextBlock bubbleIcon = new() { FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    bool bubbleShown;

    /// <summary>Right click, or a click on the plain clock: the Control Center (set by the app).</summary>
    public Action? OpenControlCenter;
    /// <summary>The window handle exists (hotkeys are bound to it).</summary>
    public event Action<IntPtr>? HwndReady;

    string mode = "";
    public string Mode => mode;
    public Size PillSize => new(w.Value, h.Value);

    // what the user did: clicked the capsule open, hovers it; what happened: a new track, a volume change
    bool pinned, hoverOpen, hoverBlocked, peek, osd, wxShow;
    readonly DateTime started = DateTime.Now;

    // ------------------------------------------------------------------ shape
    readonly Spring w = new(112), h = new(30), r = new(15);
    readonly Spring scale = new(1) { Stiffness = 520, Damping = 30, Epsilon = 0.001 };
    readonly RectangleGeometry clip = new();
    readonly LinearGradientBrush wash = new() { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
    readonly DispatcherTimer clock = new(DispatcherPriority.Background);
    readonly DispatcherTimer topmost = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(4) };
    readonly DispatcherTimer peekTimer = new() { Interval = TimeSpan.FromMilliseconds(3400) };
    readonly DispatcherTimer osdTimer = new() { Interval = TimeSpan.FromMilliseconds(1400) };
    readonly DispatcherTimer hoverIn = new() { Interval = TimeSpan.FromMilliseconds(280) };
    readonly DispatcherTimer hoverOut = new() { Interval = TimeSpan.FromMilliseconds(420) };
    readonly DispatcherTimer tick = new(DispatcherPriority.Render);
    readonly DispatcherTimer wxTimer = new() { Interval = TimeSpan.FromSeconds(7) };
    readonly DispatcherTimer gameTick = new() { Interval = TimeSpan.FromMilliseconds(500) };   // respawn / bomb countdowns
    IntPtr hwnd;

    public IslandWindow()
    {
        InitializeComponent();
        FontFamily = Theme.Font;
        IdleWxIcon.FontFamily = Theme.Icons;
        Pages.Clip = clip;
        wash.GradientStops.Add(new GradientStop(Colors.Transparent, 0));
        wash.GradientStops.Add(new GradientStop(Colors.Transparent, 0.55));
        wash.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
        Wash.Background = wash;

        views = new PageView[] { compact, peekPage, player, osdPage, weatherPage, timerPage, timerDonePage, popPage, notifPage, dotaLive, dotaEnd, csLive, csEnd };
        foreach (var pv in views) Pages.Children.Add(pv);
        pages["idle"] = new Page(IdlePage, IdleWidth, () => 30);
        pages["compact"] = new Page(compact, () => compact.WantW, () => 30);
        pages["peek"] = new Page(peekPage, () => 380, () => 58, Solid: true);
        pages["player"] = new Page(player, () => 424, () => player.WantH, Solid: true, Big: true);
        pages["osd"] = new Page(osdPage, () => 300, () => 34);
        pages["weather"] = new Page(weatherPage, () => 404, () => 160, Solid: true, Big: true);
        pages["timer"] = new Page(timerPage, () => 316, () => 66);
        pages["timerdone"] = new Page(timerDonePage, () => 384, () => 128, Big: true);
        pages["pop"] = new Page(popPage, () => popPage.WantW, () => 50);
        pages["notif"] = new Page(notifPage, () => 412, () => 78, Solid: true);
        pages["dota"] = new Page(dotaLive, () => dotaLive.WantW, () => 30);
        pages["dotaend"] = new Page(dotaEnd, () => 404, () => 132, Solid: true, Big: true);
        pages["cs2"] = new Page(csLive, () => csLive.WantW, () => 30);
        pages["cs2end"] = new Page(csEnd, () => 404, () => 132, Solid: true, Big: true);

        bubbleIcon.FontFamily = Theme.Icons;
        var bg = new Grid();
        bg.Children.Add(bubbleRing); bubbleRing.HorizontalAlignment = HorizontalAlignment.Center; bubbleRing.VerticalAlignment = VerticalAlignment.Center;
        bg.Children.Add(bubbleIcon);
        bubble.Child = bg;
        bubble.RenderTransformOrigin = new Point(0.5, 0.5);
        bubble.RenderTransform = new ScaleTransform(0.3, 0.3);
        bubble.MouseLeftButtonUp += (_, e) => { e.Handled = true; pinned = hoverOpen = false; Timers.Open = true; Sounds.Play("tick"); Update(); };
        bubble.MouseRightButtonUp += (_, e) => { e.Handled = true; Timers.Pause(); };
        Root.Children.Add(bubble);

        w.Moved += Layout; h.Moved += Layout; r.Moved += Layout;
        scale.Moved += () => { PillScale.ScaleX = PillScale.ScaleY = scale.Value; };

        Pill.MouseEnter += (_, _) => Hover(true);
        Pill.MouseLeave += (_, _) => Hover(false);
        Pill.MouseLeftButtonDown += (_, _) => scale.To(0.97);
        Pill.MouseLeftButtonUp += (_, _) => { scale.To(Pill.IsMouseOver ? HoverScale() : 1); Click(MouseButton.Left); };
        Pill.MouseRightButtonUp += (_, e) => { e.Handled = true; Click(MouseButton.Right); };
        Pill.MouseUp += (_, e) => { if (e.ChangedButton == MouseButton.Middle) Click(MouseButton.Middle); };
        Pill.MouseWheel += (_, e) => { if (Config.Bool("behavior.scrollVolume", true)) Audio.Nudge(e.Delta > 0); };

        clock.Tick += (_, _) => TickClock();
        topmost.Tick += (_, _) => { if (hwnd != IntPtr.Zero && IsVisible) Native.KeepOnTop(hwnd); };
        peekTimer.Tick += (_, _) => { peekTimer.Stop(); peek = false; Update(); };
        osdTimer.Tick += (_, _) => { osdTimer.Stop(); osd = false; Update(); };
        hoverIn.Tick += (_, _) =>
        {
            hoverIn.Stop();
            if (Pill.IsMouseOver && Config.Bool("behavior.hoverExpand", true) && !hoverBlocked
                && mode is not ("timer" or "timerdone" or "pop" or "notif" or "dotaend" or "cs2end")
                && (Media.HasMusic || Weather.Ok)) { hoverOpen = true; Update(); }
        };
        hoverOut.Tick += (_, _) => { hoverOut.Stop(); if (!Pill.IsMouseOver && hoverOpen) { hoverOpen = false; Update(); } };
        tick.Tick += (_, _) => player.Tick();
        wxTimer.Tick += (_, _) => { wxTimer.Stop(); wxShow = false; Update(); };
        Weather.Changed += () => Update();
        Weather.Morning += () => { wxShow = true; wxTimer.Stop(); wxTimer.Start(); Update(); };
        Timers.Changed += () => Update();
        Dota.Changed += () => Update();
        Cs2.Changed += () => Update();
        gameTick.Tick += (_, _) => Update();
        Timers.Tick += () =>
        {
            if (mode == "timer") timerPage.Tick();
            if (mode == "timerdone") { timerDonePage.Tick(); timerDonePage.Animate(Sounds.Ringing); }   // the ring stops after 90 s
            if (bubbleShown) BubbleLook();
        };
        Pops.Changed += () => Update();
        Notifs.Changed += () => Update();

        Media.Changed += () => Update();
        Media.TrackChanged += () =>
        {
            if ((DateTime.Now - started).TotalSeconds < 3 || !Config.Bool("behavior.peekOnTrackChange", true) || mode == "player") return;
            peek = true;
            peekTimer.Stop(); peekTimer.Start();
        };
        Lyrics.Changed += () => { if (mode == "player") Update(); else player.Refresh(); };
        Audio.Changed += () =>
        {
            if (!Config.Bool("modules.volumeOsd", true)) return;
            osd = true;
            osdTimer.Stop(); osdTimer.Start();
            Update();
        };
        Fullscreen.Changed += () => Update();
        Theme.Changed += () => Update();
        I18n.Changed += () => { TickClock(); Update(); };
        Config.Changed += key => { if (key == "" || key.StartsWith("appearance.")) Place(); };
        SystemEvents.DisplaySettingsChanged += (_, _) => Dispatcher.BeginInvoke(Place);

        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle;
            // no Alt+Tab entry, no focus stealing when clicked
            Native.AddExStyle(hwnd, Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);
            HwndReady?.Invoke(hwnd);
        };
        Loaded += (_, _) =>
        {
            Place();
            TickClock();
            Update(snap: true);
            topmost.Start();
        };
    }

    // ------------------------------------------------------------------ placement
    void Place()
    {
        var area = SystemParameters.WorkArea;
        Left = Math.Round((SystemParameters.PrimaryScreenWidth - Width) / 2);
        Top = Math.Min(area.Top, 0);
        Canvas.SetTop(Pill, Config.Num("appearance.offsetY", 6));
        Layout();
    }

    // ------------------------------------------------------------------ state
    // most urgent first, the same order as on Linux
    string Decide()
    {
        var music = Media.HasMusic;
        if (Fullscreen.Active) return "hidden";
        if (Timers.Done) return "timerdone";
        if ((pinned || hoverOpen) && music) return "player";
        if (Timers.Open && Timers.Kind != "") return "timer";
        if (Notifs.Current != null) return "notif";
        if (osd) return "osd";
        if (Dota.Result != null) return "dotaend";
        if (Cs2.Result != null) return "cs2end";
        if (Pops.Current != null) return "pop";
        if (Dota.Live) return "dota";
        if (Cs2.Live) return "cs2";
        if (Weather.Ok && (wxShow || (hoverOpen && !music))) return "weather";
        if (peek && music) return "peek";
        if (music) return "compact";
        return "idle";
    }

    /// <summary>Re-evaluate which page to show and move the capsule there.</summary>
    public void Update(bool snap = false)
    {
        var next = Decide();
        if (next != mode)
        {
            var old = mode;
            mode = next;
            if (mode != "player") hoverOpen = hoverOpen && Pill.IsMouseOver;
            if (mode == "player") peek = false;
            if (mode is "idle" or "compact") Dispatcher.BeginInvoke(Weather.MaybeMorning, DispatcherPriority.Background);
            if (mode == "dotaend") { Dota.ShowResult(); Sounds.Play(Dota.Result?.Win == true ? "chime" : "pop"); }
            if (mode == "cs2end") { Cs2.ShowResult(); Sounds.Play(Cs2.Result?.Win == true ? "chime" : "pop"); }
            if (mode == "hidden") { Dota.PauseResult(); Cs2.PauseResult(); }
            else Dispatcher.BeginInvoke(Notifs.ReleaseHeld, DispatcherPriority.Background);
            foreach (var (name, page) in pages) Fade(page.View, name == mode);
            Fade(Wash, mode is "player" or "peek" or "pop" or "dotaend" or "cs2end", 400);
            SetHidden(mode == "hidden");
            Log.Info($"island: {(old == "" ? "-" : old)} -> {mode}");
        }
        foreach (var pv in views) pv.Refresh();
        IdleRefresh();
        compact.Shown(mode == "compact");
        timerDonePage.Animate(mode == "timerdone" && Sounds.Ringing);
        var counting = (mode == "dota" && Dota.Match is { Alive: false }) || (mode == "cs2" && Cs2.Match?.Bomb == "planted");
        if (counting) { if (!gameTick.IsEnabled) gameTick.Start(); } else gameTick.Stop();
        Timers.Open = Timers.Open && Timers.Kind != "";
        Timers.Pace();
        Bubble(Timers.Kind != "" && mode is not ("hidden" or "timer" or "timerdone"));
        // a hidden island keeps the size it had, so it comes back without a jump
        var p = pages[mode != "hidden" ? mode : Media.HasMusic ? "compact" : "idle"];
        var tw = p.Width();
        var th = p.Height();
        var tr = th <= 40 ? th / 2 : p.Big ? 36 : 28;
        if (snap) { w.Snap(tw); h.Snap(th); r.Snap(tr); scale.Snap(1); }
        else { w.To(tw); h.To(th); r.To(tr); }

        Levels.Running = Media.Playing && mode is "compact" or "peek" or "player";
        tick.Interval = TimeSpan.FromMilliseconds(Lyrics.HasLyrics ? 100 : 250);
        if (mode == "player" && Media.HasMusic) { if (!tick.IsEnabled) tick.Start(); } else tick.Stop();
        ApplyTheme();
    }

    static void Fade(UIElement el, bool on, int ms = 0)
    {
        el.IsHitTestVisible = on && el is not Border;
        var anim = new DoubleAnimation(on ? 1 : 0, TimeSpan.FromMilliseconds(ms > 0 ? ms : on ? 200 : 120))
        {
            BeginTime = on && ms == 0 ? TimeSpan.FromMilliseconds(60) : TimeSpan.Zero,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        el.BeginAnimation(OpacityProperty, anim);
    }

    // in a fullscreen game or video the window goes away completely, so it can't get in the way
    void SetHidden(bool on)
    {
        if (on)
        {
            var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(120));
            a.Completed += (_, _) => { if (mode == "hidden") Hide(); };
            Pill.BeginAnimation(OpacityProperty, a);
        }
        else if (!IsVisible || Pill.Opacity < 1)
        {
            if (!IsVisible) { Show(); Native.KeepOnTop(hwnd); }
            Pill.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(200)));
        }
    }

    void Layout()
    {
        Pill.Width = Math.Max(0, w.Value);
        Pill.Height = Math.Max(0, h.Value);
        Canvas.SetLeft(Pill, Math.Round((Width - w.Value) / 2));
        var radius = Math.Max(0, Math.Min(r.Value, Math.Min(w.Value, h.Value) / 2));
        Shape.CornerRadius = Wash.CornerRadius = new CornerRadius(radius);
        Canvas.SetLeft(bubble, Math.Round((Width + w.Value) / 2) + 7);
        Canvas.SetTop(bubble, Canvas.GetTop(Pill));
        clip.Rect = new Rect(0, 0, Math.Max(0, w.Value), Math.Max(0, h.Value));
        clip.RadiusX = clip.RadiusY = radius;
    }

    Color washColor;
    void ApplyTheme()
    {
        var solid = pages.TryGetValue(mode, out var p) && p.Solid;
        Shape.Background = Theme.Brush(Theme.Alpha(Theme.Bg, solid ? Math.Max(Theme.Opacity, 0.5) : Theme.Opacity));
        Foreground = Theme.Brush(Theme.Text);
        IdleClock.Foreground = Theme.Brush(Theme.Text);
        IdleDot.Fill = Theme.Brush(Theme.Faint);
        IdleWxTemp.Foreground = Theme.Brush(Theme.Alpha(Theme.Text, 0.85));
        // the cover's colour on the music pages; green / red / the pop's colour behind results and pops
        var tone = mode switch
        {
            "pop" => Pops.Current?.Color ?? washColor,
            "dotaend" => dotaEnd.Tone,
            "cs2end" => csEnd.Tone,
            _ => Media.Accent,
        };
        if (tone != washColor)
        {
            washColor = tone;
            var stops = mode is "pop" or "dotaend" or "cs2end" ? new[] { 0.26, 0.05, 0 } : new[] { 0.30, 0.06, 0 };
            for (var i = 0; i < 3; i++)
                wash.GradientStops[i].BeginAnimation(GradientStop.ColorProperty,
                    new ColorAnimation(Theme.Alpha(washColor, stops[i]), TimeSpan.FromMilliseconds(600)));
        }
    }

    // ------------------------------------------------------------------ input
    double HoverScale() => mode is "idle" or "compact" ? 1.045 : 1;
    void Hover(bool on)
    {
        scale.To(on ? HoverScale() : 1);
        Notifs.Hover(on);
        if (on) { hoverOut.Stop(); hoverIn.Stop(); hoverIn.Start(); }
        else { hoverIn.Stop(); hoverOut.Stop(); hoverOut.Start(); hoverBlocked = false; }
    }

    void Click(MouseButton button)
    {
        if (button == MouseButton.Right) { if (OpenControlCenter != null) OpenControlCenter(); else OpenMenu(); return; }
        if (button == MouseButton.Middle) { if (Config.Bool("behavior.middleClickPlayPause", true)) Media.TogglePlay(); return; }
        switch (mode)
        {
            case "player": Collapse(); return;
            case "osd": osd = false; Update(); return;
            case "weather": wxShow = false; Collapse(); return;
            case "pop": Pops.Dismiss(); return;
            case "notif": Notifs.Activate(); return;
            case "dotaend": Dota.DismissResult(); return;
            case "cs2end": Cs2.DismissResult(); return;
            case "timer": Timers.Open = false; Update(); return;
            case "timerdone": return;
        }
        if (!Media.HasMusic) { OpenControlCenter?.Invoke(); return; }
        pinned = true;
        peek = false;
        Update();
    }

    void Collapse()
    {
        pinned = false;
        hoverOpen = false;
        hoverBlocked = Pill.IsMouseOver;
        Update();
    }

    // until the Control Center exists: a small menu on right click
    void OpenMenu()
    {
        var menu = new ContextMenu { Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, PlacementTarget = Pill };
        var settings = new MenuItem { Header = I18n.Tr("win.tray.settings") };
        settings.Click += (_, _) => App.OpenSettings("");
        var quit = new MenuItem { Header = I18n.Tr("win.tray.quit") };
        quit.Click += (_, _) => Application.Current.Shutdown();
        menu.Items.Add(settings);
        menu.Items.Add(new Separator());
        menu.Items.Add(quit);
        menu.IsOpen = true;
    }

    /// <summary>Back to the plain state (for the self-test between shots).</summary>
    public void ResetState()
    {
        pinned = hoverOpen = peek = osd = wxShow = false;
        peekTimer.Stop(); osdTimer.Stop(); wxTimer.Stop();
        Update();
    }

    /// <summary>A command from another Ostrov.exe (--call) or the tray.</summary>
    public string Call(string fn, string arg)
    {
        switch (fn)
        {
            case "ping": return "pong";
            case "show": if (IsVisible) Native.KeepOnTop(hwnd); return "ok";
            case "mode": return mode;
            case "toggle":
                if (mode == "player") Collapse();
                else if (Media.HasMusic) { pinned = true; Update(); }
                return "ok";
            case "expand": if (Media.HasMusic) { pinned = true; Update(); } return "ok";
            case "collapse": Collapse(); return "ok";
            case "peek":
                if (!Media.HasMusic) return "no music";
                peek = true; peekTimer.Stop(); peekTimer.Start(); Update();
                return "ok";
            case "playpause": Media.TogglePlay(); return "ok";
            case "next": Media.Next(); return "ok";
            case "previous": Media.Previous(); return "ok";
            case "volume":
                switch (arg)
                {
                    case "up": Audio.Nudge(true); break;
                    case "down": Audio.Nudge(false); break;
                    case "mute": Audio.ToggleMute(); break;
                    default: return "volume up|down|mute";
                }
                return "ok";
            case "weather":
                if (!Weather.Ok) { _ = Weather.Refresh(); return "no weather yet"; }
                wxShow = true; wxTimer.Stop(); wxTimer.Start(); Update();
                return "ok";
            case "timer":
                if (!double.TryParse(arg.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var min) || min <= 0)
                    return "timer MINUTES";
                Timers.Start(min * 60); return "ok";
            case "stopwatch": Timers.StartStopwatch(); return "ok";
            case "stoptimer": Timers.Stop(); Timers.Dismiss(); return "ok";
            case "showtimer":
                if (Timers.Kind == "") return "no timer";
                pinned = hoverOpen = false; Timers.Open = true; Update(); return "ok";
            case "cc": OpenControlCenter?.Invoke(); return "ok";
            case "settings": App.OpenSettings(arg); return "ok";
            case "welcome": Settings.Wizard.Open(); return "ok";
            default: return "unknown command: " + fn;
        }
    }

    // ------------------------------------------------------------------ idle page
    double IdleWidth()
    {
        IdlePage.Measure(new Size(double.PositiveInfinity, 30));
        return IdleWxTemp.Visibility == Visibility.Visible ? IdlePage.DesiredSize.Width + 30 : 112;
    }

    void IdleRefresh()
    {
        var w = Weather.Ok ? Weather.Current : null;
        var vis = w != null ? Visibility.Visible : Visibility.Collapsed;
        IdleDot.Visibility = IdleWxIcon.Visibility = IdleWxTemp.Visibility = vis;
        if (w == null) return;
        IdleWxIcon.Text = Weather.Icon(w.Code, w.Day);
        IdleWxIcon.Foreground = Theme.Brush(Weather.ColorOf(w.Code, w.Day));
        IdleWxTemp.Text = Weather.Deg(w.Temp);
    }

    // ------------------------------------------------------------------ timer bubble
    void Bubble(bool on)
    {
        if (on) BubbleLook();
        if (on == bubbleShown) return;
        bubbleShown = on;
        bubble.IsHitTestVisible = on;
        bubble.BeginAnimation(OpacityProperty, new DoubleAnimation(on ? 1 : 0, TimeSpan.FromMilliseconds(200)));
        var s = (ScaleTransform)bubble.RenderTransform;
        var a = new DoubleAnimation(on ? 1 : 0.3, TimeSpan.FromMilliseconds(on ? 420 : 200))
        { EasingFunction = on ? new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut } : new CubicEase() };
        s.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        s.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }

    void BubbleLook()
    {
        var c = Timers.Paused ? Theme.Faint : Timers.Color;
        bubble.Background = Theme.Brush(Theme.Alpha(Theme.Bg, Math.Max(Theme.Opacity, 0.45)));
        bubbleRing.Set(Timers.Frac, c);
        bubbleIcon.Text = Timers.Kind == "stopwatch" ? "\ue492" : "\ue2b8";
        bubbleIcon.Foreground = Theme.Brush(c);
    }

    void TickClock()
    {
        var now = DateTime.Now;
        IdleClock.Text = now.ToString("HH:mm", I18n.Culture);
        // next tick right after the minute turns
        clock.Interval = TimeSpan.FromMilliseconds(60000 - now.Second * 1000 - now.Millisecond + 50);
        clock.Stop();
        clock.Start();
    }
}
