// The island's weather card, timer pages and short pops, laid out like their Linux twins
// (WeatherCard, TimerView, TimerDoneView, PopView), and the ring and capsule button they use.
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Ostrov.Core;
using Ostrov.Services;

namespace Ostrov.Island;

/// <summary>A progress ring: a faint track and an arc from the top, clockwise.</summary>
public sealed class Ring : Canvas
{
    readonly Ellipse trackEl = new();
    readonly Path arc = new() { StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
    readonly double size, thick;

    public Ring(double size, double thickness)
    {
        this.size = size; thick = thickness;
        Width = Height = size;
        IsHitTestVisible = false;
        trackEl.Width = trackEl.Height = size;
        trackEl.StrokeThickness = arc.StrokeThickness = thickness;
        Children.Add(trackEl);
        Children.Add(arc);
    }

    public void Set(double progress, Color color)
    {
        trackEl.Stroke = Theme.Brush(Theme.Alpha(color, 0.22));
        arc.Stroke = Theme.Brush(color);
        progress = Math.Clamp(progress, 0, 1);
        double r = (size - thick) / 2, c = size / 2;
        if (progress >= 0.999) { arc.Data = new EllipseGeometry(new Point(c, c), r, r); return; }
        if (progress <= 0.001) { arc.Data = null; return; }
        var a = progress * 2 * Math.PI;
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(new Point(c, c - r), false, false);
            ctx.ArcTo(new Point(c + r * Math.Sin(a), c - r * Math.Cos(a)), new Size(r, r), 0, progress > 0.5, SweepDirection.Clockwise, true, true);
        }
        g.Freeze();
        arc.Data = g;
    }
}

/// <summary>A wide rounded button with an icon and a label (Repeat / Stop).</summary>
public sealed class CapsuleButton : Border
{
    readonly TextBlock icon = new() { FontFamily = Theme.IconsBold, FontSize = 15, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
    readonly TextBlock label = new() { FontFamily = Theme.Font, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    readonly bool primary;
    Color accent = Theme.Orange;
    public Action? Clicked;

    public CapsuleButton(string glyph, bool primary)
    {
        this.primary = primary;
        icon.Text = glyph;
        Height = 44;
        CornerRadius = new CornerRadius(22);
        Cursor = Cursors.Hand;
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        row.Children.Add(icon); row.Children.Add(label);
        Child = row;
        RenderTransformOrigin = new Point(0.5, 0.5);
        RenderTransform = new ScaleTransform(1, 1);
        MouseEnter += (_, _) => Paint();
        MouseLeave += (_, _) => { Paint(); Press(1); };
        MouseLeftButtonDown += (_, e) => { e.Handled = true; Press(0.95); };
        MouseLeftButtonUp += (_, e) => { e.Handled = true; Press(1); if (IsMouseOver) Clicked?.Invoke(); };
    }

    public void Set(string text, Color accentColor) { label.Text = text; accent = accentColor; Paint(); }

    void Paint()
    {
        Background = Theme.Brush(primary ? Theme.Alpha(accent, IsMouseOver ? 1 : 0.9) : Theme.Alpha(Theme.Text, IsMouseOver ? 0.2 : 0.12));
        icon.Foreground = label.Foreground = Theme.Brush(primary ? Theme.Hex("#1c1c1e") : Theme.Text);
    }

    void Press(double to)
    {
        var s = (ScaleTransform)RenderTransform;
        var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(to < 1 ? 80 : 220));
        s.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        s.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }
}

// ---------------------------------------------------------------------------------- weather card
public sealed class WeatherPage : PageView
{
    readonly TextBlock top = Ui.Text(12, FontWeights.Medium);
    readonly TextBlock temp = Ui.Text(42, FontWeights.Medium, display: true, tabular: true);
    readonly TextBlock icon = new() { FontFamily = Theme.Icons, FontSize = 28, IsHitTestVisible = false };
    readonly TextBlock name = Ui.Text(15, FontWeights.SemiBold);
    readonly TextBlock feels = Ui.Text(13, FontWeights.Normal, tabular: true);
    readonly TextBlock hilo = Ui.Text(13, FontWeights.Normal, tabular: true);
    readonly Border line = new() { Height = 1 };
    readonly Grid hours = new();

