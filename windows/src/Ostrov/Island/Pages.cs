// The island's music and volume pages, laid out like their Linux twins (island/views/*.qml):
// compact (cover · title · bars), peek (a new track for a few seconds), player (cover, title,
// lyric line, progress, controls) and the volume OSD.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Ostrov.Core;
using Ostrov.Services;

namespace Ostrov.Island;

public abstract class PageView : Canvas
{
    protected PageView()
    {
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Top;
        Opacity = 0;
        IsHitTestVisible = false;
        ClipToBounds = true;
    }
    public abstract double WantW { get; }
    public abstract double WantH { get; }
    /// <summary>Show the current state (track, theme, language).</summary>
    public abstract void Refresh();
    /// <summary>Called several times a second while the page is shown (position, lyrics).</summary>
    public virtual void Tick() { }
}

// ---------------------------------------------------------------------------------- compact
public sealed class CompactPage : PageView
{
    readonly Cover cover = new(21, 6);
    readonly Canvas clipBox = new() { ClipToBounds = true, Height = 30 };
    readonly TextBlock still = Ui.Text(13, FontWeights.SemiBold);
    readonly TextBlock moving = Ui.Text(13, FontWeights.SemiBold);
    readonly TranslateTransform shift = new();
    readonly Bars bars = new(5, 15, 3, 3);
    double textW;
    bool shown;
    string glideFor = "";

    public CompactPage()
    {
        Height = 30;
        Ui.Place(cover, 5, 4.5);
        moving.TextTrimming = TextTrimming.None;
        moving.Visibility = Visibility.Hidden;
        moving.RenderTransform = shift;
        clipBox.Children.Add(still);
        clipBox.Children.Add(moving);
        Ui.Place(clipBox, 34, 0);
        Ui.Place(still, 0, 6.5); Ui.Place(moving, 0, 6.5);
        Children.Add(cover); Children.Add(clipBox); Children.Add(bars);
        Ui.Place(bars, 0, 7.5);
    }

    public override double WantW => Math.Min(340, Math.Max(200, textW + 112));
    public override double WantH => 30;

    public override void Refresh()
    {
        cover.Show(Media.Cover);
        still.Text = moving.Text = Media.Title;
        textW = Ui.Measure(still, Media.Title);
        Width = WantW;
        clipBox.Width = still.Width = Width - 34 - 52;
        Canvas.SetLeft(bars, Width - 13 - bars.Width);
        var color = Theme.Brush(Media.Playing ? Theme.Text : Theme.Dim);
        still.Foreground = moving.Foreground = color;
        bars.Fill = Theme.Brush(Media.Playing ? Media.Accent : Theme.Faint);
        bars.Active = Media.Playing;
        Glide();
    }

    // a title longer than the box glides back and forth while playing (never in eco mode)
    void Glide()
    {
        var overflow = textW - clipBox.Width;
        var want = overflow > 4 && Media.Playing && shown && !Config.Bool("effects.eco");
        var key = want ? Media.Title + "|" + clipBox.Width : "";
        if (key == glideFor) return;          // already gliding this title (or already still)
        glideFor = key;
        still.Visibility = want ? Visibility.Hidden : Visibility.Visible;
        moving.Visibility = want ? Visibility.Visible : Visibility.Hidden;
        shift.BeginAnimation(TranslateTransform.XProperty, null);
        shift.X = 0;
        if (!want) return;
        var move = TimeSpan.FromMilliseconds(overflow * 30);
        var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
        var a = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever };
        var t = TimeSpan.FromMilliseconds(2400);
        a.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(t)));
        t += move;
        a.KeyFrames.Add(new EasingDoubleKeyFrame(-overflow, KeyTime.FromTimeSpan(t), ease));
        t += TimeSpan.FromMilliseconds(1800);
        a.KeyFrames.Add(new DiscreteDoubleKeyFrame(-overflow, KeyTime.FromTimeSpan(t)));
        t += move;
        a.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(t), ease));
        Timeline.SetDesiredFrameRate(a, 30);
        shift.BeginAnimation(TranslateTransform.XProperty, a);
    }

    public void Shown(bool on)
    {
        if (on == shown) return;
        shown = on;
        Glide();
    }
}

// ---------------------------------------------------------------------------------- peek
public sealed class PeekPage : PageView
{
    readonly Cover cover = new(40, 11);
    readonly TextBlock title = Ui.Text(15, FontWeights.SemiBold, display: true);
    readonly TextBlock artist = Ui.Text(13, FontWeights.Normal);
    readonly Bars bars = new(6, 22, 3, 3.5);

    public PeekPage()
    {
        Width = 380; Height = 58;
        Ui.Place(cover, 9, 9);
        Ui.Place(title, 60, 9); Ui.Place(artist, 60, 30);
        title.Width = artist.Width = Width - 60 - 62;
        Ui.Place(bars, Width - 20 - bars.Width, 18);
        Children.Add(cover); Children.Add(title); Children.Add(artist); Children.Add(bars);
    }

