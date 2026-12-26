// Global hotkeys (RegisterHotKey) from config "hotkeys": "Ctrl+Alt+M" style strings.
// A combination another app already holds simply fails; Failed tells the settings page.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace Ostrov.Core;

public static class Hotkeys
{
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    const int WM_HOTKEY = 0x0312;
    const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_WIN = 8, MOD_NOREPEAT = 0x4000;

    static IntPtr hwnd;
    static readonly Dictionary<int, (string name, Action act)> bound = new();
    static readonly Dictionary<string, Action> actions = new();
    /// <summary>Hotkey names (player, controlCenter) whose combination could not be taken.</summary>
    public static HashSet<string> Failed { get; } = new();
    public static event Action? Changed;

    public static void Start(IntPtr window, Dictionary<string, Action> acts)
    {
        hwnd = window;
        foreach (var kv in acts) actions[kv.Key] = kv.Value;
        HwndSource.FromHwnd(hwnd)?.AddHook(Hook);
        Config.Changed += key => { if (key == "" || key.StartsWith("hotkeys")) Bind(); };
        Bind();
    }

    static IntPtr Hook(IntPtr h, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && bound.TryGetValue(wParam.ToInt32(), out var b))
        {
            handled = true;
            try { b.act(); } catch (Exception e) { Log.Error("hotkey " + b.name, e); }
        }
        return IntPtr.Zero;
    }

    static void Bind()
    {
        foreach (var id in bound.Keys) UnregisterHotKey(hwnd, id);
        bound.Clear();
        Failed.Clear();
        var id2 = 1;
        foreach (var (name, act) in actions)
        {
            var combo = Config.Str("hotkeys." + name);
            if (combo == "") continue;
            if (!Parse(combo, out var mods, out var vk)) { Failed.Add(name); Log.Warn($"hotkey {name}: can't read \"{combo}\""); continue; }
            if (RegisterHotKey(hwnd, id2, mods | MOD_NOREPEAT, vk)) { bound[id2] = (name, act); Log.Info($"hotkey {name}: {combo}"); }
            else { Failed.Add(name); Log.Warn($"hotkey {name}: {combo} is taken by another app"); }
            id2++;
        }
        Changed?.Invoke();
    }

    public static bool Parse(string combo, out uint mods, out uint vk)
    {
        mods = 0; vk = 0;
        var parts = combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2) return false;
        foreach (var p in parts[..^1])
        {
            switch (p.ToLowerInvariant())
            {
                case "ctrl": case "control": mods |= MOD_CONTROL; break;
                case "alt": mods |= MOD_ALT; break;
                case "shift": mods |= MOD_SHIFT; break;
                case "win": case "super": mods |= MOD_WIN; break;
                default: return false;
            }
        }
        var k = parts[^1];
        if (k.Length == 1 && char.IsDigit(k[0])) k = "D" + k;
        if (!Enum.TryParse<Key>(k, true, out var key)) return false;
        vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        return vk != 0 && mods != 0;
    }

    /// <summary>"Ctrl+Alt+M" for a key press (the settings page records hotkeys this way), or "" if it is only modifiers.</summary>
    public static string Format(ModifierKeys mods, Key key)
    {
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin or Key.System or Key.None) return "";
        var parts = new List<string>();
        if (mods.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (mods.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (mods.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (mods.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        if (parts.Count == 0) return "";
        var name = key.ToString();
        if (name.Length == 2 && name[0] == 'D' && char.IsDigit(name[1])) name = name[1..];
        parts.Add(name);
        return string.Join("+", parts);
    }
}
