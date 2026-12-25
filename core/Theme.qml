pragma Singleton
// Look of the island: colours, type, sounds, seasonal flags.
// Colours come from appearance.theme:
//   auto      HyDE wallbash if present, else pywal, else "dark"
//   wallbash  ~/.cache/hyde/wallbash/gtk.css (followed live)
//   pywal     ~/.cache/wal/colors.json (followed live)
//   dark | graphite | ocean | rose | forest   built-in presets
//   custom    appearance.customColors { bg, text, accent }
// Fonts (Inter, Phosphor icons) ship in assets/fonts, nothing to install.
import QtQuick
import Quickshell
import Quickshell.Io

Singleton {
    id: t

    function mix(a, b, k) {
        a = Qt.color(a); b = Qt.color(b);
        return Qt.rgba(a.r + (b.r - a.r) * k, a.g + (b.g - a.g) * k, a.b + (b.b - a.b) * k, 1);
    }
    function alpha(c, a) { c = Qt.color(c); return Qt.rgba(c.r, c.g, c.b, a); }

    // ------------------------------------------------------------------ palette sources
    readonly property var presets: ({
        dark:     { bg: "#0b0b10", text: "#ffffff", accent: "#9ac5e6" },
        graphite: { bg: "#151618", text: "#f4f4f5", accent: "#c9ccd6" },
        ocean:    { bg: "#08131f", text: "#eaf5ff", accent: "#5ac8fa" },
        rose:     { bg: "#170d12", text: "#fff1f5", accent: "#ff8fb1" },
        forest:   { bg: "#0c140f", text: "#effaf2", accent: "#7fd69b" }
    })
    readonly property var themeNames: ["auto", "wallbash", "pywal", "dark", "graphite", "ocean", "rose", "forest", "custom"]

    property string wallbashCss: ""
    property var wal: null
    function wb(name) {
        const m = wallbashCss.match(new RegExp("wallbash_" + name + "\\s+(#[0-9A-Fa-f]{6})\\s*;"));
        return m ? m[1] : "";
    }

    readonly property string source: {
        const th = Config.v.appearance.theme;
        if (th !== "auto") return th;
        if (wb("pry1")) return "wallbash";
        if (wal) return "pywal";
        return "dark";
    }
    // { bg, text, accent } plus, for wallbash, its own accent ramp
    readonly property var base: {
        switch (source) {
        case "wallbash":
            if (!wb("pry1")) return presets.dark;
            return { bg: wb("pry1"), text: wb("txt1") || "#ffffff", accent: wb("1xa7") || "#9ac5e6",
                     ramp: { a1: wb("1xa1"), a3: wb("1xa3"), a6: wb("1xa6"), a7: wb("1xa7"), a8: wb("1xa8"), a9: wb("1xa9") } };
        case "pywal":
            if (!wal) return presets.dark;
            return { bg: wal.special?.background ?? "#0b0b10", text: wal.special?.foreground ?? "#ffffff",
                     accent: wal.colors?.color4 ?? "#9ac5e6" };
        case "custom": {
            const c = Config.v.appearance.customColors;
            return { bg: c.bg ?? "#0b0b10", text: c.text ?? "#ffffff", accent: c.accent ?? "#9ac5e6" };
        }
        default:
            return presets[source] ?? presets.dark;
        }
    }
    readonly property bool hasWallbash: wb("pry1") !== ""
    readonly property bool hasPywal: wal !== null
    // { bg, text, accent } of any theme, for previews in settings
    function paletteOf(name) {
        if (name === "auto") name = hasWallbash ? "wallbash" : hasPywal ? "pywal" : "dark";
        if (name === "wallbash") return hasWallbash ? { bg: wb("pry1"), text: wb("txt1") || "#ffffff", accent: wb("1xa7") || "#9ac5e6" } : null;
        if (name === "pywal") return hasPywal ? { bg: wal.special?.background ?? "#0b0b10", text: wal.special?.foreground ?? "#ffffff", accent: wal.colors?.color4 ?? "#9ac5e6" } : null;
        if (name === "custom") return Config.v.appearance.customColors;
        return presets[name] ?? null;
    }
    function ramp(k, fallback) { return base.ramp && base.ramp[k] ? base.ramp[k] : fallback; }

    readonly property color bg: base.bg
    readonly property color text: base.text
    readonly property color accent: base.accent
    readonly property color a1: ramp("a1", mix(bg, accent, 0.16))
    readonly property color a3: ramp("a3", mix(bg, accent, 0.38))
    readonly property color a6: ramp("a6", mix(accent, bg, 0.18))
    readonly property color a7: ramp("a7", accent)
    readonly property color a8: ramp("a8", mix(accent, "#ffffff", 0.18))
    readonly property color a9: ramp("a9", mix(accent, "#ffffff", 0.42))
    readonly property color dim: alpha(text, 0.62)
    readonly property color faint: alpha(text, 0.38)

    // fixed signal colours (iOS system palette)
    readonly property color green: "#30d158"
    readonly property color red: "#ff453a"
    readonly property color orange: "#ff9f0a"
    readonly property color yellow: "#ffd60a"
    readonly property color sky: "#64d2ff"

    readonly property real opacity: Math.max(0.05, Math.min(1, Config.v.appearance.opacity / 100))
    readonly property bool glass: Config.v.appearance.glass
    readonly property bool eco: Config.v.effects.eco

    // ------------------------------------------------------------------ seasons
    property date today: new Date()
    Timer { interval: 3600000; running: true; repeat: true; onTriggered: t.today = new Date() }
    readonly property bool newYearDates: {
        const m = today.getMonth(), d = today.getDate();
        return (m === 11 && d >= 15) || (m === 0 && d <= 10);
    }
    readonly property bool newYear: {
        const s = Config.v.effects.seasonal;
        return !eco && (s === "always" || (s === "auto" && newYearDates));
    }

    // ------------------------------------------------------------------ type
    readonly property string font: "Inter"
    readonly property string display: "Inter Display"
    readonly property string icons: "Phosphor-Fill"
    readonly property string iconsBold: "Phosphor-Bold"
    Instantiator {
        model: ["Inter-Regular", "Inter-Medium", "Inter-SemiBold", "Inter-Bold", "InterDisplay-Regular",
                "InterDisplay-Medium", "InterDisplay-SemiBold", "InterDisplay-Bold", "Phosphor-Fill", "Phosphor-Bold"]
        delegate: FontLoader {
            required property string modelData
            source: "file://" + Paths.asset("fonts/" + modelData + ".ttf")
        }
    }

    // ------------------------------------------------------------------ sounds (assets/sounds, made for Ostrov)
    function play(name, vol) {
        if (!Config.v.sounds.enabled) return;
        const v = String(Math.max(0, Math.min(1, (vol ?? 0.32) * Config.v.sounds.volume)));
        const f = Paths.asset("sounds/" + name + ".wav");
        if (Deps.has("pw-play")) Quickshell.execDetached(["pw-play", "--volume", v, f]);
        else if (Deps.has("paplay")) Quickshell.execDetached(["paplay", "--volume", String(Math.round(v * 65536)), f]);
    }

    // ------------------------------------------------------------------ files
    FileView {
        path: Paths.home + "/.cache/hyde/wallbash/gtk.css"
        watchChanges: true
        printErrors: false
        onLoaded: t.wallbashCss = text()
        onFileChanged: reload()
    }
    FileView {
        path: Paths.home + "/.cache/wal/colors.json"
        watchChanges: true
        printErrors: false
        onLoaded: { try { t.wal = JSON.parse(text()); } catch (e) { t.wal = null; } }
        onFileChanged: reload()
    }
}
