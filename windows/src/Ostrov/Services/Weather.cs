// Weather from Open-Meteo (no key), ported from the Linux service. Only coordinates are sent;
// if just a city name is set, it is looked up once on Open-Meteo's geocoder and the coordinates
// are saved. Refreshed every 20 min; rain / snow coming soon pops up once.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;
using Ostrov.Core;

namespace Ostrov.Services;

public static class Weather
{
    public sealed record Hour(string H, double Temp, int Code, bool Day, int Pop);
    public sealed record Now(double Temp, double Feels, int Code, bool Day, double Wind, double Hi, double Lo, List<Hour> Hours);
    public sealed record Place(string Name, string Region, string Country, double Lat, double Lon);

    public static bool Enabled => Config.Bool("modules.weather", true);
    public static bool Imperial => Config.Str("weather.units", "metric") == "imperial";
    public static Now? Current { get; private set; }
    public static bool Ok => Enabled && Current != null;
    public static event Action? Changed;
    public static event Action? Morning;          // first look at the island after 6:00, once a day

    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(12) };
    static readonly DispatcherTimer timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(4) };
    static string lastCity = "", warned = "";
    static bool busy, started;

    public static void Start()
    {
        started = true;
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Ostrov/" + App.Version);
        lastCity = Config.Str("weather.city");
        timer.Tick += (_, _) => { timer.Stop(); _ = Refresh(); };
        Config.Changed += key =>
        {
            if (key != "" && !key.StartsWith("weather.") && key != "modules.weather") return;
            // the city typed by hand changed (not picked from the search): look it up again
            var city = Config.Str("weather.city");
            if (city != lastCity)
            {
                lastCity = city;
                if (city != "") { Config.Set("weather.lat", null, false); Config.Set("weather.lon", null); }
            }
            if (!Enabled) { Current = null; Changed?.Invoke(); return; }
            Again(800);
        };
        if (Enabled) timer.Start();
    }

    static void Again(int ms) { timer.Stop(); timer.Interval = TimeSpan.FromMilliseconds(ms); timer.Start(); }

    // ------------------------------------------------------------------ helpers
    public static string Icon(int code, bool day)
    {
        if (code == 0) return day ? "\ue472" : "\ue330";
        if (code <= 2) return day ? "\ue540" : "\ue53e";
        if (code == 3) return "\ue1aa";
        if (code is 45 or 48) return "\ue53c";
        if (code >= 95) return "\ue1b2";
        if (IsSnow(code)) return "\ue1b8";
        return "\ue1b4";
    }
    public static Color ColorOf(int code, bool day)
    {
        if (code == 0 && day) return Theme.Yellow;
        if (code >= 95) return Theme.Yellow;
        if (code is >= 51 and <= 67 or >= 80 and <= 82) return Theme.Sky;
        return Theme.Text;
    }
    public static string Name(int code) { var s = I18n.Tr("weather.codes." + code); return s.StartsWith("weather.") ? "" : s; }
    public static bool IsPrecip(int code) => code >= 51 && code != 45 && code != 48;
    public static bool IsSnow(int code) => code is >= 71 and <= 77 or 85 or 86;
    static bool Freezing(double t) => Imperial ? t < 32 : t < 0;
    public static string Deg(double t) { var r = (int)Math.Round(t); return (r < 0 ? "−" + (-r) : r.ToString(CultureInfo.InvariantCulture)) + "°"; }

    // ------------------------------------------------------------------ fetching
    public static async Task Refresh()
    {
        if (!Enabled || busy) return;
        var lat = Config.NumOrNull("weather.lat");
        var lon = Config.NumOrNull("weather.lon");
        if (lat == null || lon == null)
        {
            var city = Config.Str("weather.city");
            if (city != "") await Geocode(city);
            return;
        }
        var inv = CultureInfo.InvariantCulture;
        var url = "https://api.open-meteo.com/v1/forecast?latitude=" + lat.Value.ToString(inv) + "&longitude=" + lon.Value.ToString(inv)
            + "&current=temperature_2m,apparent_temperature,weather_code,is_day,wind_speed_10m"
            + "&hourly=temperature_2m,weather_code,precipitation_probability,is_day"
            + "&daily=temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=2"
            + (Imperial ? "&temperature_unit=fahrenheit&wind_speed_unit=mph" : "&wind_speed_unit=ms");
        busy = true;
        try
        {
            var d = JsonNode.Parse(await http.GetStringAsync(url))!;
            Parse(d);
            Again(20 * 60000);
        }
        catch (Exception e) { Log.Warn("weather: " + e.Message); Again(120000); }
        finally { busy = false; }
    }

    /// <summary>Up to 6 places for a name ([] when none or offline). Sends the name to Open-Meteo's geocoder.</summary>
    public static async Task<List<Place>> Search(string q)
    {
        try
        {
            var d = JsonNode.Parse(await http.GetStringAsync("https://geocoding-api.open-meteo.com/v1/search?count=6&language="
                + I18n.Lang + "&name=" + Uri.EscapeDataString(q.Trim())));
            return (d?["results"] as JsonArray ?? new JsonArray()).OfType<JsonObject>().Select(r => new Place(
                (string?)r["name"] ?? "", (string?)r["admin1"] ?? "", (string?)r["country"] ?? "",
                Math.Round((double?)r["latitude"] ?? 0, 2), Math.Round((double?)r["longitude"] ?? 0, 2))).ToList();
        }
        catch (Exception e) { Log.Warn("weather: search: " + e.Message); return new(); }
    }

    /// <summary>A place picked in the settings: name and coordinates together (no second lookup).</summary>
    public static void SetPlace(Place p)
    {
        lastCity = p.Name;
        Config.Set("weather.city", p.Name, false);
        Config.Set("weather.lat", p.Lat, false);
        Config.Set("weather.lon", p.Lon);
    }

    static async Task Geocode(string city)
    {
        var found = await Search(city);
        if (found.Count == 0) { Log.Warn("weather: city not found"); Again(120000); return; }
        Config.Set("weather.lat", found[0].Lat, false);
        Config.Set("weather.lon", found[0].Lon);
    }

    static void Parse(JsonNode d)
    {
        var c = d["current"]!; var h = d["hourly"]!; var daily = d["daily"]!;
        var times = h["time"]!.AsArray().Select(x => (string)x!).ToList();
        var nowHour = ((string)c["time"]!)[..13];
        var i = Math.Max(0, times.FindIndex(t => t[..13] == nowHour));
        var hours = new List<Hour>();
        for (var k = i + 1; k < Math.Min(times.Count, i + 7); k++)
            hours.Add(new Hour(times[k].Substring(11, 2), (double)h["temperature_2m"]![k]!, (int)h["weather_code"]![k]!,
                (int)h["is_day"]![k]! == 1, (int?)h["precipitation_probability"]![k] ?? 0));
        var code = (int)c["weather_code"]!;
        Current = new Now((double)c["temperature_2m"]!, (double)c["apparent_temperature"]!, code, (int)c["is_day"]! == 1,
            (double)c["wind_speed_10m"]!, (double)daily["temperature_2m_max"]![0]!, (double)daily["temperature_2m_min"]![0]!, hours);
        Log.Info($"weather: {Deg(Current.Temp)}, code {code}");
        Changed?.Invoke();

        // rain / snow within the next two hours (and not already falling): warn once
        if (!Config.Bool("weather.rainAlerts", true) || IsPrecip(code)) return;
        var soon = hours.Take(2).FirstOrDefault(x => IsPrecip(x.Code) || x.Pop >= 60);
        var key = soon != null ? times[i][..10] + soon.H : "";
        if (soon == null || key == warned || !started) return;
        warned = key;
        var snow = IsSnow(soon.Code) || (!IsPrecip(soon.Code) && Freezing(soon.Temp + (Imperial ? 0 : -1)));
        var k2 = (snow ? "weather.snowSoon" : "weather.rainSoon") + (soon == hours[0] ? "1" : "2");
        Pops.Show(snow ? "\ue1b8" : "\ue1b4", snow ? Theme.Hex("#bfe6ff") : Theme.Sky, I18n.Tr(k2),
            (soon.Pop > 0 ? I18n.Tr("weather.chance", ("p", soon.Pop)) + "  ·  " : "") + Deg(soon.Temp));
    }

    // morning card: once a day after 6:00 (until noon), the first time the island is in view
    public static void MaybeMorning()
    {
        if (!Ok || !Config.Bool("weather.morningCard", true)) return;
        var d = DateTime.Now;
        if (d.Hour < 6 || d.Hour >= 12) return;
        var day = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (Store.Str("weatherShownDay") == day) return;
        Store.Set("weatherShownDay", day);
        Morning?.Invoke();
    }

    // ------------------------------------------------------------------ sample data for the self-test
    public static void Sample(Now? now) { Current = now; Changed?.Invoke(); }
}

