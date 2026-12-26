// Controls of the settings window and the first-run wizard, drawn in the island's colours:
// switch, slider, segmented choice, button, text field, hotkey recorder, theme grid, city search.
// Each control paints itself from Theme in Paint(), registered with Painters so a theme change
// repaints everything without rebuilding (a drag in progress survives).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Ostrov.Core;
using Ostrov.Services;

namespace Ostrov.Settings;

public sealed class Painters
{
    readonly List<Action> list = new();
    public void Add(Action a) { list.Add(a); a(); }
    public void Clear() => list.Clear();
    public void Run() { foreach (var a in list.ToArray()) a(); }
}

public static class S
{
    public static TextBlock Text(string s, double size = 14, FontWeight? weight = null, bool dim = false, bool wrap = false)
    {
        var t = new TextBlock
        {
            Text = s, FontFamily = Theme.Font, FontSize = size, FontWeight = weight ?? FontWeights.Normal,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = wrap ? TextTrimming.None : TextTrimming.CharacterEllipsis,
            Foreground = Theme.Brush(dim ? Theme.Dim : Theme.Text),
        };
        return t;
    }
}

/// <summary>An on/off switch.</summary>
public sealed class SSwitch : Border
{
    readonly Ellipse knob = new() { Width = 20, Height = 20, HorizontalAlignment = HorizontalAlignment.Left, Fill = Brushes.White };
    readonly TranslateTransform move = new();
    readonly Func<bool> get;
    readonly Action<bool> set;

    public SSwitch(Painters p, Func<bool> get, Action<bool> set)
    {
        this.get = get; this.set = set;
        Width = 44; Height = 26;
        CornerRadius = new CornerRadius(13);
        Padding = new Thickness(3);
        knob.RenderTransform = move;
        Child = knob;
        Cursor = Cursors.Hand;
        VerticalAlignment = VerticalAlignment.Center;
        MouseLeftButtonUp += (_, e) => { e.Handled = true; this.set(!this.get()); Paint(true); };
        p.Add(() => Paint(false));
    }

    void Paint(bool animate)
    {
        var on = get();
        Background = Theme.Brush(on ? Theme.A8 : Theme.Alpha(Theme.Text, 0.16));
        knob.Fill = Theme.Brush(on ? Theme.Bg : Theme.Text);
        if (animate) move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(on ? 18 : 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut } });
        else { move.BeginAnimation(TranslateTransform.XProperty, null); move.X = on ? 18 : 0; }
    }
}

/// <summary>A horizontal slider with its value on the right.</summary>
public sealed class SSlider : StackPanel
{
    readonly Border track = new() { Height = 4, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Center };
    readonly Border fill = new() { Height = 4, CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
    readonly Ellipse knob = new() { Width = 18, Height = 18, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
    readonly Grid area = new() { Width = 200, Height = 26, Background = Brushes.Transparent, Cursor = Cursors.Hand };
    readonly TextBlock label = S.Text("", 13, FontWeights.SemiBold);
    readonly Func<double> get;
    readonly Action<double> set;
    readonly double min, max, step;
    readonly Func<double, string> fmt;

    public SSlider(Painters p, double min, double max, double step, Func<double> get, Action<double> set, Func<double, string> fmt)
    {
        this.min = min; this.max = max; this.step = step; this.get = get; this.set = set; this.fmt = fmt;
        Orientation = Orientation.Horizontal;
        VerticalAlignment = VerticalAlignment.Center;
        area.Children.Add(track); area.Children.Add(fill); area.Children.Add(knob);
        label.Width = 52; label.TextAlignment = TextAlignment.Right; label.VerticalAlignment = VerticalAlignment.Center;
        System.Windows.Documents.Typography.SetNumeralAlignment(label, FontNumeralAlignment.Tabular);
        Children.Add(area); Children.Add(label);
        area.MouseLeftButtonDown += (_, e) => { e.Handled = true; area.CaptureMouse(); At(e); };
        area.MouseMove += (_, e) => { if (area.IsMouseCaptured) At(e); };
        area.MouseLeftButtonUp += (_, e) => { e.Handled = true; area.ReleaseMouseCapture(); };
        area.MouseWheel += (_, e) => { e.Handled = true; Put(get() + (e.Delta > 0 ? step : -step)); };
        p.Add(Paint);
    }

    void At(MouseEventArgs e) => Put(min + Math.Clamp((e.GetPosition(area).X - 9) / (area.Width - 18), 0, 1) * (max - min));

    void Put(double v)
    {
        v = Math.Clamp(Math.Round(v / step) * step, min, max);
        if (Math.Abs(v - get()) > 1e-9) set(v);
        Paint();
    }

    void Paint()
    {
        var f = (Math.Clamp(get(), min, max) - min) / (max - min);
        track.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.16));
        fill.Background = knob.Fill = Theme.Brush(Theme.A8);
        fill.Width = 9 + f * (area.Width - 18);
        knob.Margin = new Thickness(f * (area.Width - 18), 0, 0, 0);
        label.Foreground = Theme.Brush(Theme.Text);
        label.Text = fmt(get());
    }
}

