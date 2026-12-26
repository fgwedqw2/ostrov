// Now playing: Windows media sessions (SMTC), the same thing the volume flyout shows, so
// Spotify, browsers, Yandex Music, Telegram voice messages and the rest all work.
// A playing session wins; when the player vanishes for a moment (browsers do between
// tracks) the last track is kept for a few seconds so nothing flickers.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Ostrov.Core;
using Windows.Media.Control;
using Windows.Storage.Streams;
using SessionManager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using PlaybackStatus = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace Ostrov.Services;

public static class Media
{
    public static bool Enabled => Config.Bool("modules.music", true);

    public static string Title { get; private set; } = "";
    public static string Artist { get; private set; } = "";
    public static string Album { get; private set; } = "";
    public static string Source { get; private set; } = "";
    public static bool Playing { get; private set; }
    public static BitmapSource? Cover { get; private set; }
    public static Color Accent { get; private set; } = Colors.White;
    public static double Length { get; private set; }
    public static bool CanNext { get; private set; }
    public static bool CanPrevious { get; private set; }
    public static bool CanSeek { get; private set; }
    public static bool HasMusic => Title != "" && (live || grace.IsEnabled);

    /// <summary>Seconds into the track, moving on its own while playing.</summary>
    public static double Position
    {
        get
        {
            if (!Playing) return pos;
            var p = pos + (DateTimeOffset.UtcNow - posAt).TotalSeconds * rate;
            return Length > 0 ? Math.Min(Length, p) : p;
        }
    }

    public static event Action? Changed;        // anything shown changed
    public static event Action? TrackChanged;   // a different track started
    public static event Action? Gone;           // the player went away

