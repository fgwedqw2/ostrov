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

namespace Ostrov.Island;

public partial class IslandWindow : Window
{
    // ------------------------------------------------------------------ pages
    sealed record Page(FrameworkElement View, Func<double> Width, Func<double> Height, bool Solid = false, bool Big = false);
    readonly Dictionary<string, Page> pages = new();

    string mode = "";
    public string Mode => mode;
    public Size PillSize => new(w.Value, h.Value);

    // ------------------------------------------------------------------ shape
    readonly Spring w = new(112), h = new(30), r = new(15);
    readonly Spring scale = new(1) { Stiffness = 520, Damping = 30, Epsilon = 0.001 };
    readonly RectangleGeometry clip = new();
    readonly DispatcherTimer clock = new(DispatcherPriority.Background);
    readonly DispatcherTimer topmost = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(4) };
    IntPtr hwnd;

    public IslandWindow()
    {
        InitializeComponent();
        FontFamily = Theme.Font;
        IdleWxIcon.FontFamily = Theme.Icons;
        Pages.Clip = clip;

        pages["idle"] = new Page(IdlePage, IdleWidth, () => 30);

        w.Moved += Layout; h.Moved += Layout; r.Moved += Layout;
        scale.Moved += () => { PillScale.ScaleX = PillScale.ScaleY = scale.Value; };

        Pill.MouseEnter += (_, _) => Hover(true);
        Pill.MouseLeave += (_, _) => Hover(false);
        Pill.MouseLeftButtonDown += (_, _) => scale.To(0.97);
        Pill.MouseLeftButtonUp += (_, _) => { scale.To(Pill.IsMouseOver ? HoverScale() : 1); Click(MouseButton.Left); };
        Pill.MouseRightButtonUp += (_, e) => { e.Handled = true; Click(MouseButton.Right); };

        clock.Tick += (_, _) => TickClock();
        topmost.Tick += (_, _) => { if (hwnd != IntPtr.Zero) Native.KeepOnTop(hwnd); };

        Theme.Changed += ApplyTheme;
        I18n.Changed += () => TickClock();
        Config.Changed += key => { if (key == "" || key.StartsWith("appearance.")) Place(); };
        SystemEvents.DisplaySettingsChanged += (_, _) => Dispatcher.BeginInvoke(Place);

        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle;
            // no Alt+Tab entry, no focus stealing when clicked
            Native.AddExStyle(hwnd, Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);
        };
        Loaded += (_, _) =>
        {
            Place();
            ApplyTheme();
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
    /// <summary>Re-evaluate which page to show and move the capsule there.</summary>
    public void Update(bool snap = false)
    {
        var next = "idle";
        if (next != mode)
        {
            var old = mode;
            mode = next;
            foreach (var (name, page) in pages) Fade(page.View, name == mode);
            Log.Info($"island: {(old == "" ? "-" : old)} -> {mode}");
        }
        var p = pages[mode];
        var tw = p.Width();
        var th = p.Height();
        var tr = th <= 40 ? th / 2 : p.Big ? 36 : 28;
        if (snap) { w.Snap(tw); h.Snap(th); r.Snap(tr); }
        else { w.To(tw); h.To(th); r.To(tr); }
        ApplyTheme();
    }

    static void Fade(FrameworkElement el, bool on)
    {
        el.IsHitTestVisible = on;
        var anim = new DoubleAnimation(on ? 1 : 0, TimeSpan.FromMilliseconds(on ? 200 : 120))
        {
            BeginTime = on ? TimeSpan.FromMilliseconds(60) : TimeSpan.Zero,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        el.BeginAnimation(OpacityProperty, anim);
    }

    void Layout()
    {
        Pill.Width = Math.Max(0, w.Value);
        Pill.Height = Math.Max(0, h.Value);
        Canvas.SetLeft(Pill, Math.Round((Width - w.Value) / 2));
        var radius = Math.Max(0, Math.Min(r.Value, Math.Min(w.Value, h.Value) / 2));
        Shape.CornerRadius = new CornerRadius(radius);
        clip.Rect = new Rect(0, 0, Math.Max(0, w.Value), Math.Max(0, h.Value));
        clip.RadiusX = clip.RadiusY = radius;
    }

    void ApplyTheme()
    {
        var solid = pages.TryGetValue(mode, out var p) && p.Solid;
        Shape.Background = Theme.Brush(Theme.Alpha(Theme.Bg, solid ? Math.Max(Theme.Opacity, 0.5) : Theme.Opacity));
        Foreground = Theme.Brush(Theme.Text);
        IdleClock.Foreground = Theme.Brush(Theme.Text);
        IdleDot.Fill = Theme.Brush(Theme.Faint);
        IdleWxTemp.Foreground = Theme.Brush(Theme.Alpha(Theme.Text, 0.85));
    }

    // ------------------------------------------------------------------ input
    bool hovered;
    double HoverScale() => mode is "idle" or "compact" ? 1.045 : 1;
    void Hover(bool on)
    {
        hovered = on;
        scale.To(on ? HoverScale() : 1);
    }

    void Click(MouseButton button)
    {
        if (button == MouseButton.Right) { OpenMenu(); return; }
    }

    // until the Control Center exists: a small menu on right click
    void OpenMenu()
    {
        var menu = new ContextMenu { Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, PlacementTarget = Pill };
        var settings = new MenuItem { Header = I18n.Tr("win.tray.settings") + "  (" + I18n.Tr("win.soon") + ")", IsEnabled = false };
        var quit = new MenuItem { Header = I18n.Tr("win.tray.quit") };
        quit.Click += (_, _) => Application.Current.Shutdown();
        menu.Items.Add(settings);
        menu.Items.Add(new Separator());
        menu.Items.Add(quit);
        menu.IsOpen = true;
    }

    /// <summary>A command from another Ostrov.exe (--call) or the tray.</summary>
    public string Call(string fn, string arg)
    {
        switch (fn)
        {
            case "ping": return "pong";
            case "show": Native.KeepOnTop(hwnd); return "ok";
            case "mode": return mode;
            default: return "unknown command: " + fn;
        }
    }

    // ------------------------------------------------------------------ idle page
    double IdleWidth()
    {
        IdlePage.Measure(new Size(double.PositiveInfinity, 30));
        return IdleWxTemp.Visibility == Visibility.Visible ? IdlePage.DesiredSize.Width + 30 : 112;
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
