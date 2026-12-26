// Is a fullscreen app (a game, a video, a presentation) in front? Then the island hides.
// Windows answers this itself (SHQueryUserNotificationState); checked every 1.5 s.
using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Ostrov.Core;

namespace Ostrov.Services;

public static class Fullscreen
{
    public static bool Active { get; private set; }
    public static event Action? Changed;

    [DllImport("shell32.dll")]
    static extern int SHQueryUserNotificationState(out int state);
    const int QUNS_BUSY = 2, QUNS_RUNNING_D3D_FULL_SCREEN = 3, QUNS_PRESENTATION_MODE = 4;

    static readonly DispatcherTimer timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1.5) };

    public static void Start()
    {
        timer.Tick += (_, _) => Check();
        timer.Start();
        Check();
    }

    static void Check()
    {
        var now = false;
        try
        {
            if (Config.Bool("behavior.hideOnFullscreen", true) && SHQueryUserNotificationState(out var s) == 0)
                now = s is QUNS_BUSY or QUNS_RUNNING_D3D_FULL_SCREEN or QUNS_PRESENTATION_MODE;
        }
        catch { }
        if (now == Active) return;
        Active = now;
        Log.Info("fullscreen: " + (now ? "on" : "off"));
        Changed?.Invoke();
    }
}
