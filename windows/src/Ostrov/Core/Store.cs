// Small state that is not a setting: the last timer, the day the morning weather card was shown...
// %LOCALAPPDATA%\Ostrov\state.json, written right away (it changes rarely).
using System;
using System.IO;
using System.Text.Json.Nodes;

namespace Ostrov.Core;

public static class Store
{
    static JsonObject? data;
    static string File_ => Path.Combine(Paths.Local, "state.json");

    static JsonObject Data
    {
        get
        {
            if (data != null) return data;
            try { data = File.Exists(File_) ? JsonNode.Parse(File.ReadAllText(File_)) as JsonObject : null; } catch { data = null; }
            return data ??= new JsonObject();
        }
    }

    public static string Str(string key, string fallback = "") =>
        Data[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : fallback;

    public static double Num(string key, double fallback = 0) =>
        Config.AsNumber(Data[key]) ?? fallback;

    public static JsonNode? Node(string key) => Data[key];

    public static void Set(string key, JsonNode? value)
    {
        Data[key] = value;
        try
        {
            Directory.CreateDirectory(Paths.Local);
            var tmp = File_ + ".tmp";
            File.WriteAllText(tmp, Data.ToJsonString() + "\n");
            File.Move(tmp, File_, true);
        }
        catch (Exception e) { Log.Warn("store: " + e.Message); }
    }
}