    public WeatherPage()
    {
        Width = 404; Height = 160;
        temp.TextTrimming = TextTrimming.None;
        top.Width = Width - 40;
        Ui.Place(top, 20, 14);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        temp.Margin = new Thickness(0, 0, 10, 0);
        temp.VerticalAlignment = icon.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(temp); row.Children.Add(icon);
        Ui.Place(row, 18, 30);
        var col = new StackPanel { Width = 200 };
        foreach (var t in new[] { name, feels, hilo }) { t.TextAlignment = TextAlignment.Right; t.Margin = new Thickness(0, 0, 0, 2); col.Children.Add(t); }
        Ui.Place(col, Width - 20 - 200, 18);
        line.Width = Width - 36;
        Ui.Place(line, 18, 88);
        hours.Width = Width - 36;
        for (var i = 0; i < 6; i++) hours.ColumnDefinitions.Add(new ColumnDefinition());
        Ui.Place(hours, 18, 96);
        Children.Add(top); Children.Add(row); Children.Add(col); Children.Add(line); Children.Add(hours);
    }

    public override double WantW => 404;
    public override double WantH => 160;

    public override void Refresh()
    {
        var w = Weather.Current;
        var city = Config.Str("weather.city");
        top.Text = (city != "" ? city + "  ·  " : "") + DateTime.Now.ToString(I18n.Lang == "ru" ? "dddd, d MMMM" : "dddd, MMMM d", I18n.Culture);
        top.Foreground = feels.Foreground = hilo.Foreground = Theme.Brush(Theme.Dim);
        temp.Foreground = name.Foreground = Theme.Brush(Theme.Text);
        line.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.09));
        if (w == null) return;
        temp.Text = Weather.Deg(w.Temp);
        icon.Text = Weather.Icon(w.Code, w.Day);
        icon.Foreground = Theme.Brush(Weather.ColorOf(w.Code, w.Day));
        name.Text = Weather.Name(w.Code);
        feels.Text = I18n.Tr("weather.feels", ("t", Weather.Deg(w.Feels)));
        hilo.Text = I18n.Tr("weather.hiLo", ("hi", Weather.Deg(w.Hi)), ("lo", Weather.Deg(w.Lo)));
        hours.Children.Clear();
        for (var i = 0; i < w.Hours.Count && i < 6; i++)
        {
            var hr = w.Hours[i];
            var cell = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            var hh = Ui.Text(11, FontWeights.Medium, tabular: true);
            hh.Text = hr.H; hh.Foreground = Theme.Brush(Theme.Faint); hh.HorizontalAlignment = HorizontalAlignment.Center;
            var box = new Grid { Width = 30, Height = 18, Margin = new Thickness(0, 3, 0, 3) };
            var ic = new TextBlock
            {
                Text = Weather.Icon(hr.Code, hr.Day), FontFamily = Theme.Icons, FontSize = 16,
                Foreground = Theme.Brush(Weather.ColorOf(hr.Code, hr.Day)),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, hr.Pop >= 30 ? -6 : 0, 0, 0)
            };
            box.Children.Add(ic);
            if (hr.Pop >= 30)
            {
                var pop = Ui.Text(9, FontWeights.SemiBold);
                pop.Text = hr.Pop + "%"; pop.Foreground = Theme.Brush(Theme.Sky);
                pop.HorizontalAlignment = HorizontalAlignment.Center; pop.VerticalAlignment = VerticalAlignment.Bottom;
                pop.Margin = new Thickness(0, 0, 0, -7);
                box.Children.Add(pop);
            }
            var tt = Ui.Text(14, FontWeights.SemiBold, tabular: true);
            tt.Text = Weather.Deg(hr.Temp); tt.Foreground = Theme.Brush(Theme.Text); tt.HorizontalAlignment = HorizontalAlignment.Center;
            cell.Children.Add(hh); cell.Children.Add(box); cell.Children.Add(tt);
            Grid.SetColumn(cell, i);
            hours.Children.Add(cell);
        }
    }
}

