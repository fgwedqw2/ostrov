// Settings: %APPDATA%\Ostrov\config.json, the same keys as the Linux version where they apply.
// Every key has a default; a missing or wrong-typed key in the file falls back to it, unknown keys
// are kept. Edits in the file are picked up live.
//   read:  Config.Str("weather.city"), Config.Num("appearance.opacity"), Config.Bool("modules.music")
//   write: Config.Set("weather.city", "Oslo")   -> Changed("weather.city"), saved shortly after
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Threading;

namespace Ostrov.Core;

public static class Config
{
    const string DefaultsJson = """
    {
      "version": 1,
      "language": "auto",
      "appearance": {
        "theme": "auto",
        "customColors": { "bg": "#0e0e12", "text": "#ffffff", "accent": "#8ab4ff" },
        "accentFromCover": true,
        "opacity": 88,
        "monitor": "primary",
        "offsetY": 6
      },
      "behavior": {
        "hoverExpand": true,
        "peekOnTrackChange": true,
        "scrollVolume": true,
        "middleClickPlayPause": true,
        "hideOnFullscreen": true
      },
      "modules": { "music": true, "lyrics": true, "notifications": true, "volumeOsd": true, "weather": true, "timer": true, "games": true },
      "effects": { "seasonal": "auto", "confetti": true, "eco": false },
      "weather": { "city": "", "lat": null, "lon": null, "units": "metric", "morningCard": true, "rainAlerts": true },
      "notifications": { "timeout": 5, "gameDnd": true, "clickToFocus": true, "blocklist": [] },
      "sounds": { "enabled": true, "volume": 1 },
      "games": { "dota": true, "cs2": true, "port": 53742, "token": "" },
      "hotkeys": { "player": "Ctrl+Alt+M", "controlCenter": "Ctrl+Alt+Shift+M" }
    }
    """;

    public static readonly JsonObject Defaults = JsonNode.Parse(DefaultsJson)!.AsObject();
    public static JsonObject V { get; private set; } = (JsonObject)Defaults.DeepClone();
    public static bool FirstRun { get; private set; }

    /// <summary>A key changed (dotted path, or "" after a reload of the whole file). Raised on the UI thread.</summary>
    public static event Action<string>? Changed;

    static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };
    static DispatcherTimer? saveTimer;
    static FileSystemWatcher? watcher;
    static string lastWritten = "";

    public static void Load()
    {
        var path = Paths.ConfigFile;
        if (!File.Exists(path))
        {
            FirstRun = true;
            V = (JsonObject)Defaults.DeepClone();
            SaveNow();
        }
        else
        {
            V = Read(path) ?? V;
        }
        Watch();
    }

    static JsonObject? Read(string path)
    {
        try
        {
            var text = File.ReadAllText(path);
            lastWritten = text;
            var node = JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            return node is JsonObject o ? Merge(Defaults, o) : null;
        }
        catch (Exception e)
        {
            Log.Warn("config: cannot read " + path + ": " + e.Message);
            return null;
        }
    }

    // defaults <- file: a file value wins when its kind matches the default's (null defaults take anything)
    static JsonObject Merge(JsonObject defaults, JsonObject file)
    {
        var result = new JsonObject();
        foreach (var (key, def) in defaults)
        {
            file.TryGetPropertyValue(key, out var got);
            if (def is JsonObject dObj)
                result[key] = got is JsonObject fObj ? Merge(dObj, fObj) : dObj.DeepClone();
            else if (got != null && (def == null || Kind(got) == Kind(def)))
                result[key] = got.DeepClone();
            else
                result[key] = def?.DeepClone();
        }
        foreach (var (key, got) in file)
            if (!defaults.ContainsKey(key)) result[key] = got?.DeepClone();
        return result;
    }

    static JsonValueKind Kind(JsonNode n) => n.GetValueKind() switch
    {
        JsonValueKind.True or JsonValueKind.False => JsonValueKind.True,
        var k => k
    };

    // ------------------------------------------------------------------ read
    public static JsonNode? Node(string path)
    {
        JsonNode? n = V;
        foreach (var part in path.Split('.'))
        {
            if (n is not JsonObject o || !o.TryGetPropertyValue(part, out n)) return null;
        }
        return n;
    }
    public static string Str(string path, string fallback = "")
    {
        var n = Node(path);
        return n is JsonValue v && v.TryGetValue<string>(out var s) ? s : fallback;
    }
    public static double Num(string path, double fallback = 0) => NumOrNull(path) ?? fallback;
    public static double? NumOrNull(string path) => AsNumber(Node(path));

    /// <summary>A number however it got there: read from the file (double) or set in code (int, long...).</summary>
    public static double? AsNumber(JsonNode? n)
    {
        if (n is not JsonValue v) return null;
        if (v.TryGetValue<double>(out var d)) return d;
        if (v.TryGetValue<int>(out var i)) return i;
        if (v.TryGetValue<long>(out var l)) return l;
        if (v.TryGetValue<float>(out var f)) return f;
        if (v.TryGetValue<decimal>(out var m)) return (double)m;
        return null;
    }
    public static bool Bool(string path, bool fallback = false)
    {
        var n = Node(path);
        return n is JsonValue v && v.TryGetValue<bool>(out var b) ? b : fallback;
    }

    // ------------------------------------------------------------------ write
    public static void Set(string path, JsonNode? value, bool save = true)
    {
        var parts = path.Split('.');
        JsonObject o = V;
        foreach (var part in parts.Take(parts.Length - 1))
        {
            if (o[part] is not JsonObject next) { next = new JsonObject(); o[part] = next; }
            o = next;
        }
        o[parts[^1]] = value;
        Changed?.Invoke(path);
        if (save) SaveSoon();
    }

    public static void Reset()
    {
        V = (JsonObject)Defaults.DeepClone();
        Changed?.Invoke("");
        SaveNow();
    }

    static void SaveSoon()
    {
        saveTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(400), DispatcherPriority.Background, (_, _) => { saveTimer!.Stop(); SaveNow(); }, Dispatcher.CurrentDispatcher);
        saveTimer.Stop();
        saveTimer.Start();
    }

    public static void SaveNow()
    {
        try
        {
            var text = V.ToJsonString(Pretty) + "\n";
            lastWritten = text;
            var tmp = Paths.ConfigFile + ".tmp";
            File.WriteAllText(tmp, text);
            File.Move(tmp, Paths.ConfigFile, true);
        }
        catch (Exception e) { Log.Warn("config: cannot save: " + e.Message); }
    }

    // ------------------------------------------------------------------ follow the file
    static void Watch()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var debounce = new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background, (s, _) =>
        {
            ((DispatcherTimer)s!).Stop();
            string text;
            try { text = File.ReadAllText(Paths.ConfigFile); } catch { return; }
            if (text == lastWritten) return;          // our own write
            var fresh = Read(Paths.ConfigFile);
            if (fresh == null) return;
            V = fresh;
            Log.Info("config: reloaded");
            Changed?.Invoke("");
        }, dispatcher);
        debounce.Stop();
        watcher = new FileSystemWatcher(Paths.Roaming, "config.json") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size };
        FileSystemEventHandler kick = (_, _) => dispatcher.BeginInvoke(() => { debounce.Stop(); debounce.Start(); });
        watcher.Changed += kick;
        watcher.Created += kick;
        watcher.Renamed += (_, _) => dispatcher.BeginInvoke(() => { debounce.Stop(); debounce.Start(); });
        watcher.EnableRaisingEvents = true;
    }
}
