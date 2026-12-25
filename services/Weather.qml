pragma Singleton
// Weather from Open-Meteo (no key). Only coordinates are sent; if just a city
// name is set, it is looked up once on Open-Meteo's geocoder and the
// coordinates are saved. Refreshed every 20 min; rain / snow coming soon pops up.
import QtQuick
import qs.core
import Quickshell

Singleton {
    id: w

    readonly property var cfg: Config.v.weather
    readonly property bool enabled: Config.v.modules.weather
    readonly property bool imperial: cfg.units === "imperial"
    property var now: null              // { temp, feels, code, day, wind, hi, lo, hours: [{ h, temp, code, day, pop }] }
    readonly property bool ok: enabled && now !== null
    signal morning()                    // first look at the island after 6:00, once a day

    // ------------------------------------------------------------------ helpers
    function icon(code, day) {
        if (code === 0) return day ? "\ue472" : "\ue330";
        if (code <= 2) return day ? "\ue540" : "\ue53e";
        if (code === 3) return "\ue1aa";
        if (code === 45 || code === 48) return "\ue53c";
        if (code >= 95) return "\ue1b2";
        if (isSnow(code)) return "\ue1b8";
        return "\ue1b4";
    }
    function color(code, day) {
        if (code === 0 && day) return Theme.yellow;
        if (code >= 95) return Theme.yellow;
        if ((code >= 51 && code <= 67) || (code >= 80 && code <= 82)) return Theme.sky;
        return Theme.text;
    }
    function name(code) { const s = I18n.tr("weather.codes." + code); return s.startsWith("weather.") ? "" : s; }
    function isPrecip(code) { return code >= 51 && code !== 45 && code !== 48; }
    function isSnow(code) { return (code >= 71 && code <= 77) || code === 85 || code === 86; }
    function freezing(t) { return imperial ? t < 32 : t < 0; }
    function deg(t) { const r = Math.round(t); return (r < 0 ? "−" + (-r) : String(r)) + "°"; }
    // background animation for the weather card
    readonly property string fx: {
        if (!now) return "";
        if (isSnow(now.code) || (isPrecip(now.code) && freezing(now.temp))) return "snow";
        if (isPrecip(now.code)) return "rain";
        if (now.code <= 2) return now.day ? "sun" : "stars";
        return "";
    }

    // ------------------------------------------------------------------ fetching
    function refresh() {
        if (!enabled) return;
        if (cfg.lat === null || cfg.lon === null) { if (cfg.city) geocode(cfg.city); return; }
        const url = "https://api.open-meteo.com/v1/forecast?latitude=" + cfg.lat + "&longitude=" + cfg.lon
            + "&current=temperature_2m,apparent_temperature,weather_code,is_day,wind_speed_10m"
            + "&hourly=temperature_2m,weather_code,precipitation_probability,is_day"
            + "&daily=temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=2"
            + (imperial ? "&temperature_unit=fahrenheit&wind_speed_unit=mph" : "&wind_speed_unit=ms");
        get(url, d => { parse(d); timer.interval = 20 * 60000; timer.restart(); },
            () => { timer.interval = 120000; timer.restart(); });
    }
    // settings: up to 6 places for a name -> cb([{ name, region, country, lat, lon }]) ([] if none or offline)
    function search(q, cb) {
        get("https://geocoding-api.open-meteo.com/v1/search?count=6&language=" + I18n.lang + "&name=" + encodeURIComponent(q),
            d => cb((d.results ?? []).map(r => ({
                name: r.name, region: r.admin1 ?? "", country: r.country ?? "",
                lat: Math.round(r.latitude * 100) / 100, lon: Math.round(r.longitude * 100) / 100
            }))),
            () => cb([]));
    }
    // a place picked in settings: name and coordinates together (no second lookup)
    function setPlace(p) {
        lastCity = p.name;
        Config.patch({ "weather.city": p.name, "weather.lat": p.lat, "weather.lon": p.lon });
    }
    function geocode(city) {
        get("https://geocoding-api.open-meteo.com/v1/search?count=1&language=" + I18n.lang + "&name=" + encodeURIComponent(city),
            d => {
                const r = d.results?.[0];
                if (!r) { console.warn("ostrov: weather: city not found:", city); return; }
                Config.set("weather.lat", Math.round(r.latitude * 100) / 100, false);
                Config.set("weather.lon", Math.round(r.longitude * 100) / 100);
                refresh();
            }, () => { timer.interval = 120000; timer.restart(); });
    }
    function get(url, done, fail) {
        const x = new XMLHttpRequest();
        x.onreadystatechange = () => {
            if (x.readyState !== XMLHttpRequest.DONE) return;
            if (x.status !== 200) { fail(); return; }
            try { done(JSON.parse(x.responseText)); } catch (e) { console.warn("ostrov: weather:", e); fail(); }
        };
        x.open("GET", url);
        x.send();
    }
    property string warned: ""
    function parse(d) {
        const c = d.current, h = d.hourly;
        const nowHour = c.time.slice(0, 13);
        let i = h.time.findIndex(t => t.slice(0, 13) === nowHour);
        if (i < 0) i = 0;
        const hours = [];
        for (let k = i + 1; k < Math.min(h.time.length, i + 7); k++)
            hours.push({ h: h.time[k].slice(11, 13), temp: h.temperature_2m[k], code: h.weather_code[k],
                         day: h.is_day[k] === 1, pop: h.precipitation_probability[k] ?? 0 });
        now = { temp: c.temperature_2m, feels: c.apparent_temperature, code: c.weather_code, day: c.is_day === 1,
                wind: c.wind_speed_10m, hi: d.daily.temperature_2m_max[0], lo: d.daily.temperature_2m_min[0], hours: hours };
        // rain / snow within the next two hours (and not already falling): warn once
        if (!cfg.rainAlerts || isPrecip(c.weather_code)) return;
        const soon = hours.slice(0, 2).find(x => isPrecip(x.code) || x.pop >= 60);
        const key = soon ? h.time[i].slice(0, 10) + soon.h : "";
        if (soon && key !== warned && App.ready) {
            warned = key;
            const snow = isSnow(soon.code) || (!isPrecip(soon.code) && freezing(soon.temp + (imperial ? 0 : -1)));
            const k = (snow ? "weather.snowSoon" : "weather.rainSoon") + (soon === hours[0] ? "1" : "2");
            Pops.show({ icon: snow ? "\ue1b8" : "\ue1b4", color: snow ? "#bfe6ff" : Theme.sky, title: I18n.tr(k),
                        sub: (soon.pop > 0 ? I18n.tr("weather.chance", { p: soon.pop }) + "  ·  " : "") + deg(soon.temp) });
        }
    }
    Timer { id: timer; interval: 4000; running: w.enabled; onTriggered: w.refresh() }
    // settings changed: fetch again (and look the city up again if it changed)
    readonly property string cfgKey: JSON.stringify(cfg) + enabled
    onCfgKeyChanged: { if (enabled) { timer.interval = 800; timer.restart(); } }
    // the city typed by hand changed (not picked in settings): look it up again
    property string lastCity: ""
    Component.onCompleted: lastCity = Config.v.weather.city
    Connections {
        target: Config
        function onVChanged() {
            if (Config.v.weather.city !== w.lastCity) {
                w.lastCity = Config.v.weather.city;
                if (w.lastCity) { Config.set("weather.lat", null, false); Config.set("weather.lon", null); }
            }
        }
    }

    // morning card: once a day after 6:00 (until noon), the first time the island is in view
    function maybeMorning() {
        if (!ok || !App.ready || !cfg.morningCard) return;
        const d = new Date();
        if (d.getHours() < 6 || d.getHours() >= 12) return;
        const day = Qt.formatDate(d, "yyyy-MM-dd");
        if (Store.get("weatherShownDay", "") === day) return;
        Store.set("weatherShownDay", day);
        morning();
    }
    onOkChanged: maybeMorning()
}
