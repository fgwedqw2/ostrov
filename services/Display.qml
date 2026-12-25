pragma Singleton
// Brightness (software dim) and night light through hyprsunset. Applied whenever
// screen.* changes (Control Center, settings window, or config.json by hand), at
// most every 70 ms. At start only if something differs from the defaults, so
// Ostrov never resets a hyprsunset someone else set up. Hidden without hyprsunset.
import QtQuick
import qs.core
import Quickshell

Singleton {
    id: s
    readonly property bool available: Deps.has("hyprsunset")
    readonly property var cfg: Config.v.screen
    readonly property bool custom: cfg.nightLight || cfg.brightness < 0.99
    property bool touched: false            // something was applied this run

    readonly property string key: JSON.stringify(cfg)
    onKeyChanged: if (App.ready && available && (touched || custom)) throttle.start()
    Timer { interval: 2500; running: s.available; onTriggered: if (s.custom) s.apply() }
    Timer { id: throttle; interval: 70; onTriggered: s.apply() }
    function apply() {
        if (!available) return;
        touched = true;
        Quickshell.execDetached(["hyprctl", "hyprsunset", "temperature", String(cfg.nightLight ? cfg.warmth : 6500)]);
        Quickshell.execDetached(["hyprctl", "hyprsunset", "gamma", String(Math.round(cfg.brightness * 100))]);
    }

    // setters for the Control Center (applied by the watcher above)
    function setBrightness(b, final) { Config.set("screen.brightness", b, final === true); }
    function toggleNight() { Config.set("screen.nightLight", !cfg.nightLight); }
    function warmer(up) {
        Config.patch({ "screen.warmth": Math.max(2500, Math.min(5500, cfg.warmth + (up ? -250 : 250))), "screen.nightLight": true });
    }
}
