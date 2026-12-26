// One timer or stopwatch at a time, ported from the Linux service. When a timer ends it rings
// until stopped or repeated, goes quiet after 90 s, and the card stays up to 10 min.
using System;
using System.Windows.Media;
using System.Windows.Threading;
using Ostrov.Core;

namespace Ostrov.Services;

public static class Timers
{
    public static bool Enabled => Config.Bool("modules.timer", true);
    public static string Kind { get; private set; } = "";      // "", "timer", "stopwatch"
    public static double Total { get; private set; }
    public static bool Paused { get; private set; }
    public static bool Open { get; set; }                       // shown big in the island
    public static bool Done { get; private set; }
    public static double Last => Store.Num("timerLast", 300);
    public static Color Color => Theme.Orange;

    /// <summary>State changed (start, pause, stop, done).</summary>
    public static event Action? Changed;
    /// <summary>Time moved on (every second, 5x a second while shown big).</summary>
    public static event Action? Tick;

    static DateTime end, swStart, doneAt;
    static double leftPaused, swAccum;
    static readonly DispatcherTimer ticker = new(DispatcherPriority.Background);
    static readonly DispatcherTimer doneTimer = new() { Interval = TimeSpan.FromMinutes(10) };

    static Timers()
    {
        ticker.Tick += (_, _) =>
        {
            if (Kind == "timer" && Left <= 0) { Finish(); return; }
            Tick?.Invoke();
        };
        doneTimer.Tick += (_, _) => Dismiss();
    }

    public static double Left => Kind != "timer" ? 0 : Paused ? leftPaused : Math.Max(0, (end - DateTime.UtcNow).TotalSeconds);
    public static double Elapsed => Kind != "stopwatch" ? 0 : swAccum + (Paused ? 0 : Math.Max(0, (DateTime.UtcNow - swStart).TotalSeconds));
    public static double Frac => Kind == "timer" ? (Total > 0 ? Left / Total : 0) : Elapsed % 60 / 60;
    public static string Text => Kind == "timer" ? Fmt(Math.Ceiling(Left)) : Fmt(Math.Floor(Elapsed));
    public static double Overtime => Done ? Math.Max(0, (DateTime.UtcNow - doneAt).TotalSeconds) : 0;

    public static string Fmt(double sec)
    {
        var s = (long)Math.Max(0, sec);
        long h = s / 3600, m = s % 3600 / 60, x = s % 60;
        return (h > 0 ? h + ":" + m.ToString("00") : m.ToString()) + ":" + x.ToString("00");
    }
    public static string FmtTotal(double s) =>
        s >= 60 && s % 60 == 0 ? I18n.Tr("timer.min", ("n", s / 60)) : Fmt(s);

    /// <summary>Run the ticker fast while the timer is shown big, slow otherwise, never when idle.</summary>
    public static void Pace()
    {
        var run = (Kind != "" && !Paused) || Done;
        ticker.Interval = TimeSpan.FromMilliseconds(Open && !Done ? 200 : 1000);
        if (run && !ticker.IsEnabled) ticker.Start();
        if (!run) ticker.Stop();
    }

    public static void Start(double sec)
    {
        if (!Enabled || sec <= 0) return;
        Dismiss();
        Kind = "timer"; Total = sec; end = DateTime.UtcNow.AddSeconds(sec);
        Paused = false;
        Sounds.Play("pop", 0.3);
        Log.Info("timer: " + Fmt(sec));
        Changed?.Invoke(); Pace();
    }

    public static void StartStopwatch()
    {
        if (!Enabled) return;
        Dismiss();
        Kind = "stopwatch"; swAccum = 0; swStart = DateTime.UtcNow;
        Paused = false;
        Sounds.Play("pop", 0.3);
        Changed?.Invoke(); Pace();
    }

    public static void Pause()
    {
        if (Kind == "") return;
        var now = DateTime.UtcNow;
        if (Paused)
        {
            if (Kind == "timer") end = now.AddSeconds(leftPaused); else swStart = now;
            Paused = false;
        }
        else
        {
            if (Kind == "timer") leftPaused = Left; else swAccum = Elapsed;
            Paused = true;
        }
        Sounds.Play("tick");
        Changed?.Invoke(); Pace();
    }

    public static void Stop()
    {
        Kind = ""; Open = false; Paused = false;
        Changed?.Invoke(); Pace();
    }

    static void Finish()
    {
        Store.Set("timerLast", Total);
        Kind = ""; Open = false; Paused = false;
        doneAt = DateTime.UtcNow;
        Done = true;
        Sounds.StartRing();
        doneTimer.Stop(); doneTimer.Start();
        Log.Info("timer: done");
        Changed?.Invoke(); Pace();
    }

    public static void Dismiss()
    {
        Sounds.StopRing();
        doneTimer.Stop();
        if (!Done) return;
        Done = false;
        Changed?.Invoke(); Pace();
    }

    public static void Repeat() { Dismiss(); Start(Last); }

    // ------------------------------------------------------------------ sample data for the self-test
    public static void Sample(string kind, double total, double left, bool open, bool done = false)
    {
        Kind = done ? "" : kind; Total = total; Open = open; Done = done; Paused = false;
        end = DateTime.UtcNow.AddSeconds(left + 0.9);            // still shows the round number a moment later
        swAccum = 0; swStart = DateTime.UtcNow.AddSeconds(-(total - left));
        if (done) { doneAt = DateTime.UtcNow.AddSeconds(-left); Store.Set("timerLast", total); }
        Changed?.Invoke();
    }
}