/// <summary>A row of choices, one selected.</summary>
public sealed class SSegment : Border
{
    public SSegment(Painters p, IEnumerable<(string value, string label)> options, Func<string> get, Action<string> set)
    {
        CornerRadius = new CornerRadius(10);
        Padding = new Thickness(3);
        VerticalAlignment = VerticalAlignment.Center;
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        Child = row;
        var items = new List<(Border b, TextBlock t, string v)>();
        foreach (var (value, label) in options)
        {
            var t = S.Text(label, 13, FontWeights.SemiBold);
            t.VerticalAlignment = VerticalAlignment.Center;
            var b = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 5, 12, 6), Child = t, Cursor = Cursors.Hand, Background = Brushes.Transparent };
            var v = value;
            b.MouseLeftButtonUp += (_, e) => { e.Handled = true; set(v); Paint(); };
            row.Children.Add(b);
            items.Add((b, t, v));
        }
        void Paint()
        {
            Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.07));
            var cur = get();
            foreach (var (b, t, v) in items)
            {
                b.Background = v == cur ? Theme.Brush(Theme.Alpha(Theme.Text, 0.16)) : Brushes.Transparent;
                t.Foreground = Theme.Brush(v == cur ? Theme.Text : Theme.Dim);
            }
        }
        p.Add(Paint);
    }
}

/// <summary>A rounded button.</summary>
public sealed class SButton : Border
{
    readonly TextBlock label;
    public Action? Clicked;

    public SButton(Painters p, string text, bool primary = false, string? glyph = null)
    {
        CornerRadius = new CornerRadius(9);
        Padding = new Thickness(14, 6, 14, 7);
        Cursor = Cursors.Hand;
        VerticalAlignment = VerticalAlignment.Center;
        HorizontalAlignment = HorizontalAlignment.Left;
        label = S.Text(text, 13, FontWeights.SemiBold);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        TextBlock? ic = null;
        if (glyph != null)
        {
            ic = new TextBlock { Text = glyph, FontFamily = Theme.IconsBold, FontSize = 13, Margin = new Thickness(0, 1, 7, 0), VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(ic);
        }
        row.Children.Add(label);
        Child = row;
        MouseEnter += (_, _) => Paint();
        MouseLeave += (_, _) => Paint();
        MouseLeftButtonDown += (_, e) => e.Handled = true;
        MouseLeftButtonUp += (_, e) => { e.Handled = true; if (IsMouseOver) Clicked?.Invoke(); };
        void Paint()
        {
            Background = Theme.Brush(primary ? Theme.Alpha(Theme.A8, IsMouseOver ? 1 : 0.88) : Theme.Alpha(Theme.Text, IsMouseOver ? 0.16 : 0.09));
            label.Foreground = Theme.Brush(primary ? Theme.Bg : Theme.Text);
            if (ic != null) ic.Foreground = label.Foreground;
        }
        p.Add(Paint);
    }

    public string Text { set => label.Text = value; }
}

/// <summary>A text field.</summary>
public sealed class SField : Border
{
    public readonly TextBox Box = new() { BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center };
    readonly TextBlock placeholder = S.Text("", 14);