// ---------------------------------------------------------------------------------- timer, opened
public sealed class TimerPage : PageView
{
    readonly Ring ring = new(40, 3.5);
    readonly TextBlock ringIcon = new() { FontFamily = Theme.Icons, FontSize = 16, IsHitTestVisible = false, Width = 40, TextAlignment = TextAlignment.Center };
    readonly TextBlock label = Ui.Text(12, FontWeights.Medium);
    readonly TextBlock time = Ui.Text(26, FontWeights.SemiBold, display: true, tabular: true);
    readonly Border pauseBtn = Round(), stopBtn = Round();
    readonly TextBlock pauseIcon = new() { FontFamily = Theme.Icons, FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock stopIcon = new() { FontFamily = Theme.IconsBold, FontSize = 15, Text = "\ue4f6", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

    static Border Round() => new() { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Cursor = Cursors.Hand };

    public TimerPage()
    {
        Width = 316; Height = 66;
        Ui.Place(ring, 14, 13);
        Ui.Place(ringIcon, 14, 23);
        label.Width = time.Width = 150;
        time.TextTrimming = TextTrimming.None;
        Ui.Place(label, 66, 10); Ui.Place(time, 66, 24);
        pauseBtn.Child = pauseIcon; stopBtn.Child = stopIcon;
        Ui.Place(pauseBtn, Width - 12 - 40 - 8 - 40, 13);
        Ui.Place(stopBtn, Width - 12 - 40, 13);
        Wire(pauseBtn, Timers.Pause);
        Wire(stopBtn, () => { Timers.Stop(); Sounds.Play("tick"); });
        foreach (UIElement el in new UIElement[] { ring, ringIcon, label, time, pauseBtn, stopBtn }) Children.Add(el);
    }

    void Wire(Border b, Action act)
    {
        b.MouseEnter += (_, _) => Refresh();
        b.MouseLeave += (_, _) => Refresh();
        b.MouseLeftButtonDown += (_, e) => e.Handled = true;
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (b.IsMouseOver) act(); };
    }

    public override double WantW => 316;
    public override double WantH => 66;

    public override void Refresh()
    {
        var c = Timers.Color;
        ringIcon.Text = Timers.Kind == "stopwatch" ? "\ue492" : "\ue2b8";
        ringIcon.Foreground = Theme.Brush(c);
        label.Text = Timers.Kind == "stopwatch" ? I18n.Tr("timer.stopwatch") : I18n.Tr(Timers.Paused ? "timer.paused" : "timer.timer");
        label.Foreground = Theme.Brush(Theme.Dim);
        pauseIcon.Text = Timers.Paused ? "\ue3d0" : "\ue39e";
        pauseIcon.Foreground = Theme.Brush(c);
        stopIcon.Foreground = Theme.Brush(Theme.Text);
        pauseBtn.Background = Theme.Brush(Theme.Alpha(c, pauseBtn.IsMouseOver ? 0.38 : 0.28));
        stopBtn.Background = Theme.Brush(Theme.Alpha(Theme.Text, stopBtn.IsMouseOver ? 0.2 : 0.12));
        Tick();
    }

    public override void Tick()
    {
        ring.Set(Timers.Frac, Timers.Color);
        time.Text = Timers.Text;
        time.Foreground = Theme.Brush(Timers.Paused ? Theme.Dim : Timers.Color);
    }
}

// ---------------------------------------------------------------------------------- timer done
public sealed class TimerDonePage : PageView
{
    readonly Border bell = new() { Width = 40, Height = 40, CornerRadius = new CornerRadius(20) };
    readonly TextBlock bellIcon = new() { FontFamily = Theme.Icons, FontSize = 19, Text = "\ue5e8", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(0.5, 0.3) };
    readonly Ellipse pulse = new() { StrokeThickness = 2, Width = 40, Height = 40, Opacity = 0, IsHitTestVisible = false };
    readonly TextBlock of = Ui.Text(12, FontWeights.Medium);
    readonly TextBlock done = Ui.Text(18, FontWeights.SemiBold, display: true);
    readonly TextBlock over = Ui.Text(20, FontWeights.SemiBold, display: true, tabular: true);
    readonly CapsuleButton repeat = new("\ue036", false), stop = new("\ue4f6", true);
    readonly RotateTransform wiggle = new();
    bool animating;

