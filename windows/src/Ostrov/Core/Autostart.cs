// Start with Windows: HKCU\Software\Microsoft\Windows\CurrentVersion\Run\Ostrov.
using System;
using Microsoft.Win32;

namespace Ostrov.Core;

public static class Autostart
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "Ostrov";

    public static bool Enabled
    {
        get
        {
            try
            {
                using var k = Registry.CurrentUser.OpenSubKey(RunKey);
                return k?.GetValue(Name) is string s && s.Contains(Paths.Exe, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
        set
        {
            try
            {
                using var k = Registry.CurrentUser.CreateSubKey(RunKey);
                if (value) k.SetValue(Name, $"\"{Paths.Exe}\"");
                else k.DeleteValue(Name, false);
                Log.Info("autostart: " + (value ? "on" : "off"));
            }
            catch (Exception e) { Log.Error("autostart", e); }
        }
    }
}
