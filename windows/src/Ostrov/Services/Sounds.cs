// The island's short sounds (assets/sounds/*.wav, embedded): played through WASAPI so each has
// its own volume, scaled by sounds.volume. The timer's ring repeats until stopped (max 90 s).
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using Ostrov.Core;

namespace Ostrov.Services;

public static class Sounds
{
    static readonly Dictionary<string, byte[]> cache = new();
    static WasapiOut? ringOut;
    static readonly DispatcherTimer ringGap = new() { Interval = TimeSpan.FromMilliseconds(350) };
    static readonly DispatcherTimer ringLimit = new() { Interval = TimeSpan.FromSeconds(90) };
    public static bool Ringing { get; private set; }
    public static bool Muted;        // the self-test keeps quiet

    static Sounds()
    {
        ringGap.Tick += (_, _) => { ringGap.Stop(); if (Ringing) RingOnce(); };
        ringLimit.Tick += (_, _) => StopRing();
    }

    static byte[]? Wav(string name)
    {
        if (cache.TryGetValue(name, out var b)) return b;
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("sounds." + name + ".wav");
        if (s == null) return null;
        var ms = new MemoryStream();
        s.CopyTo(ms);
        return cache[name] = ms.ToArray();
    }

    /// <summary>Play a sound if sounds are on. vol is the sound's own level (0..1).</summary>
    public static void Play(string name, double vol = 0.32, bool force = false)
    {
        if (Muted || (!force && !Config.Bool("sounds.enabled", true))) return;
        Start(name, vol, null);
    }

    static WasapiOut? Start(string name, double vol, Action? done)
    {
        try
        {
            var wav = Wav(name);
            if (wav == null) return null;
            var reader = new WaveFileReader(new MemoryStream(wav));
            var output = new WasapiOut(AudioClientShareMode.Shared, 80);
            output.Init(reader);
            output.Volume = (float)Math.Clamp(vol * Config.Num("sounds.volume", 1), 0, 1);
            output.PlaybackStopped += (_, _) =>
            {
                output.Dispose();
                reader.Dispose();
                done?.Invoke();
            };
            output.Play();
            return output;
        }
        catch (Exception e) { Log.Warn("sound " + name + ": " + e.Message); return null; }
    }

    public static void StartRing()
    {
        if (Muted || !Config.Bool("sounds.enabled", true)) return;
        Ringing = true;
        ringLimit.Stop(); ringLimit.Start();
        RingOnce();
    }

    static void RingOnce()
    {
        var ui = Dispatcher.CurrentDispatcher;
        ringOut = Start("ring", 0.6, () => ui.BeginInvoke(() => { ringOut = null; if (Ringing) { ringGap.Stop(); ringGap.Start(); } }));
        if (ringOut == null) Ringing = false;
    }

    public static void StopRing()
    {
        Ringing = false;
        ringGap.Stop();
        ringLimit.Stop();
        try { ringOut?.Stop(); } catch { }
    }
}
