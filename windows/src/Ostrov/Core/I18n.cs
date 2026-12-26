// Translations: the same i18n/ru.json and i18n/en.json as the Linux version, built into the exe.
// Windows-only strings live under "win". Tr("welcome.title"), Tr("settings.appearance.autoNow", ("name", "HyDE")).
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;

namespace Ostrov.Core;

public static class I18n
{
    static JsonObject ru = new(), en = new();
    public static string Lang { get; private set; } = "en";
    public static event Action? Changed;

    public static void Load()
    {
        ru = Read("i18n.ru.json");
        en = Read("i18n.en.json");
        Pick();
        Config.Changed += key => { if (key == "" || key == "language") { var was = Lang; Pick(); if (was != Lang) Changed?.Invoke(); } };
    }

    static void Pick()
    {
        var want = Config.Str("language", "auto");
        Lang = want is "ru" or "en" ? want : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? "ru" : "en";
    }

    static JsonObject Read(string name)
    {
        try
        {
            using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (s == null) { Log.Warn("i18n: missing " + name); return new JsonObject(); }
            using var r = new StreamReader(s);
            return JsonNode.Parse(r.ReadToEnd())?.AsObject() ?? new JsonObject();
        }
        catch (Exception e) { Log.Error("i18n: " + name, e); return new JsonObject(); }
    }

    static string? Find(JsonObject root, string key)
    {
        JsonNode? n = root;
        foreach (var part in key.Split('.'))
            if (n is not JsonObject o || !o.TryGetPropertyValue(part, out n)) return null;
        if (n is JsonArray arr && arr.Count > 0)
        {
            // plural forms ["one", "few", "many"] (English: ["one", "many"]), chosen by the "n" argument
            var count = pluralN;
            var i = (long)Math.Abs(Math.Floor(count));
            var idx = Lang != "ru" || arr.Count < 3
                ? (Math.Abs(count - 1) < 1e-9 ? 0 : 1)
                : i % 10 == 1 && i % 100 != 11 ? 0 : i % 10 is >= 2 and <= 4 && (i % 100 < 10 || i % 100 >= 20) ? 1 : 2;
            n = arr[Math.Min(idx, arr.Count - 1)];
        }
        return n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
    }

    [ThreadStatic] static double pluralN;

    public static string Tr(string key, params (string name, object value)[] args)
    {
        pluralN = 0;
        foreach (var (name, value) in args)
            if (name == "n") try { pluralN = Convert.ToDouble(value, CultureInfo.InvariantCulture); } catch { }
        var s = Find(Lang == "ru" ? ru : en, key) ?? Find(en, key) ?? key;
        foreach (var (name, value) in args) s = s.Replace("{" + name + "}", Convert.ToString(value, CultureInfo.CurrentCulture));
        return s;
    }

    /// <summary>Russian plural forms: one|few|many, chosen by n.</summary>
    public static string Plural(double n, string one, string few, string many)
    {
        if (Lang != "ru") return Math.Abs(n - 1) < 1e-9 ? one : many;
        var i = (long)Math.Abs(Math.Floor(n));
        if (i % 10 == 1 && i % 100 != 11) return one;
        if (i % 10 is >= 2 and <= 4 && (i % 100 < 10 || i % 100 >= 20)) return few;
        return many;
    }

    public static CultureInfo Culture => CultureInfo.GetCultureInfo(Lang == "ru" ? "ru-RU" : "en-US");
}
