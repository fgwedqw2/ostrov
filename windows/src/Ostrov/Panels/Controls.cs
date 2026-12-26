// Building blocks of the Control Center, iOS-like like the Linux one: a toggle (round or square
// tile), a platter that groups round toggles, and a tall slider that fills from the bottom.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Ostrov.Core;

namespace Ostrov.Panels;

public sealed class Toggle : Border
{
    readonly TextBlock icon = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly ScaleTransform sc = new(1, 1);
    readonly bool round;
    public Func<bool> On = () => false;
    public Func<string>? Hint;
    public Color OnColor = Theme.Alpha(Theme.A8, 0.92);
    public Action? Clicked;
    public Action<bool>? Wheel;

    public Toggle(string glyph, double size, bool round)
    {
        this.round = round;
        Width = Height = size;
        CornerRadius = new CornerRadius(round ? size / 2 : 22);
        icon.Text = glyph;
        icon.FontFamily = Theme.Icons;
        icon.FontSize = Math.Round(size * (round ? 0.4 : 0.34));
        Child = icon;
        Cursor = Cursors.Hand;
        RenderTransformOrigin = new Point(0.5, 0.5);
        RenderTransform = sc;
        MouseEnter += (_, _) => { Paint(); ControlCenter.Hint(Hint?.Invoke()); };
        MouseLeave += (_, _) => { Paint(); Press(1); ControlCenter.Hint(null); };
        MouseLeftButtonDown += (_, e) => { e.Handled = true; Press(0.9); };
        MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            Press(1);
            if (!IsMouseOver) return;
            Clicked?.Invoke();
            Paint();
            ControlCenter.Hint(Hint?.Invoke());
        };
        MouseWheel += (_, e) => { if (Wheel == null) return; e.Handled = true; Wheel(e.Delta > 0); ControlCenter.Hint(Hint?.Invoke()); };
    }

    public string Glyph { set => icon.Text = value; }

    public void Paint()
    {
        var on = On();
        Background = Theme.Brush(on ? OnColor : Theme.Alpha(Theme.Text, IsMouseOver ? 0.15 : 0.07));
        icon.Foreground = Theme.Brush(on ? Theme.Bg : Theme.Text);
    }

    void Press(double to)
    {
        var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(to < 1 ? 80 : 300))
        { EasingFunction = to < 1 ? new QuadraticEase() : new BackEase { Amplitude = 0.6, EasingMode = EasingMode.EaseOut } };
        sc.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        sc.BeginAnimation(ScaleTransform.ScaleYProperty, a);
    }
}

/// <summary>A tall slider that fills from the bottom; the icon flips colour under the fill.</summary>
public sealed class VSlider : Border
{
    readonly Border fill = new() { VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(0) };
    readonly TextBlock icon = new() { FontFamily = Theme.Icons, FontSize = 24, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 16), IsHitTestVisible = false };
    public Func<double> Value = () => 0;
    public Action<double>? Changed;
    public Func<string>? Hint;
    public Func<string> Glyph = () => "";

    public VSlider(double width, double height)
    {
        Width = width; Height = height;
        CornerRadius = new CornerRadius(26);
        ClipToBounds = true;
        var g = new Grid { Clip = new RectangleGeometry(new Rect(0, 0, width, height), 26, 26) };
        g.Children.Add(fill); g.Children.Add(icon);
        Child = g;
        Cursor = Cursors.Hand;
        MouseEnter += (_, _) => { Paint(); ControlCenter.Hint(Hint?.Invoke()); };
        MouseLeave += (_, _) => { Paint(); ControlCenter.Hint(null); };
        MouseLeftButtonDown += (_, e) => { e.Handled = true; CaptureMouse(); Set(e); };
        MouseMove += (_, e) => { if (IsMouseCaptured) Set(e); };
        MouseLeftButtonUp += (_, e) => { e.Handled = true; ReleaseMouseCapture(); };
        MouseWheel += (_, e) => { e.Handled = true; Changed?.Invoke(Math.Clamp(Math.Round((Value() + (e.Delta > 0 ? 0.05 : -0.05)) * 20) / 20, 0, 1)); Paint(); ControlCenter.Hint(Hint?.Invoke()); };
    }

    void Set(MouseEventArgs e)
    {
        Changed?.Invoke(Math.Clamp(1 - e.GetPosition(this).Y / Height, 0, 1));
        Paint();
        ControlCenter.Hint(Hint?.Invoke());
    }

    public void Paint()
    {
        var v = Math.Clamp(Value(), 0, 1);
        Background = Theme.Brush(Theme.Alpha(Theme.Text, IsMouseOver || IsMouseCaptured ? 0.12 : 0.07));
        fill.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.92));
        fill.Height = Height * v;
        icon.Text = Glyph();
        icon.Foreground = Theme.Brush(v * Height > 30 ? Theme.Bg : Theme.Text);
    }
}