    public override double WantW => 380;
    public override double WantH => 58;

    public override void Refresh()
    {
        cover.Show(Media.Cover);
        title.Text = Media.Title;
        artist.Text = Media.Artist != "" ? Media.Artist : Media.Source;
        title.Foreground = Theme.Brush(Theme.Text);
        artist.Foreground = Theme.Brush(Theme.Dim);
        bars.Fill = Theme.Brush(Media.Playing ? Media.Accent : Theme.Faint);
        bars.Active = Media.Playing;
    }
}

// ---------------------------------------------------------------------------------- player
public sealed class PlayerPage : PageView
{
    readonly Cover cover = new(64, 14);
    readonly TextBlock title = Ui.Text(17, FontWeights.SemiBold, display: true);
    readonly TextBlock artist = Ui.Text(15, FontWeights.Normal);
    readonly Bars bars = new(6, 22, 3, 3);
    readonly TextBlock lyric = Ui.Text(14, FontWeights.Medium);
    readonly Border lyricHit = new() { Background = Brushes.Transparent, Cursor = Cursors.Hand, Height = 28 };
    readonly TranslateTransform lift = new();
    readonly TextBlock elapsed = Ui.Text(11, FontWeights.Medium, tabular: true);
    readonly TextBlock remaining = Ui.Text(11, FontWeights.Medium, tabular: true);
    readonly Border seek = new() { Background = Brushes.Transparent, Height = 20, Cursor = Cursors.Hand };
    readonly Border track = new() { VerticalAlignment = VerticalAlignment.Center, Height = 6, CornerRadius = new CornerRadius(3) };
    readonly Border fill = new() { HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(3) };
    readonly IconButton prev = new("\ue5a4", 25), play = new("\ue3d0", 31), next = new("\ue5a6", 25);
    readonly StackPanel controls = new() { Orientation = Orientation.Horizontal };
    double dragFrac = -1;
    string shownLine = "";
    bool lyrics;

    public PlayerPage()
    {
        Width = 424;
        Ui.Place(cover, 20, 20);
        title.Width = artist.Width = Width - 98 - 70;
        Ui.Place(title, 98, 27); Ui.Place(artist, 98, 52);
        Ui.Place(bars, Width - 22 - bars.Width, 41);

        lyric.Width = Width - 40;
        lyric.RenderTransform = lift;
        Ui.Place(lyric, 20, 94);
        lyricHit.Width = Width - 28;
        Ui.Place(lyricHit, 14, 88);
        lyricHit.MouseLeftButtonDown += (_, e) => e.Handled = true;
        lyricHit.MouseLeftButtonUp += (_, e) => { e.Handled = true; Lyrics.Next(); };
        lyricHit.MouseRightButtonUp += (_, e) => { e.Handled = true; Lyrics.Reset(); };
        lyricHit.MouseWheel += (_, e) => { e.Handled = true; Lyrics.Shift(e.Delta > 0 ? 0.25 : -0.25); };

        elapsed.Width = remaining.Width = 40;
        remaining.TextAlignment = TextAlignment.Right;
        var grid = new Grid();
        grid.Children.Add(track);
        track.Child = fill;
        seek.Child = grid;
        seek.Width = Width - 132;
        seek.MouseEnter += (_, _) => SeekLook();
        seek.MouseLeave += (_, _) => SeekLook();
        seek.MouseLeftButtonDown += (_, e) => { e.Handled = true; if (!Media.CanSeek) return; seek.CaptureMouse(); dragFrac = FracAt(e); Tick(); };
        seek.MouseMove += (_, e) => { if (seek.IsMouseCaptured) { dragFrac = FracAt(e); Tick(); } };
        seek.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            if (!seek.IsMouseCaptured) return;
            seek.ReleaseMouseCapture();
            Media.Seek(dragFrac * Media.Length);
            dragFrac = -1;
            SeekLook();
        };

        prev.Clicked = Media.Previous;
        play.Clicked = Media.TogglePlay;
        next.Clicked = Media.Next;
        controls.Children.Add(prev);
        controls.Children.Add(new Border { Width = 16 });
        controls.Children.Add(play);
        controls.Children.Add(new Border { Width = 16 });
        controls.Children.Add(next);

