// The island's game pages, laid out like island/views/Dota*View.qml and Cs2*View.qml on Linux:
// a live line for each game (30 px high, sized to its content) and a result card (404 x 132).
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Ostrov.Core;
using Ostrov.Services;

namespace Ostrov.Island;

/// <summary>Local pictures (Dota heroes), decoded once.</summary>
public static class GameImage
{
    static readonly Dictionary<string, BitmapImage> cache = new();
    public static BitmapImage? Load(string? path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (cache.TryGetValue(path, out var b)) return b;
        try
        {
            if (!File.Exists(path)) return null;
            b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.UriSource = new Uri(path);
            b.DecodePixelWidth = 256;
            b.EndInit();
            b.Freeze();
            return cache[path] = b;
        }
        catch { return null; }
    }
}

/// <summary>A live line: items in a row, centred in a 30 px capsule.</summary>
public abstract class LineView : PageView
{
    protected readonly StackPanel Row = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    double rowW;

    protected LineView()
    {
        Height = 30;
        Children.Add(Row);
    }

    public override double WantW => rowW + 30;
    public override double WantH => 30;

    protected TextBlock Num(double size = 13)
    {
        var t = Ui.Text(size, FontWeights.SemiBold, tabular: true);
        t.VerticalAlignment = VerticalAlignment.Center;
        t.TextTrimming = TextTrimming.None;
        return t;
    }

    protected static TextBlock Icon(string glyph)
    {
        return new TextBlock { Text = glyph, FontFamily = Theme.Icons, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
    }

    protected static Ellipse Dot() => new() { Width = 3, Height = 3, VerticalAlignment = VerticalAlignment.Center };

    protected static StackPanel Group(double spacing, params UIElement[] items)
    {
        var g = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < items.Length; i++)
        {
            if (i > 0 && items[i] is FrameworkElement fe) fe.Margin = new Thickness(spacing, 0, 0, 0);
            g.Children.Add(items[i]);
        }
        return g;
    }

    static void Invalidate(UIElement e)
    {
        e.InvalidateMeasure();
        if (e is Panel p) foreach (UIElement c in p.Children) Invalidate(c);
        else if (e is Decorator d && d.Child != null) Invalidate(d.Child);
    }

    /// <summary>Lay the row out after its texts changed: 9 px between visible items.</summary>
    protected void Arrange()
    {
        var first = true;
        foreach (UIElement c in Row.Children)
        {
            if (c is not FrameworkElement fe) continue;
            fe.Margin = new Thickness(first || fe.Visibility != Visibility.Visible ? 0 : 9, 0, 0, 0);
            if (fe.Visibility == Visibility.Visible) first = false;
        }
        // a text change only marks its own TextBlock: without this the panels answer with last time's size
        Invalidate(Row);
        Row.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        rowW = Math.Ceiling(Row.DesiredSize.Width);
        Width = WantW;
        Ui.Place(Row, 15, Math.Round((30 - Row.DesiredSize.Height) / 2));
    }
}

/// <summary>A result card: picture, three lines, K/D/A on the right, four numbers below.</summary>
public abstract class ResultView : PageView
{
    protected readonly Border Pic = new() { Width = 56, Height = 56, CornerRadius = new CornerRadius(14) };
    protected readonly TextBlock Top = Ui.Text(12, FontWeights.Medium, tabular: true);
    protected readonly TextBlock Big = Ui.Text(21, FontWeights.SemiBold, display: true);
    protected readonly TextBlock Sub = Ui.Text(13, FontWeights.Normal, tabular: true);
    protected readonly TextBlock Kda = Ui.Text(22, FontWeights.SemiBold, display: true, tabular: true);
    readonly TextBlock kdaLabel = Ui.Text(11, FontWeights.Medium);
    readonly Border line = new() { Height = 1, Width = 404 - 32 };
    readonly (TextBlock label, TextBlock value)[] stats = new (TextBlock, TextBlock)[4];