    public SField(Painters p, string hint, double width)
    {
        Width = width; Height = 34;
        CornerRadius = new CornerRadius(9);
        Padding = new Thickness(10, 0, 10, 0);
        Box.FontFamily = Theme.Font;
        placeholder.Text = hint;
        placeholder.IsHitTestVisible = false;
        placeholder.VerticalAlignment = VerticalAlignment.Center;
        var g = new Grid();
        g.Children.Add(placeholder); g.Children.Add(Box);
        Child = g;
        Box.TextChanged += (_, _) => placeholder.Visibility = Box.Text == "" ? Visibility.Visible : Visibility.Hidden;
        Box.GotKeyboardFocus += (_, _) => Paint();
        Box.LostKeyboardFocus += (_, _) => Paint();
        void Paint()
        {
            Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.07));
            BorderBrush = Theme.Brush(Box.IsKeyboardFocused ? Theme.Alpha(Theme.A8, 0.8) : Theme.Alpha(Theme.Text, 0.1));
            BorderThickness = new Thickness(1);
            Box.Foreground = Box.CaretBrush = Theme.Brush(Theme.Text);
            Box.SelectionBrush = Theme.Brush(Theme.A8);
            placeholder.Foreground = Theme.Brush(Theme.Faint);
        }
        p.Add(Paint);
    }
}

/// <summary>Shows a hotkey; click it, then press the new combination (Esc cancels, Backspace clears).</summary>
public sealed class HotkeyBox : Border
{
    readonly TextBlock label = S.Text("", 13, FontWeights.SemiBold);
    readonly string key;
    bool recording;

    public HotkeyBox(Painters p, string configKey)
    {
        key = configKey;
        MinWidth = 150; Height = 32;
        CornerRadius = new CornerRadius(9);
        Padding = new Thickness(12, 0, 12, 0);
        Cursor = Cursors.Hand;
        Focusable = true;
        VerticalAlignment = VerticalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.HorizontalAlignment = HorizontalAlignment.Center;
        Child = label;
        MouseLeftButtonUp += (_, e) => { e.Handled = true; recording = true; Focus(); Keyboard.Focus(this); Paint(); };
        LostKeyboardFocus += (_, _) => { recording = false; Paint(); };
        PreviewKeyDown += (_, e) =>
        {
            if (!recording) return;
            e.Handled = true;
            var k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (k == Key.Escape) { recording = false; Paint(); return; }
            if (k == Key.Back && Keyboard.Modifiers == ModifierKeys.None) { Config.Set(key, ""); recording = false; Paint(); return; }
            var combo = Hotkeys.Format(Keyboard.Modifiers, k);
            if (combo == "") return;                 // only modifiers so far
            Config.Set(key, combo);
            recording = false;
            Paint();
        };
        p.Add(Paint);
    }

    void Paint()
    {
        var v = Config.Str(key);
        label.Text = recording ? I18n.Tr("win.settings.pressKeys") : v == "" ? I18n.Tr("win.settings.noKey") : v.Replace("+", " + ");
        label.Foreground = Theme.Brush(recording ? Theme.A8 : v == "" ? Theme.Faint : Theme.Text);
        Background = Theme.Brush(Theme.Alpha(Theme.Text, recording ? 0.12 : 0.07));
        BorderBrush = Theme.Brush(recording ? Theme.Alpha(Theme.A8, 0.8) : Theme.Alpha(Theme.Text, 0.1));
        BorderThickness = new Thickness(1);
    }
}

/// <summary>Theme cards: a small capsule in each theme's colours.</summary>
public sealed class ThemeGrid : WrapPanel
{
    public static readonly string[] Names = { "auto", "dark", "graphite", "ocean", "rose", "forest", "custom" };