        foreach (UIElement el in new UIElement[] { cover, title, artist, bars, lyric, lyricHit, elapsed, seek, remaining, controls })
            Children.Add(el);
        Lay();
    }

    public override double WantW => 424;
    public override double WantH => lyrics ? 212 : 188;

    void Lay()
    {
        Height = WantH;
        lyric.Visibility = lyricHit.Visibility = lyrics ? Visibility.Visible : Visibility.Collapsed;
        var seekY = lyrics ? 124 : 100;
        Ui.Place(seek, 66, seekY);
        Ui.Place(elapsed, 20, seekY + 3);
        Ui.Place(remaining, Width - 20 - 40, seekY + 3);
        controls.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Ui.Place(controls, (Width - controls.DesiredSize.Width) / 2, (lyrics ? 152 : 128) + 18 - controls.DesiredSize.Height / 2);
    }

    public override void Refresh()
    {
        if (lyrics != Lyrics.HasLyrics) { lyrics = Lyrics.HasLyrics; Lay(); }
        cover.Show(Media.Cover);
        title.Text = Media.Title;
        artist.Text = Media.Artist != "" ? Media.Artist : Media.Source != "" ? Media.Source : "—";
        title.Foreground = Theme.Brush(Theme.Text);
        artist.Foreground = Theme.Brush(Theme.Dim);
        lyric.Foreground = Theme.Brush(Theme.Alpha(Theme.Text, 0.9));
        elapsed.Foreground = remaining.Foreground = Theme.Brush(Theme.Faint);
        fill.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.9));
        bars.Fill = Theme.Brush(Media.Playing ? Media.Accent : Theme.Faint);
        bars.Active = Media.Playing;
        play.Glyph = Media.Playing ? "\ue39e" : "\ue3d0";
        prev.EnabledLook = Media.CanPrevious;
        next.EnabledLook = Media.CanNext;
        play.Paint();
        SeekLook();
        Tick();
    }

    void SeekLook()
    {
        var big = seek.IsMouseOver || dragFrac >= 0;
        track.Height = big ? 9 : 6;
        track.CornerRadius = fill.CornerRadius = new CornerRadius(track.Height / 2);
        track.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.18));
        Tick();
    }

    double FracAt(MouseEventArgs e) => Math.Clamp(e.GetPosition(seek).X / seek.Width, 0, 1);

    public override void Tick()
    {
        var len = Media.Length;
        var frac = dragFrac >= 0 ? dragFrac : len > 0 ? Math.Min(1, Media.Position / len) : 0;
        elapsed.Text = Media.Fmt(frac * len);
        remaining.Text = "-" + Media.Fmt(len - frac * len);
        fill.Width = Math.Max(track.Height, seek.Width * frac);
        if (lyrics) SwapLine(Lyrics.Current);
    }

    // the lyric line cross-fades: out and up, then in from below with a little overshoot
    void SwapLine(string line)
    {
        if (line == shownLine) return;
        shownLine = line;
        if (Opacity <= 0) { lyric.Text = line; return; }
        var outA = new DoubleAnimation(0, TimeSpan.FromMilliseconds(140)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
        outA.Completed += (_, _) =>
        {
            if (shownLine != line) return;
            lyric.Text = line;
            lift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(5, 0, TimeSpan.FromMilliseconds(320))
            { EasingFunction = new BackEase { Amplitude = 0.6, EasingMode = EasingMode.EaseOut } });
            lyric.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase() });
        };
        lift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-4, TimeSpan.FromMilliseconds(140)));
        lyric.BeginAnimation(OpacityProperty, outA);
    }
}

// ---------------------------------------------------------------------------------- volume OSD
public sealed class OsdPage : PageView
{
    readonly TextBlock glyph = new() { FontFamily = Theme.Icons, FontSize = 17, IsHitTestVisible = false };
    readonly Border track = new() { Height = 6, CornerRadius = new CornerRadius(3) };
    readonly Border fill = new() { Height = 6, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left };
    readonly TextBlock value = Ui.Text(13, FontWeights.SemiBold, tabular: true);

    public OsdPage()
    {
        Width = 300; Height = 34;
        Ui.Place(glyph, 15, 7);
        track.Width = Width - 46 - 56;
        track.Child = fill;
        Ui.Place(track, 46, 14);
        value.Width = 40;
        value.TextAlignment = TextAlignment.Right;
        Ui.Place(value, Width - 16 - 40, 8.5);
        Children.Add(glyph); Children.Add(track); Children.Add(value);
    }

    public override double WantW => 300;
    public override double WantH => 34;

    public override void Refresh()
    {
        glyph.Text = Audio.Glyph;
        glyph.Foreground = value.Foreground = Theme.Brush(Theme.Text);
        track.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.16));
        fill.Background = Theme.Brush(Audio.Muted ? Theme.Faint : Theme.Text);
        var to = Math.Max(6, track.Width * (Audio.Muted ? 0 : Math.Min(1, Audio.Volume)));
        if (Opacity <= 0) { fill.BeginAnimation(WidthProperty, null); fill.Width = to; }
        else fill.BeginAnimation(WidthProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(220))
             { EasingFunction = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut } });
        value.Text = Audio.Muted ? I18n.Tr("volume.muted") : Math.Round(Audio.Volume * 100).ToString(I18n.Culture);
    }
}
