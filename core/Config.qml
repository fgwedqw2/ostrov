pragma Singleton
// Settings: ~/.config/ostrov/config.json, followed live.
// Every key has a default here; a missing or wrong-typed key in the file falls back
// to it, unknown keys are kept. Old files are brought up to date by migrate().
//   read:  Config.v.weather.city            (bindings update on change)
//   write: Config.set("weather.city", "Oslo")   (write=false: live only, e.g. while dragging)
import QtQuick
import Quickshell
import Quickshell.Io

Singleton {
    id: c

    readonly property int version: 1
    readonly property var defaults: ({
        version: 1,
        language: "auto",                  // auto | ru | en
        appearance: {
            theme: "auto",                 // auto | wallbash | pywal | dark | graphite | ocean | rose | custom
            customColors: { bg: "#0e0e12", text: "#ffffff", accent: "#8ab4ff" },
            accentFromCover: true,         // tint music pages with the album cover
            opacity: 88,                   // island background, %
            glass: true,                   // liquid-glass edge
            monitor: "focused",            // focused | primary | an output name (DP-1)
            offsetY: 4,                    // px from the top of the screen
            hyprRules: true                // Ostrov adds its own Hyprland rules at runtime (blur, settings window)
        },
        behavior: {
            hoverExpand: true,
            peekOnTrackChange: true,
            scrollVolume: true,
            middleClickPlayPause: true,
            hideOnFullscreen: true,
            hideInGameMode: true           // Hyprland animations off (HyDE game mode and the like)
        },
        modules: {
            music: true, lyrics: true, desktopLyrics: false, notifications: true, volumeOsd: true,
            weather: true, timer: true, keyboard: true, mic: true, games: true
        },
        effects: {
            musicGlow: true,
            seasonal: "auto",              // auto (Dec 15 .. Jan 10) | always | off
            weatherFx: true,
            confetti: true,
            eco: false                     // fewer redraws: no glow, garland, snow, weather animation
        },
        gameMode: {
            command: ""                    // optional: also run this when game mode is toggled (e.g. "hyde-shell gamemode")
        },
        weather: {
            city: "",                      // looked up on Open-Meteo when lat / lon are empty
            lat: null, lon: null,
            units: "metric",               // metric | imperial
            morningCard: true,
            rainAlerts: true
        },
        notifications: {
            backend: "auto",               // auto | server | monitor
            avatars: true,
            clickToFocus: true,
            gameDnd: true,
            timeout: 5,                    // seconds
            blocklist: []                  // app names that never pop up
        },
        sounds: { enabled: true, volume: 1 },            // volume: 0..1, on top of each sound's own level
        screen: { nightLight: false, warmth: 4200, brightness: 1 },
        games: { dota: true, cs2: true, port: 53742, token: "" }
    })

    property var v: merge(defaults, {})
    property bool loaded: false
    property bool firstRun: false           // there was no config.json at start: the first-run window opens
    property string lastLoaded: ""
    property var recentWrites: []           // our own last writes: their echoes from the watcher are ignored

    function clone(o) { return JSON.parse(JSON.stringify(o)); }
    function isObj(o) { return o !== null && typeof o === "object" && !Array.isArray(o); }
    function merge(def, user) {
        const out = {};
        user = isObj(user) ? user : {};
        for (const k in def) {
            const d = def[k], u = user[k];
            if (isObj(d)) out[k] = merge(d, u);
            else if (u === undefined) out[k] = clone(d);
            else if (d === null || typeof u === typeof d && Array.isArray(u) === Array.isArray(d)) out[k] = clone(u);
            else { console.warn("ostrov: config", k, "has a wrong type, using the default"); out[k] = clone(d); }
        }
        for (const k in user) if (!(k in def)) out[k] = clone(user[k]);
        return out;
    }
    function get(path) { return path.split(".").reduce((o, k) => o == null ? undefined : o[k], v); }
    function set(path, value, write) {
        const n = clone(v), keys = path.split(".");
        let o = n;
        for (let i = 0; i < keys.length - 1; i++) { if (!isObj(o[keys[i]])) o[keys[i]] = {}; o = o[keys[i]]; }
        o[keys[keys.length - 1]] = value;
        v = n;
        if (write !== false) save();
    }
    // several keys at once, one write: patch({ "weather.city": "Oslo", "weather.lat": 59.91 })
    function patch(obj) {
        for (const p in obj) set(p, obj[p], false);
        save();
    }
    function reset() { v = clone(defaults); save(); }
    // rapid changes (two switches in a row, a slider) become one write 120 ms later
    function save() { saveTimer.restart(); }
    Timer { id: saveTimer; interval: 120; onTriggered: c.writeNow() }
    function writeNow() {
        const t = JSON.stringify(v, null, 2) + "\n";
        recentWrites = recentWrites.concat([t]).slice(-8);
        file.setText(t);
    }
    // read the file right away, so nothing ever sees the defaults in place of the
    // user's settings (a Dota token or a city would be replaced at start)
    Component.onCompleted: {
        const txt = file.text();            // blockLoading: waits for the read
        if (txt) apply(txt);
    }
    function apply(txt) {
        if (txt === lastLoaded) return;
        let raw;
        try { raw = JSON.parse(txt); } catch (e) {
            console.warn("ostrov: config.json is not valid JSON, keeping the last good settings:", e);
            loaded = true;
            return;
        }
        lastLoaded = txt;
        const before = raw.version ?? 0;
        v = merge(defaults, migrate(raw));
        loaded = true;
        if (before !== version) save();
    }
    // old layouts -> current
    function migrate(raw) {
        const ver = raw.version ?? 0;
        if (ver < 1) raw.version = 1;       // first public layout
        return raw;
    }

    FileView {
        id: file
        path: Paths.config + "/config.json"
        blockLoading: true
        watchChanges: true
        printErrors: false
        onLoaded: {
            const txt = text();
            if (c.recentWrites.indexOf(txt) >= 0) return;   // our own write coming back
            if (saveTimer.running) return;                    // a change of ours is about to be written: it wins
            c.apply(txt);
        }
        onLoadFailed: err => {
            if (err === FileViewError.FileNotFound) { c.v = c.clone(c.defaults); c.firstRun = true; c.loaded = true; c.save(); }
        }
        onFileChanged: reload()
    }
}