    protected ResultView()
    {
        Width = 404; Height = 132;
        Ui.Place(Pic, 16, 16);
        Children.Add(Pic);
        var col = new StackPanel { Width = 200 };
        col.Children.Add(Top); col.Children.Add(Big); col.Children.Add(Sub);
        Ui.Place(col, 84, 16 + 28 - 33);
        Children.Add(col);
        var right = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
        Kda.HorizontalAlignment = kdaLabel.HorizontalAlignment = HorizontalAlignment.Right;
        right.Children.Add(Kda); right.Children.Add(kdaLabel);
        right.Width = 150;
        Kda.TextAlignment = kdaLabel.TextAlignment = TextAlignment.Right;
        Ui.Place(right, 404 - 18 - 150, 16 + 28 - 22);
        Children.Add(right);
        Ui.Place(line, 16, 86);
        Children.Add(line);
        for (var i = 0; i < 4; i++)
        {
            var l = Ui.Text(11, FontWeights.Medium);
            var v = Ui.Text(15, FontWeights.SemiBold, tabular: true);
            var c = new StackPanel { Width = (404 - 32) / 4.0 };
            c.Children.Add(l); c.Children.Add(v);
            Ui.Place(c, 16 + i * (404 - 32) / 4.0, 94);
            Children.Add(c);
            stats[i] = (l, v);
        }
    }

    public override double WantW => 404;
    public override double WantH => 132;
    public abstract Color Tone { get; }

    protected void Paint(string top, string big, Color bigColor, string sub, string kda, (string label, string value, Color color)[] numbers)
    {
        Top.Text = top; Big.Text = big; Sub.Text = sub; Kda.Text = kda;
        kdaLabel.Text = I18n.Tr("dota.kda");
        Top.Foreground = kdaLabel.Foreground = Theme.Brush(Theme.Faint);
        Big.Foreground = Theme.Brush(bigColor);
        Sub.Foreground = Theme.Brush(Theme.Dim);
        Kda.Foreground = Theme.Brush(Theme.Text);
        line.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.09));
        for (var i = 0; i < 4; i++)
        {
            stats[i].label.Text = numbers[i].label;
            stats[i].label.Foreground = Theme.Brush(Theme.Faint);
            stats[i].value.Text = numbers[i].value;
            stats[i].value.Foreground = Theme.Brush(numbers[i].color);
        }
    }

    protected static Color TodayColor(Today t) =>
        t.Games == 0 ? Theme.Text : t.Wins > t.Losses ? Theme.Hex("#30d158") : t.Wins < t.Losses ? Theme.Hex("#ff453a") : Theme.Text;
}

// ------------------------------------------------------------------------------------ Dota 2
public sealed class DotaLivePage : LineView
{
    readonly Border hero = new() { Width = 21, Height = 21, CornerRadius = new CornerRadius(6) };
    readonly TextBlock k, s1, d, s2, a, clock, roshText, aegisText;
    readonly TextBlock roshIcon = Icon("\ue916"), aegisIcon = Icon("\ue40a");
    readonly Ellipse dot = Dot();
    readonly StackPanel rosh, aegis;

    public DotaLivePage()
    {
        k = Num(); s1 = Num(); d = Num(); s2 = Num(); a = Num(); clock = Num(); roshText = Num(); aegisText = Num();
        s1.Text = s2.Text = " / ";
        clock.FontWeight = FontWeights.Medium;
        rosh = Group(4, roshIcon, roshText);
        aegis = Group(4, aegisIcon, aegisText);
        Row.Children.Add(hero);
        Row.Children.Add(Group(0, k, s1, d, s2, a));
        Row.Children.Add(dot);
        Row.Children.Add(clock);
        Row.Children.Add(rosh);
        Row.Children.Add(aegis);
    }