/// <summary>Short one-off cards in the island (rain soon...).</summary>
/// <summary>Short pop-ups in the island. Game pops (respawn, Roshan, bomb, rounds...) win while a match
/// is on; others (weather) wait their turn.</summary>
public static class Pops
{
    public sealed record Pop(string Icon, Color Color, string Title, string Sub, string? Image = null);
    static Pop? game, other;
    public static Pop? Current => game != null && (Dota.Live || Cs2.Live) ? game : other;
    public static event Action? Changed;
    static readonly DispatcherTimer gameTimer = new() { Interval = TimeSpan.FromMilliseconds(4200) };
    static readonly DispatcherTimer otherTimer = new() { Interval = TimeSpan.FromMilliseconds(4200) };

    static Pops()
    {
        gameTimer.Tick += (_, _) => { gameTimer.Stop(); game = null; Changed?.Invoke(); };
        otherTimer.Tick += (_, _) => { otherTimer.Stop(); other = null; Changed?.Invoke(); };
    }

    public static void Show(string icon, Color color, string title, string sub, int ms = 4200)
    {
        other = new Pop(icon, color, title, sub);
        otherTimer.Stop(); otherTimer.Interval = TimeSpan.FromMilliseconds(ms); otherTimer.Start();
        Sounds.Play("chime", 0.28);
        Changed?.Invoke();
    }

    public static void ShowGame(string icon, Color color, string title, string sub, string? image = null)
    {
        game = new Pop(icon, color, title, sub, image);
        gameTimer.Stop(); gameTimer.Start();
        Sounds.Play("chime", 0.28);
        Changed?.Invoke();
    }

    public static void Dismiss()
    {
        var cur = Current;
        if (cur == null) return;
        if (cur == game) { gameTimer.Stop(); game = null; }
        else { otherTimer.Stop(); other = null; }
        Changed?.Invoke();
    }
}
