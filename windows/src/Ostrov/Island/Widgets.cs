// Small pieces the island pages are built from: audio bars, a rounded cover, an icon button,
// a text helper. Plain code instead of XAML templates, so each page reads like its Linux twin.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Ostrov.Core;
using Ostrov.Services;

namespace Ostrov.Island;

/// <summary>Audio bars. Heights follow <see cref="Levels"/>; when paused they settle to a calm line.</summary>
public sealed class Bars : Canvas
{
    readonly Rectangle[] bars;
    readonly double maxH, minH, barW;
    const double Gap = 2.5;
    bool active;

    public Bars(int count, double maxHeight, double minHeight, double barWidth)
    {
        maxH = maxHeight; minH = minHeight; barW = barWidth;
        bars = new Rectangle[count];
        Width = count * barW + (count - 1) * Gap;
        Height = maxH;
        IsHitTestVisible = false;
        for (var i = 0; i < count; i++)
        {
            var b = new Rectangle { Width = barW, RadiusX = barW / 2, RadiusY = barW / 2, Height = minH };
            SetLeft(b, i * (barW + Gap));
            SetTop(b, (maxH - minH) / 2);
            Children.Add(b);
            bars[i] = b;
        }
        Levels.Tick += OnTick;
        Unloaded += (_, _) => Levels.Tick -= OnTick;
        Loaded += (_, _) => { Levels.Tick -= OnTick; Levels.Tick += OnTick; };
    }

    public Brush Fill { set { foreach (var b in bars) b.Fill = value; } }

    /// <summary>Playing: follow the levels. Paused: settle to the line.</summary>
    public bool Active
    {
        get => active;
        set
        {
            if (active == value) return;
            active = value;
            if (!active) Settle();
        }
    }

    void OnTick(double[] lv)
    {
        if (!active || !IsVisible) return;
        var n = lv.Length;
        for (var i = 0; i < bars.Length; i++)
        {
            // average the bands that fall into bar i, like the Linux bars do with cava's
            int from = i * n / bars.Length, to = Math.Max(from + 1, (i + 1) * n / bars.Length);
            double s = 0;
            for (var k = from; k < to; k++) s += lv[k];
            var level = Math.Min(1, Math.Pow(s / (to - from), 0.65));
            Set(bars[i], minH + (maxH - minH) * level);
        }
    }

    void Set(Rectangle b, double hgt)
    {
        b.BeginAnimation(HeightProperty, null);
        b.Height = hgt;
        SetTop(b, (maxH - hgt) / 2);
    }

    void Settle()
    {
        foreach (var b in bars)
        {
            b.BeginAnimation(HeightProperty, new DoubleAnimation(minH, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase() });
            b.BeginAnimation(TopProperty, new DoubleAnimation((maxH - minH) / 2, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase() });
        }
    }
}

/// <summary>
/// Levels for the bars: the output's real peak (Core Audio meter), spread over 8 bands with a
/// slow wobble so the bars move apart. Runs at 30 fps only while some bars are on screen and
/// music plays; otherwise it costs nothing.
/// </summary>
public static class Levels
{
    public static event Action<double[]>? Tick;
    static readonly System.Windows.Threading.DispatcherTimer timer = new(System.Windows.Threading.DispatcherPriority.Render)
    { Interval = TimeSpan.FromMilliseconds(33) };
    static readonly double[] lv = new double[8];
    static double env, ph;
    static readonly Random rnd = new();
    public static Func<double>? SamplePeak;     // the self-test feeds a fixed peak

    static Levels() => timer.Tick += (_, _) => Step();

    public static bool Running
    {
        get => timer.IsEnabled;
        set { if (value == timer.IsEnabled) return; if (value) timer.Start(); else timer.Stop(); }
    }

    public static void Step()
    {
        var peak = SamplePeak?.Invoke() ?? Audio.Peak;
        env = Math.Max(peak, env * 0.82);                 // quick rise, soft fall
        ph += 0.32;
        for (var i = 0; i < lv.Length; i++)
        {
            var wobble = 0.55 + 0.30 * Math.Sin(ph + i * 1.3) + 0.15 * Math.Sin(ph * 1.9 + i * 0.7);
            lv[i] = Math.Clamp(Math.Pow(env, 0.8) * wobble + (SamplePeak == null ? rnd.NextDouble() * 0.08 * env : 0), 0, 1);
        }
        Tick?.Invoke(lv);
    }
}

/// <summary>A rounded square showing the cover (or a soft tile when there is none).</summary>
public sealed class Cover : Border
{
    public Cover(double size, double radius)
    {
        Width = Height = size;
        CornerRadius = new CornerRadius(radius);
        IsHitTestVisible = false;
    }

    public void Show(ImageSource? img)
    {
        Background = img != null
            ? new ImageBrush(img) { Stretch = Stretch.UniformToFill }
            : Theme.Brush(Theme.A1);
    }
}

/// <summary>An icon (Phosphor font) that reacts to hover and press and runs an action on click.</summary>
public sealed class IconButton : Border
{
    readonly TextBlock label;
    readonly ScaleTransform sc = new(1, 1);
    bool enabledLook = true;
    public Action? Clicked;

    public IconButton(string glyph, double size)
    {
        label = new TextBlock { Text = glyph, FontFamily = Theme.Icons, FontSize = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        Child = label;
        Width = size + 14; Height = size + 10;
        Background = Brushes.Transparent;              // the whole box takes clicks
        RenderTransformOrigin = new Point(0.5, 0.5);
        RenderTransform = sc;
        Cursor = Cursors.Hand;
        MouseEnter += (_, _) => Paint();
        MouseLeave += (_, _) => { Paint(); Scale(1); };
        MouseLeftButtonDown += (_, e) => { e.Handled = true; CaptureMouse(); Scale(0.86); };
        MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            var inside = IsMouseOver;
            ReleaseMouseCapture();
            Scale(1);
            if (inside) Clicked?.Invoke();
        };
        Paint();
    }

    public string Glyph { set => label.Text = value; }
    public bool EnabledLook { set { enabledLook = value; Paint(); } }

    public void Paint() =>
        label.Foreground = Theme.Brush(Theme.Alpha(Theme.Text, !enabledLook ? 0.35 : IsMouseOver ? 1 : 0.92));

    void Scale(double to)
    {
        var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(to < 1 ? 90 : 260))
        { EasingFunction = to < 1 ? new QuadraticEase() : new BackEase { Amplitude = 0.5, EasingMode = EasingMode.EaseOut } };
        sc.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        sc.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }
}

public static class Ui
{
    public static TextBlock Text(double size, FontWeight weight, bool display = false, bool tabular = false)
    {
        var t = new TextBlock
        {
            FontFamily = display ? Theme.Display : Theme.Font,
            FontSize = size,
            FontWeight = weight,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap,
            IsHitTestVisible = false,
        };
        if (tabular) System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular);
        return t;
    }

    public static void Place(UIElement el, double x, double y)
    {
        Canvas.SetLeft(el, x);
        Canvas.SetTop(el, y);
    }

    /// <summary>Natural width of a one-line text, for pages that size to their content.</summary>
    public static double Measure(TextBlock t, string s)
    {
        var f = new FormattedText(s, I18n.Culture, FlowDirection.LeftToRight,
            new Typeface(t.FontFamily, t.FontStyle, t.FontWeight, t.FontStretch), t.FontSize, Brushes.White, 1.0);
        return Math.Ceiling(f.WidthIncludingTrailingWhitespace);
    }
}
