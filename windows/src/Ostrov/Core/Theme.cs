// Look of the island: colours and type, the same presets as the Linux version.
//   auto      Windows accent colour on a dark background
//   dark | graphite | ocean | rose | forest   built-in presets
//   custom    appearance.customColors { bg, text, accent }
// Fonts (Inter, Phosphor icons) are built into the exe.
using System;
using System.Collections.Generic;
using System.Windows.Media;
using Microsoft.Win32;

namespace Ostrov.Core;

public static class Theme
{
    public record Palette(Color Bg, Color Text, Color Accent);

    public static readonly Dictionary<string, Palette> Presets = new()
    {
        ["dark"] = new(Hex("#0b0b10"), Hex("#ffffff"), Hex("#9ac5e6")),
        ["graphite"] = new(Hex("#151618"), Hex("#f4f4f5"), Hex("#c9ccd6")),
        ["ocean"] = new(Hex("#08131f"), Hex("#eaf5ff"), Hex("#5ac8fa")),
        ["rose"] = new(Hex("#170d12"), Hex("#fff1f5"), Hex("#ff8fb1")),
        ["forest"] = new(Hex("#0c140f"), Hex("#effaf2"), Hex("#7fd69b")),
    };
    public static readonly string[] Names = ["auto", "dark", "graphite", "ocean", "rose", "forest", "custom"];

    public static event Action? Changed;

    public static string Source { get; private set; } = "dark";
    public static Color Bg { get; private set; }
    public static Color Text { get; private set; }
    public static Color Accent { get; private set; }
    public static Color A1 => Mix(Bg, Accent, 0.16);
    public static Color A3 => Mix(Bg, Accent, 0.38);
    public static Color A6 => Mix(Accent, Bg, 0.18);
    public static Color A8 => Mix(Accent, Colors.White, 0.18);
    public static Color A9 => Mix(Accent, Colors.White, 0.42);
    public static Color Dim => Alpha(Text, 0.62);
    public static Color Faint => Alpha(Text, 0.38);
    public static double Opacity => Math.Clamp(Config.Num("appearance.opacity", 88) / 100.0, 0.05, 1);

    // fixed signal colours (iOS system palette)
    public static readonly Color Green = Hex("#30d158"), Red = Hex("#ff453a"), Orange = Hex("#ff9f0a"), Yellow = Hex("#ffd60a"), Sky = Hex("#64d2ff");

    // ------------------------------------------------------------------ type
    static readonly Uri FontBase = new("pack://application:,,,/");
    public static readonly FontFamily Font = new(FontBase, "./Assets/Fonts/#Inter");
    public static readonly FontFamily Display = new(FontBase, "./Assets/Fonts/#Inter Display");
    public static readonly FontFamily Icons = new(FontBase, "./Assets/Fonts/#Phosphor-Fill");
    // DirectWrite reads "Phosphor-Bold" as family "Phosphor", face "Bold": ask for both names
    public static readonly FontFamily IconsBold = new(FontBase, "./Assets/Fonts/#Phosphor-Bold, ./Assets/Fonts/#Phosphor");

    public static void Load()
    {
        Apply();
        Config.Changed += key => { if (key == "" || key.StartsWith("appearance.")) Apply(); };
        SystemEvents.UserPreferenceChanged += (_, e) => { if (e.Category == UserPreferenceCategory.General && Source == "auto") System.Windows.Application.Current?.Dispatcher.BeginInvoke(Apply); };
    }

    static void Apply()
    {
        var name = Config.Str("appearance.theme", "auto");
        var p = PaletteOf(name) ?? Presets["dark"];
        Source = PaletteOf(name) == null ? "dark" : name;
        Bg = p.Bg; Text = p.Text; Accent = p.Accent;
        Changed?.Invoke();
    }

    /// <summary>{ bg, text, accent } of any theme, for previews in settings.</summary>
    public static Palette? PaletteOf(string name)
    {
        switch (name)
        {
            case "auto":
                return new(Hex("#0b0b10"), Colors.White, WindowsAccent() ?? Hex("#9ac5e6"));
            case "custom":
                return new(Hex(Config.Str("appearance.customColors.bg", "#0e0e12")),
                           Hex(Config.Str("appearance.customColors.text", "#ffffff")),
                           Hex(Config.Str("appearance.customColors.accent", "#8ab4ff")));
            default:
                return Presets.TryGetValue(name, out var p) ? p : null;
        }
    }

    // HKCU\Software\Microsoft\Windows\DWM\AccentColor is 0xAABBGGRR
    static Color? WindowsAccent()
    {
        try
        {
            if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\DWM", "AccentColor", null) is int v)
            {
                var c = Color.FromRgb((byte)(v & 0xff), (byte)((v >> 8) & 0xff), (byte)((v >> 16) & 0xff));
                // very dark accents vanish on the dark capsule: lift them
                var lum = (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255;
                return lum < 0.45 ? Mix(c, Colors.White, 0.45 - lum + 0.1) : c;
            }
        }
        catch { }
        return null;
    }

    // ------------------------------------------------------------------ helpers
    public static Color Hex(string s)
    {
        try { return (Color)ColorConverter.ConvertFromString(s); }
        catch { return Colors.Magenta; }
    }
    public static Color Mix(Color a, Color b, double k) => Color.FromRgb(
        (byte)Math.Round(a.R + (b.R - a.R) * k), (byte)Math.Round(a.G + (b.G - a.G) * k), (byte)Math.Round(a.B + (b.B - a.B) * k));
    public static Color Alpha(Color c, double a) => Color.FromArgb((byte)Math.Round(Math.Clamp(a, 0, 1) * 255), c.R, c.G, c.B);

    static readonly Dictionary<Color, SolidColorBrush> Brushes = new();
    /// <summary>A frozen brush for a colour (cached).</summary>
    public static SolidColorBrush Brush(Color c)
    {
        if (Brushes.TryGetValue(c, out var b)) return b;
        b = new SolidColorBrush(c);
        b.Freeze();
        if (Brushes.Count < 512) Brushes[c] = b;
        return b;
    }
}