    static SessionManager? manager;
    static Session? current;
    static readonly Dictionary<Session, Info> infos = new();
    static Dispatcher ui = Dispatcher.CurrentDispatcher;
    static readonly DispatcherTimer grace = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(3) };
    static bool live;
    static double pos, rate = 1;
    static DateTimeOffset posAt = DateTimeOffset.UtcNow;
    static string coverKey = "";

    sealed class Info
    {
        public string Title = "", Artist = "", Album = "";
        public IRandomAccessStreamReference? Thumb;
        public bool Playing;
    }

    public static async Task Start()
    {
        ui = Dispatcher.CurrentDispatcher;
        grace.Tick += (_, _) =>
        {
            grace.Stop();
            if (live) return;
            Title = Artist = Album = Source = "";
            Cover = null; coverKey = "";
            Gone?.Invoke();
            Changed?.Invoke();
        };
        Theme.Changed += () => { if (Cover == null) Accent = Theme.A8; };
        Config.Changed += key => { if (key == "" || key.StartsWith("modules.")) ui.BeginInvoke(Pick); };
        Accent = Theme.A8;
        try
        {
            manager = await SessionManager.RequestAsync();
            manager.SessionsChanged += (_, _) => ui.BeginInvoke(Resubscribe);
            manager.CurrentSessionChanged += (_, _) => ui.BeginInvoke(Pick);
            Resubscribe();
            Log.Info("media: sessions " + infos.Count);
        }
        catch (Exception e) { Log.Error("media: no media sessions", e); }
    }

    static void Resubscribe()
    {
        if (manager == null) return;
        var now = manager.GetSessions().ToList();
        foreach (var gone in infos.Keys.Where(s => !now.Contains(s)).ToList()) infos.Remove(gone);
        foreach (var s in now)
        {
            if (infos.ContainsKey(s)) continue;
            infos[s] = new Info();
            s.MediaPropertiesChanged += (ss, args) => ui.BeginInvoke(() => _ = Refresh(ss));
            s.PlaybackInfoChanged += (ss, args) => ui.BeginInvoke(() => _ = Refresh(ss, propsToo: false));
            s.TimelinePropertiesChanged += (ss, args) => ui.BeginInvoke(() => { if (ss == current) ReadTimeline(ss); });
            _ = Refresh(s);
        }
        Pick();
    }

    static async Task Refresh(Session s, bool propsToo = true)
    {
        if (!infos.TryGetValue(s, out var info)) return;
        try
        {
            info.Playing = s.GetPlaybackInfo()?.PlaybackStatus == PlaybackStatus.Playing;
            if (propsToo)
            {
                var p = await s.TryGetMediaPropertiesAsync();
                info.Title = p?.Title?.Trim() ?? "";
                info.Artist = p?.Artist?.Trim() ?? "";
                info.Album = p?.AlbumTitle?.Trim() ?? "";
                info.Thumb = p?.Thumbnail;
            }
        }
        catch (Exception e) { Log.Warn("media: " + e.Message); }
        Pick();
    }

    // a playing session with a title, else the system's current one, else any with a title
    static void Pick()
    {
        if (!Enabled) { Show(null); return; }
        Session? best = infos.FirstOrDefault(kv => kv.Value.Playing && kv.Value.Title != "").Key;
        var sys = manager?.GetCurrentSession();
        if (best == null && sys != null && infos.TryGetValue(sys, out var si) && si.Title != "") best = sys;
        best ??= infos.FirstOrDefault(kv => kv.Value.Title != "").Key;
        Show(best);
    }

    static void Show(Session? s)
    {
        current = s;
        live = s != null && infos.TryGetValue(s, out var i0) && i0.Title != "";
        if (!live)
        {
            if (Title != "" && !grace.IsEnabled) grace.Start();
            Playing = false;
            Changed?.Invoke();
            return;
        }
        grace.Stop();
        var info = infos[s!];
        var newTrack = info.Title != Title;
        Title = info.Title;
        Artist = info.Artist;
        Album = info.Album;
        Source = AppName(s!.SourceAppUserModelId);
        Playing = info.Playing;
        try
        {
            var c = s.GetPlaybackInfo()?.Controls;
            CanNext = c?.IsNextEnabled ?? false;
            CanPrevious = c?.IsPreviousEnabled ?? false;
            CanSeek = c?.IsPlaybackPositionEnabled ?? false;
            rate = s.GetPlaybackInfo()?.PlaybackRate ?? 1;
        }
        catch { }
        ReadTimeline(s);
        var key = s.SourceAppUserModelId + "|" + Title + "|" + Artist;
        if (key != coverKey) { coverKey = key; _ = LoadCover(info.Thumb, key); }
        if (newTrack) TrackChanged?.Invoke();
        Changed?.Invoke();
    }

    static void ReadTimeline(Session s)
    {
        try
        {
            var t = s.GetTimelineProperties();
            Length = Math.Max(0, (t.EndTime - t.StartTime).TotalSeconds);
            pos = Math.Max(0, (t.Position - t.StartTime).TotalSeconds);
            // the position was true at LastUpdatedTime; a playing track has moved on since
            posAt = t.LastUpdatedTime.Year > 2000 ? t.LastUpdatedTime : DateTimeOffset.UtcNow;
            if (Playing && (DateTimeOffset.UtcNow - posAt).TotalHours > 1) posAt = DateTimeOffset.UtcNow;
        }
        catch { }
    }

    static async Task LoadCover(IRandomAccessStreamReference? thumb, string key)
    {
        BitmapSource? img = null;
        try
        {
            if (thumb != null)
            {
                using var ras = await thumb.OpenReadAsync();
                using var stream = ras.AsStreamForRead();
                var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                img = await Task.Run(() => Decode(ms));
            }
        }
        catch (Exception e) { Log.Warn("media: cover: " + e.Message); }
        if (key != coverKey) return;                 // another track by now
        Cover = img;
        Accent = img != null && Config.Bool("appearance.accentFromCover", true) ? CoverColor.Of(img) : Theme.A8;
        Changed?.Invoke();
    }

    // square, centre-cropped (video thumbnails are 16:9), at most 256 px
    static BitmapSource? Decode(MemoryStream ms)
    {
        ms.Position = 0;
        var bi = new BitmapImage();
        bi.BeginInit();
        bi.CacheOption = BitmapCacheOption.OnLoad;
        bi.StreamSource = ms;
        bi.DecodePixelHeight = 256;
        bi.EndInit();
        bi.Freeze();
        BitmapSource src = bi;
        int w = src.PixelWidth, h = src.PixelHeight;
        if (w > 0 && h > 0 && Math.Abs(w - h) > 2)
        {
            var side = Math.Min(w, h);
            var crop = new CroppedBitmap(src, new System.Windows.Int32Rect((w - side) / 2, (h - side) / 2, side, side));
            crop.Freeze();
            src = crop;
        }
        return src;
    }

    static string AppName(string aumid)
    {
        var id = aumid.ToLowerInvariant();
        if (id.Contains("spotify")) return "Spotify";
        if (id.Contains("chrome")) return "Chrome";
        if (id.Contains("msedge")) return "Edge";
        if (id.Contains("firefox") || id.Contains("308046b0af4a39cb")) return "Firefox";
        if (id.Contains("yandex")) return I18n.Lang == "ru" ? "Яндекс" : "Yandex";
        if (id.Contains("telegram")) return "Telegram";
        if (id.Contains("ayugram")) return "AyuGram";
        if (id.Contains("zunemusic") || id.Contains("media.player")) return I18n.Lang == "ru" ? "Медиаплеер" : "Media Player";
        if (id.Contains("vlc")) return "VLC";
        var name = Path.GetFileNameWithoutExtension(aumid.Split('!')[0]);
        return name.Length > 0 && name.Length < 24 ? char.ToUpper(name[0]) + name[1..] : "";
    }

    // ------------------------------------------------------------------ controls
    public static async void TogglePlay() { try { if (current != null) await current.TryTogglePlayPauseAsync(); } catch { } }
    public static async void Next() { try { if (current != null) await current.TrySkipNextAsync(); } catch { } }
    public static async void Previous() { try { if (current != null) await current.TrySkipPreviousAsync(); } catch { } }
    public static async void Seek(double seconds)
    {
        try
        {
            if (current == null || !CanSeek) return;
            var t = current.GetTimelineProperties();
            await current.TryChangePlaybackPositionAsync((t.StartTime + TimeSpan.FromSeconds(seconds)).Ticks);
            pos = seconds; posAt = DateTimeOffset.UtcNow;
        }
        catch { }
    }

    public static string Fmt(double s)
    {
        var t = (int)Math.Max(0, Math.Floor(s));
        return $"{t / 60}:{t % 60:00}";
    }

    // ------------------------------------------------------------------ sample data for the self-test
    public static void Sample(string title, string artist, bool playing, double position, double length, BitmapSource? cover)
    {
        live = true;
        Title = title; Artist = artist; Source = "Spotify"; Playing = playing;
        pos = position; posAt = DateTimeOffset.UtcNow; Length = length;
        rate = 0;                                   // the position stays put, so screenshots are stable
        CanNext = CanPrevious = CanSeek = true;
        Cover = cover;
        Accent = cover != null ? CoverColor.Of(cover) : Theme.A8;
        Changed?.Invoke();
    }

    public static void SampleClear()
    {
        live = false;
        Title = Artist = Source = "";
        Playing = false;
        Cover = null;
        Changed?.Invoke();
    }
}