    public TimerDonePage()
    {
        Width = 384; Height = 128;
        bellIcon.RenderTransform = wiggle;
        bell.Child = bellIcon;
        Ui.Place(bell, 16, 16);
        Ui.Place(pulse, 16, 16);
        Ui.Place(of, 68, 15); Ui.Place(done, 68, 31);
        of.Width = done.Width = 200;
        over.Width = 110; over.TextAlignment = TextAlignment.Right;
        Ui.Place(over, Width - 18 - 110, 24);
        repeat.Width = stop.Width = (Width - 42) / 2;
        Ui.Place(repeat, 16, 70); Ui.Place(stop, 16 + repeat.Width + 10, 70);
        repeat.Clicked = Timers.Repeat;
        stop.Clicked = () => { Timers.Dismiss(); Sounds.Play("tick"); };
        foreach (UIElement el in new UIElement[] { pulse, bell, of, done, over, repeat, stop }) Children.Add(el);
    }

    public override double WantW => 384;
    public override double WantH => 128;

    public override void Refresh()
    {
        var c = Timers.Color;
        bell.Background = Theme.Brush(Theme.Alpha(c, 0.25));
        bellIcon.Foreground = over.Foreground = Theme.Brush(c);
        pulse.Stroke = Theme.Brush(c);
        of.Text = I18n.Tr("timer.doneOf", ("t", Timers.FmtTotal(Timers.Last)));
        of.Foreground = Theme.Brush(Theme.Dim);
        done.Text = I18n.Tr("timer.done");
        done.Foreground = Theme.Brush(Theme.Text);
        repeat.Set(I18n.Tr("timer.repeat"), c);
        stop.Set(I18n.Tr("timer.stop"), c);
        Tick();
    }

    public override void Tick() => over.Text = "−" + Timers.Fmt(Math.Floor(Timers.Overtime));

    /// <summary>The bell wiggles and a ring pulses out while it rings and the page is shown.</summary>
    public void Animate(bool on)
    {
        if (on == animating) return;
        animating = on;
        if (!on)
        {
            wiggle.BeginAnimation(RotateTransform.AngleProperty, null);
            pulse.BeginAnimation(WidthProperty, null); pulse.BeginAnimation(HeightProperty, null);
            pulse.BeginAnimation(OpacityProperty, null); pulse.BeginAnimation(Canvas.LeftProperty, null); pulse.BeginAnimation(Canvas.TopProperty, null);
            pulse.Opacity = 0;
            return;
        }
        var w = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever };
        double t = 0;
        foreach (var (to, ms) in new[] { (16.0, 70), (-14.0, 120), (10.0, 110), (-6.0, 100), (0.0, 90), (0.0, 700) })
        {
            t += ms;
            w.KeyFrames.Add(new EasingDoubleKeyFrame(to, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(t)), new QuadraticEase()));
        }
        Timeline.SetDesiredFrameRate(w, 30);
        wiggle.BeginAnimation(RotateTransform.AngleProperty, w);

        var cycle = TimeSpan.FromMilliseconds(1450);
        // grow from 40 to 60 around the same centre
        foreach (var (prop, from, to) in new[] { (WidthProperty, 40.0, 60.0), (HeightProperty, 40.0, 60.0), (Canvas.LeftProperty, 16.0, 6.0), (Canvas.TopProperty, 16.0, 6.0), (OpacityProperty, 0.6, 0.0) })
        {
            var a = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = cycle };
            a.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            a.KeyFrames.Add(new EasingDoubleKeyFrame(to, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1100)), new CubicEase()));
            a.KeyFrames.Add(new DiscreteDoubleKeyFrame(to, KeyTime.FromTimeSpan(cycle)));
            Timeline.SetDesiredFrameRate(a, 30);
            pulse.BeginAnimation(prop, a);
        }
    }
}