    public ThemeGrid(Painters p)
    {
        foreach (var name in Names)
        {
            var n = name;
            var card = new Border { Width = 112, Height = 84, CornerRadius = new CornerRadius(14), Margin = new Thickness(0, 0, 10, 10), Cursor = Cursors.Hand, BorderThickness = new Thickness(2) };
            var g = new Grid();
            var pill = new Border { Width = 70, Height = 20, CornerRadius = new CornerRadius(10), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 16, 0, 0) };
            var dot = new Ellipse { Width = 8, Height = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 8, 0) };
            var clock = new TextBlock { Text = "12:30", FontSize = 9, FontWeight = FontWeights.SemiBold, FontFamily = Theme.Font, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 0, 0) };
            var pg = new Grid(); pg.Children.Add(clock); pg.Children.Add(dot); pill.Child = pg;
            var label = S.Text(I18n.Tr("themes." + n), 12, FontWeights.SemiBold);
            label.HorizontalAlignment = HorizontalAlignment.Center; label.VerticalAlignment = VerticalAlignment.Bottom; label.Margin = new Thickness(0, 0, 0, 10);
            g.Children.Add(pill); g.Children.Add(label);
            card.Child = g;
            card.MouseLeftButtonUp += (_, e) => { e.Handled = true; Config.Set("appearance.theme", n); };
            Children.Add(card);
            p.Add(() =>
            {
                var pal = Theme.PaletteOf(n) ?? Theme.Presets["dark"];
                var sel = Config.Str("appearance.theme", "auto") == n;
                card.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.05));
                card.BorderBrush = Theme.Brush(sel ? Theme.A8 : Theme.Alpha(Theme.Text, 0.06));
                pill.Background = Theme.Brush(pal.Bg);
                pill.BorderBrush = Theme.Brush(Theme.Alpha(pal.Text, 0.12)); pill.BorderThickness = new Thickness(1);
                clock.Foreground = Theme.Brush(pal.Text);
                dot.Fill = Theme.Brush(pal.Accent);
                label.Foreground = Theme.Brush(sel ? Theme.Text : Theme.Dim);
            });
        }
    }
}

/// <summary>City search on Open-Meteo's geocoder: field, button, results. Picking one saves the place.</summary>
public sealed class CitySearch : StackPanel
{
    readonly SField field;
    readonly SButton find;
    readonly StackPanel results = new() { Margin = new Thickness(0, 8, 0, 0) };
    readonly TextBlock note = S.Text("", 13, dim: true);
    readonly Painters painters;
    public Action? Picked;

    public CitySearch(Painters p, double width = 300)
    {
        painters = p;
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        field = new SField(p, I18n.Tr("settings.weather.searchHint"), width);
        find = new SButton(p, I18n.Tr("settings.weather.find"), primary: true) { Margin = new Thickness(8, 0, 0, 0) };
        row.Children.Add(field); row.Children.Add(find);
        Children.Add(row);
        note.Margin = new Thickness(2, 8, 0, 0);
        note.Visibility = Visibility.Collapsed;
        Children.Add(note);
        Children.Add(results);
        find.Clicked = () => _ = Go();
        field.Box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; _ = Go(); } };
    }

    async System.Threading.Tasks.Task Go()
    {
        var q = field.Box.Text.Trim();
        if (q == "") return;
        find.Text = "…";
        var found = await Weather.Search(q);
        find.Text = I18n.Tr("settings.weather.find");
        results.Children.Clear();
        note.Visibility = found.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        note.Text = I18n.Tr("settings.weather.notFound");
        foreach (var place in found)
        {
            var pl = place;
            var b = new SButton(painters, string.Join(", ", new[] { pl.Name, pl.Region, pl.Country }.Where(s => s != "").Distinct()), glyph: "\ue316")
            { Margin = new Thickness(0, 0, 0, 6) };
            b.Clicked = () =>
            {
                field.Box.Text = "";          // clear first, so the list going away doesn't jump the page
                results.Children.Clear();
                Weather.SetPlace(pl);
                Picked?.Invoke();
            };
            results.Children.Add(b);
        }
    }
}