/// <summary>The cover's most telling colour, lifted so it reads on the dark capsule (like the Linux version).</summary>
public static class CoverColor
{
    public static Color Of(BitmapSource img)
    {
        try
        {
            var small = new TransformedBitmap(img, new ScaleTransform(48.0 / img.PixelWidth, 48.0 / img.PixelHeight));
            var conv = new FormatConvertedBitmap(small, PixelFormats.Bgra32, null, 0);
            int w = conv.PixelWidth, h = conv.PixelHeight;
            var px = new byte[w * h * 4];
            conv.CopyPixels(px, w * 4, 0);
            // 12 hue buckets, weighted by saturation and brightness
            var weight = new double[12];
            var sum = new double[12, 3];
            for (var i = 0; i < px.Length; i += 4)
            {
                double b = px[i] / 255.0, g = px[i + 1] / 255.0, r = px[i + 2] / 255.0;
                var (hue, s, v) = Hsv(r, g, b);
                if (v < 0.22 || s < 0.15) continue;
                var k = (int)(hue / 30) % 12;
                var wgt = s * 0.75 + v * 0.25;
                weight[k] += wgt;
                sum[k, 0] += r * wgt; sum[k, 1] += g * wgt; sum[k, 2] += b * wgt;
            }
            var best = Array.IndexOf(weight, weight.Max());
            if (weight[best] <= 0) return Theme.A8;
            var (bh, bs, bv) = Hsv(sum[best, 0] / weight[best], sum[best, 1] / weight[best], sum[best, 2] / weight[best]);
            var c = FromHsv(bh, Math.Clamp(bs, 0.35, 0.7), Math.Max(0.82, bv));
            return Theme.Mix(c, Theme.Accent, 0.25);
        }
        catch { return Theme.A8; }
    }

    static (double h, double s, double v) Hsv(double r, double g, double b)
    {
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        double h = 0;
        if (d > 1e-6)
        {
            if (max == r) h = 60 * (((g - b) / d) % 6);
            else if (max == g) h = 60 * ((b - r) / d + 2);
            else h = 60 * ((r - g) / d + 4);
        }
        if (h < 0) h += 360;
        return (h, max <= 0 ? 0 : d / max, max);
    }

    static Color FromHsv(double h, double s, double v)
    {
        double c = v * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = v - c;
        var (r, g, b) = h switch
        {
            < 60 => (c, x, 0.0), < 120 => (x, c, 0.0), < 180 => (0.0, c, x),
            < 240 => (0.0, x, c), < 300 => (x, 0.0, c), _ => (c, 0.0, x)
        };
        return Color.FromRgb((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
    }
}
