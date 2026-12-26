// Volume of the default output (Core Audio through NAudio), its changes for the OSD, and a
// cheap level meter for the bars (the output's peak, read only while bars are on screen).
using System;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using System.Windows.Threading;
using Ostrov.Core;

namespace Ostrov.Services;

public static class Audio
{
    public static double Volume { get; private set; }
    public static bool Muted { get; private set; }
    public static string Glyph => Muted || Volume <= 0.001 ? "\ue45c" : Volume < 0.34 ? "\ue44e" : Volume < 0.67 ? "\ue44c" : "\ue44a";

    /// <summary>The volume or mute changed (not at start, not on a device switch).</summary>
    public static event Action? Changed;

    static MMDeviceEnumerator? enumerator;
    static MMDevice? device;
    static Dispatcher ui = Dispatcher.CurrentDispatcher;
    static readonly Watcher watcher = new();
    static bool quietSwitch;

    public static void Start()
    {
        ui = Dispatcher.CurrentDispatcher;
        try
        {
            enumerator = new MMDeviceEnumerator();
            enumerator.RegisterEndpointNotificationCallback(watcher);
            Bind();
        }
        catch (Exception e) { Log.Error("audio: no Core Audio", e); }
    }

    static void Bind()
    {
        try
        {
            if (device != null) { device.AudioEndpointVolume.OnVolumeNotification -= OnVolume; device.Dispose(); }
            device = enumerator!.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            Volume = device.AudioEndpointVolume.MasterVolumeLevelScalar;
            Muted = device.AudioEndpointVolume.Mute;
            device.AudioEndpointVolume.OnVolumeNotification += OnVolume;
            Log.Info($"audio: {device.FriendlyName}, {Math.Round(Volume * 100)}%{(Muted ? " muted" : "")}");
        }
        catch (Exception e) { device = null; Log.Warn("audio: no output: " + e.Message); }
    }

    static void OnVolume(AudioVolumeNotificationData d) => ui.BeginInvoke(() =>
    {
        var changed = Math.Abs(d.MasterVolume - Volume) > 0.001 || d.Muted != Muted;
        Volume = d.MasterVolume;
        Muted = d.Muted;
        if (changed && !quietSwitch) Changed?.Invoke();
    });

    public static void Nudge(bool up)
    {
        if (device == null) return;
        try
        {
            var v = Math.Clamp(Math.Round((Volume + (up ? 0.05 : -0.05)) * 20) / 20, 0, 1);
            device.AudioEndpointVolume.MasterVolumeLevelScalar = (float)v;
            if (up && Muted) device.AudioEndpointVolume.Mute = false;
        }
        catch { }
    }

    public static void SetVolume(double v) { try { if (device != null) device.AudioEndpointVolume.MasterVolumeLevelScalar = (float)Math.Clamp(v, 0, 1); } catch { } }
    public static void ToggleMute() { try { if (device != null) device.AudioEndpointVolume.Mute = !device.AudioEndpointVolume.Mute; } catch { } }

    /// <summary>The output's current peak, 0..1.</summary>
    public static double Peak
    {
        get
        {
            try { return device?.AudioMeterInformation.MasterPeakValue ?? 0; }
            catch { return 0; }
        }
    }

    // the default output changed (headphones plugged in...): follow it without an OSD
    sealed class Watcher : IMMNotificationClient
    {
        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string id)
        {
            if (flow != DataFlow.Render || role != Role.Multimedia) return;
            ui.BeginInvoke(() => { quietSwitch = true; Bind(); quietSwitch = false; });
        }
        public void OnDeviceStateChanged(string id, DeviceState state) { }
        public void OnDeviceAdded(string id) { }
        public void OnDeviceRemoved(string id) { }
        public void OnPropertyValueChanged(string id, PropertyKey key) { }
    }

    // ------------------------------------------------------------------ sample data for the self-test
    public static void Sample(double volume, bool muted) { Volume = volume; Muted = muted; Changed?.Invoke(); }
}