    public override void Refresh()
    {
        var m = Dota.Match;
        if (m == null) return;
        var img = GameImage.Load(m.Img);
        hero.Background = img != null ? new ImageBrush(img) { Stretch = Stretch.UniformToFill } : Theme.Brush(Theme.A1);
        k.Text = m.K.ToString(); d.Text = m.D.ToString(); a.Text = m.A.ToString();
        k.Foreground = a.Foreground = Theme.Brush(Theme.Text);
        d.Foreground = Theme.Brush(Theme.Alpha(Theme.Text, 0.78));
        s1.Foreground = s2.Foreground = dot.Fill = Theme.Brush(Theme.Faint);
        clock.Text = !m.Alive ? I18n.Tr("dota.respawn", ("n", Dota.Respawn)) : m.Paused ? I18n.Tr("dota.pause") : Dota.Clock(m.Clock);
        clock.Foreground = Theme.Brush(!m.Alive ? Theme.Hex("#ff453a") : Theme.Dim);
        // Roshan: time to the earliest respawn, then "≤" the end of the window
        rosh.Visibility = Dota.RoshMax > 0 ? Visibility.Visible : Visibility.Collapsed;
        var tone = Dota.RoshMin > 0 ? Theme.Alpha(Dota.RoshColor, 0.75) : Dota.RoshColor;
        roshIcon.Foreground = roshText.Foreground = Theme.Brush(tone);
        roshText.Text = Dota.RoshMin > 0 ? Dota.Clock(Dota.RoshMin) : "≤" + Dota.Clock(Dota.RoshMax);
        aegis.Visibility = Dota.AegisLeft > 0 ? Visibility.Visible : Visibility.Collapsed;
        aegisIcon.Foreground = aegisText.Foreground = Theme.Brush(Dota.AegisColor);
        aegisText.Text = Dota.Clock(Dota.AegisLeft);
        Arrange();
    }

    public override void Tick() => Refresh();       // the respawn countdown
}

public sealed class DotaEndPage : ResultView
{
    DotaEnd? r;
    public override Color Tone => r?.Win == true ? Theme.Hex("#30d158") : Theme.Hex("#ff453a");

    public override void Refresh()
    {
        if (Dota.Result != null) r = Dota.Result;      // keep it while the page fades out
        if (r == null) return;
        var img = GameImage.Load(r.Img);
        Pic.Background = img != null ? new ImageBrush(img) { Stretch = Stretch.UniformToFill } : Theme.Brush(Theme.A1);
        Pic.Child = null;
        var t = Dota.Today;
        Paint(I18n.Tr("dota.match", ("t", Dota.Clock(r.Dur))),
            I18n.Tr(r.Win ? "dota.win" : "dota.loss"), Tone,
            r.Name + (r.Lvl > 0 ? "  ·  " + I18n.Tr("dota.level", ("n", r.Lvl)) : ""),
            $"{r.K} / {r.D} / {r.A}",
            new[]
            {
                (I18n.Tr("dota.lastHits"), $"{r.Lh} / {r.Dn}", Theme.Text),
                ("GPM", r.Gpm.ToString(), Theme.Text),
                ("XPM", r.Xpm.ToString(), Theme.Text),
                (I18n.Tr("dota.today"), $"{t.Wins} – {t.Losses}", TodayColor(t)),
            });
    }
}