// ---------------------------------------------------------------------------------- pop
public sealed class PopPage : PageView
{
    readonly Border badge = new() { Width = 32, Height = 32, CornerRadius = new CornerRadius(16) };
    readonly TextBlock icon = new() { FontFamily = Theme.Icons, FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock title = Ui.Text(15, FontWeights.SemiBold, display: true);
    readonly TextBlock sub = Ui.Text(12, FontWeights.Normal, tabular: true);
    readonly Ellipse dot = new() { Width = 8, Height = 8 };
    readonly Border picture = new() { Width = 32, Height = 32, CornerRadius = new CornerRadius(9) };
    double textW;
    Pops.Pop? shown;

    public PopPage()
    {
        Height = 50;
        badge.Child = icon;
        Ui.Place(badge, 10, 9);
        Ui.Place(title, 54, 6); Ui.Place(sub, 54, 27);
        Ui.Place(picture, 10, 9);
        Children.Add(badge); Children.Add(picture); Children.Add(title); Children.Add(sub); Children.Add(dot);
    }

    public override double WantW => Math.Min(460, Math.Max(268, textW + 54 + 46));
    public override double WantH => 50;

    public override void Refresh()
    {
        if (Pops.Current != null) shown = Pops.Current;      // keep the last pop while the page fades out
        if (shown == null) return;
        icon.Text = shown.Icon;
        icon.Foreground = dot.Fill = Theme.Brush(shown.Color);
        badge.Background = Theme.Brush(Theme.Alpha(shown.Color, 0.24));
        var img = GameImage.Load(shown.Image);
        picture.Background = img != null ? new ImageBrush(img) { Stretch = Stretch.UniformToFill } : null;
        picture.Visibility = img != null ? Visibility.Visible : Visibility.Collapsed;
        badge.Visibility = img != null ? Visibility.Collapsed : Visibility.Visible;
        title.Text = shown.Title; sub.Text = shown.Sub;
        title.Foreground = Theme.Brush(Theme.Text);
        sub.Foreground = Theme.Brush(Theme.Dim);
        textW = Math.Max(Ui.Measure(title, shown.Title), Ui.Measure(sub, shown.Sub));
        Width = WantW;
        title.Width = sub.Width = Width - 54 - 40;
        Ui.Place(dot, Width - 20 - 8, 21);
    }
}

/// <summary>A notification: the app's logo, "app · now", the title and the text, like on Linux.</summary>
public sealed class NotifPage : PageView
{
    readonly Border pic = new() { Width = 46, Height = 46, CornerRadius = new CornerRadius(13) };
    readonly TextBlock bell = new() { FontFamily = Theme.Icons, FontSize = 21, Text = "\ue0ce", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock head = Ui.Text(11, FontWeights.Normal);
    readonly TextBlock title = Ui.Text(15, FontWeights.SemiBold, display: true);
    readonly TextBlock body = Ui.Text(13, FontWeights.Normal);
    Notifs.Notif? shown;

    public NotifPage()
    {
        Width = 412; Height = 78;
        pic.Child = bell;
        Ui.Place(pic, 14, 16);
        foreach (var t in new[] { head, title, body }) { t.Width = 412 - 72 - 20; t.TextTrimming = TextTrimming.CharacterEllipsis; Children.Add(t); }
        Children.Add(pic);
    }

    public override double WantW => 412;
    public override double WantH => 78;

    public override void Refresh()
    {
        if (Notifs.Current != null) shown = Notifs.Current;    // keep the last one while the page fades out
        if (shown == null) return;
        head.Text = (shown.App != "" ? shown.App + "  ·  " : "") + I18n.Tr("now");
        title.Text = shown.Title;
        body.Text = shown.Body;
        body.Visibility = shown.Body != "" ? Visibility.Visible : Visibility.Collapsed;
        // the three lines sit in the middle of the card, two when there is no text
        var top = shown.Body != "" ? 12 : 20;
        Ui.Place(head, 72, top); Ui.Place(title, 72, top + 16); Ui.Place(body, 72, top + 36);
        head.Foreground = Theme.Brush(Theme.Faint);
        title.Foreground = Theme.Brush(Theme.Text);
        body.Foreground = Theme.Brush(Theme.Dim);
        bell.Foreground = Theme.Brush(Theme.Text);
        pic.Background = shown.Icon != null
            ? new ImageBrush(shown.Icon) { Stretch = Stretch.UniformToFill }
            : Theme.Brush(Theme.Alpha(Theme.A3, 0.55));
        bell.Visibility = shown.Icon != null ? Visibility.Collapsed : Visibility.Visible;
    }
}