// ----------------------------------------------------------------------------- Counter-Strike 2
public sealed class Cs2LivePage : LineView
{
    readonly Border chip = new() { Height = 19, CornerRadius = new CornerRadius(6), MinWidth = 21, Padding = new Thickness(5, 0, 5, 0) };
    readonly TextBlock side = new() { FontSize = 11, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    readonly TextBlock us, colon, them, k, s1, d, s2, a, stateText;
    readonly TextBlock stateIcon = Icon("");
    readonly Ellipse dot1 = Dot(), dot2 = Dot();

    public Cs2LivePage()
    {
        side.FontFamily = Theme.Font;
        chip.Child = side;
        us = Num(); colon = Num(); them = Num(); k = Num(); s1 = Num(); d = Num(); s2 = Num(); a = Num(); stateText = Num();
        colon.Text = " : "; s1.Text = s2.Text = " / ";
        foreach (var t in new[] { k, s1, d, s2, a, stateText }) t.FontWeight = FontWeights.Medium;
        Row.Children.Add(chip);
        Row.Children.Add(Group(0, us, colon, them));
        Row.Children.Add(dot1);
        Row.Children.Add(Group(0, k, s1, d, s2, a));
        Row.Children.Add(dot2);
        Row.Children.Add(Group(4, stateIcon, stateText));
    }

    // what the round is doing, in one glance
    static (string icon, string text, Color color) State(CsLive m)
    {
        var red = Theme.Hex("#ff453a");
        if (m.Bomb == "planted" && Cs2.BombLeft >= 0) return ("\uee0a", Cs2.BombLeft + " " + I18n.Tr("cs2.sec"), red);
        if (m.Phase == "warmup") return ("", I18n.Tr("cs2.warmup"), Theme.Dim);
        if (m.Phase == "intermission") return ("", I18n.Tr("cs2.halftime"), Theme.Dim);
        if (!m.Alive) return ("\ue916", I18n.Tr("cs2.dead"), Theme.Faint);
        if (m.RPhase == "freezetime") return ("", Cs2.Money(m.Money), Theme.Hex("#30d158"));
        return ("\ue2a8", m.Hp.ToString(), m.Hp > 30 ? Theme.Dim : red);
    }

    public override void Refresh()
    {
        var m = Cs2.Match;
        if (m == null) return;
        var team = Cs2.TeamColor(m.Team);
        side.Text = m.Team;
        side.Foreground = Theme.Brush(team);
        chip.Background = Theme.Brush(Theme.Alpha(team, 0.2));
        us.Text = m.Us.ToString(); them.Text = m.Them.ToString();
        k.Text = m.K.ToString(); d.Text = m.D.ToString(); a.Text = m.A.ToString();
        us.Foreground = Theme.Brush(Theme.Text);
        them.Foreground = Theme.Brush(Theme.Alpha(Theme.Text, 0.78));
        colon.Foreground = s1.Foreground = s2.Foreground = dot1.Fill = dot2.Fill = Theme.Brush(Theme.Faint);
        k.Foreground = d.Foreground = a.Foreground = Theme.Brush(Theme.Dim);
        var (icon, text, color) = State(m);
        stateIcon.Text = icon;
        stateIcon.Visibility = icon == "" ? Visibility.Collapsed : Visibility.Visible;
        stateText.Text = text;
        stateIcon.Foreground = stateText.Foreground = Theme.Brush(color);
        Arrange();
    }

    public override void Tick() => Refresh();       // the bomb countdown
}

public sealed class Cs2EndPage : ResultView
{
    readonly TextBlock mark = new() { Text = "\ue1d6", FontSize = 28, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    CsEnd? r;
    bool Teams => r?.Win != null;
    public override Color Tone => !Teams || r!.Draw ? Theme.Alpha(Theme.Text, 0.6) : r.Win == true ? Theme.Hex("#30d158") : Theme.Hex("#ff453a");

    public Cs2EndPage() => mark.FontFamily = Theme.Icons;

    public override void Refresh()
    {
        if (Cs2.Result != null) r = Cs2.Result;
        if (r == null) return;
        var team = Cs2.TeamColor(r.Team);
        Pic.Background = Theme.Brush(Theme.Alpha(team, 0.2));
        mark.Foreground = Theme.Brush(team);
        Pic.Child = mark;
        var t = Cs2.Today;
        var kd = r.K / (double)Math.Max(1, r.D);
        Paint(r.Name + (r.Mode != "" ? "  ·  " + Cs2.ModeName(r.Mode) : ""),
            I18n.Tr(!Teams ? "cs2.over" : r.Draw ? "cs2.draw" : r.Win == true ? "cs2.win" : "cs2.loss"),
            Teams && !r.Draw ? Tone : Theme.Text,
            (Teams ? $"{r.Us} : {r.Them}  ·  " : "") + Dota.Clock(r.Dur),
            $"{r.K} / {r.D} / {r.A}",
            new[]
            {
                ("MVP", r.Mvps.ToString(), Theme.Text),
                (I18n.Tr("cs2.points"), r.Score.ToString(), Theme.Text),
                ("K/D", kd.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), kd >= 1 ? Theme.Text : Theme.Alpha(Theme.Text, 0.78)),
                (I18n.Tr("dota.today"), $"{t.Wins} – {t.Losses}", TodayColor(t)),
            });
    }
}
