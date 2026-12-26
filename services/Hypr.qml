pragma Singleton
// Hyprland: which screen the island lives on, fullscreen and game mode there,
// the keyboard layout, and focusing an app's window.
import QtQuick
import qs.core
import Quickshell
import Quickshell.Io
import Quickshell.Hyprland

Singleton {
    id: h

    // ------------------------------------------------------------------ screen
    // appearance.monitor: "focused" (follows you), "primary" (the first one) or an output name
    readonly property var screen: {
        const want = Config.v.appearance.monitor, all = Quickshell.screens;
        if (!all.length) return null;
        const name = want === "focused" ? (Hyprland.focusedMonitor?.name ?? "") : want === "primary" ? "" : want;
        return all.find(s => s.name === name) ?? all[0];
    }
    readonly property var monitor: screen ? Hyprland.monitorFor(screen) : null
    readonly property var workspace: monitor?.activeWorkspace ?? null
    readonly property bool fullscreen: (workspace?.hasFullscreen ?? false) && Config.v.behavior.hideOnFullscreen
    readonly property int windows: workspace?.toplevels?.values?.length ?? 0

    // ------------------------------------------------------------------ game mode
    // the island's own toggle, or Hyprland with animations turned off (HyDE game mode and the like)
    property bool gameToggle: false
    property bool animationsOff: false
    readonly property bool gameMode: gameToggle || (animationsOff && Config.v.behavior.hideInGameMode)
    function setGameMode(on) {
        gameToggle = on;
        const cmd = Config.v.gameMode.command;
        if (cmd) Quickshell.execDetached(["sh", "-c", cmd]);
    }
    Process {
        id: animProbe
        running: true
        command: ["hyprctl", "getoption", "animations:enabled"]
        stdout: StdioCollector { onStreamFinished: h.animationsOff = /false|int: 0/.test(text.split("\n")[0]) }
    }

    // ------------------------------------------------------------------ keyboard layout
    property string layout: ""                  // "English (US)", "Russian"...
    signal layoutSwitched()
    readonly property var codes: ({
        english: "EN", russian: "RU", ukrainian: "UA", belarusian: "BY", kazakh: "KZ", german: "DE",
        french: "FR", spanish: "ES", italian: "IT", portuguese: "PT", polish: "PL", czech: "CZ",
        turkish: "TR", japanese: "JA", korean: "KO", chinese: "ZH", arabic: "AR", hebrew: "HE",
        greek: "EL", georgian: "KA", armenian: "HY", swedish: "SV", finnish: "FI", norwegian: "NO",
        danish: "DA", dutch: "NL", hungarian: "HU", romanian: "RO", bulgarian: "BG", serbian: "SR"
    })
    readonly property string layoutCode: {
        const w = layout.toLowerCase().split(/[\s(]/)[0];
        return codes[w] ?? layout.slice(0, 2).toUpperCase();
    }
    Process {
        running: true
        command: ["hyprctl", "devices", "-j"]
        stdout: StdioCollector {
            onStreamFinished: {
                try {
                    const k = JSON.parse(text).keyboards.find(k => k.main) ?? JSON.parse(text).keyboards[0];
                    if (k && h.layout === "") h.layout = k.active_keymap;
                } catch (e) {}
            }
        }
    }

    // ------------------------------------------------------------------ events
    Connections {
        target: Hyprland
        function onRawEvent(event) {
            const n = event.name;
            if (n === "fullscreen" || n === "workspace" || n === "workspacev2" || n === "focusedmon"
                    || n === "focusedmonv2" || n === "closewindow" || n === "openwindow"
                    || n === "movewindowv2" || n === "activewindowv2") {
                Hyprland.refreshWorkspaces();
                if (n !== "activewindowv2") Hyprland.refreshToplevels();
            }
            if (n === "configreloaded") { animProbe.running = true; h.applyRules(); }
            if (n === "activelayout") {
                const name = event.data.slice(event.data.lastIndexOf(",") + 1);
                if (name && name !== h.layout) { h.layout = name; h.layoutSwitched(); }
            }
        }
    }

    // ------------------------------------------------------------------ focus an app
    // "AyuGram Desktop" -> the window whose class has "ayugram" in it (else a title match)
    property string focusWanted: ""
    // a window whose title matches exactly (the settings window)
    function focusTitle(re) {
        titleProbe.wanted = re;
        titleProbe.running = true;
    }
    Process {
        id: titleProbe
        property string wanted: ""
        command: ["hyprctl", "clients", "-j"]
        stdout: StdioCollector {
            onStreamFinished: {
                let list;
                try { list = JSON.parse(text); } catch (e) { return; }
                const re = new RegExp(titleProbe.wanted);
                const hit = list.find(c => c.pid === Quickshell.processId && re.test(c.title ?? ""));
                if (hit) Quickshell.execDetached(["sh", "-c",
                    "hyprctl dispatch \"hl.dsp.focus({ window = 'address:$1' })\" | grep -q '^ok' || hyprctl dispatch focuswindow \"address:$1\"",
                    "sh", hit.address]);
            }
        }
    }
    function focusApp(app) {
        if (!app) return;
        focusWanted = app.toLowerCase();
        clientsProbe.running = true;
    }
    Process {
        id: clientsProbe
        command: ["hyprctl", "clients", "-j"]
        stdout: StdioCollector {
            onStreamFinished: {
                let list;
                try { list = JSON.parse(text); } catch (e) { return; }
                const words = h.focusWanted.split(/[^\p{L}\p{N}]+/u).filter(w => w.length >= 3 && w !== "desktop" && w !== "app");
                if (!words.length) return;
                const hit = list.find(c => words.some(w => (c.class + " " + c.initialClass).toLowerCase().includes(w)))
                         ?? list.find(c => words.some(w => w.length >= 5 && (c.title ?? "").toLowerCase().includes(w)));
                // Lua config (Hyprland 0.57+) first, the classic dispatcher if that is refused
                if (hit) Quickshell.execDetached(["sh", "-c",
                    "hyprctl dispatch \"hl.dsp.focus({ window = 'address:$1' })\" | grep -q '^ok' || hyprctl dispatch focuswindow \"address:$1\"",
                    "sh", hit.address]);
            }
        }
    }

    // ------------------------------------------------------------------ own rules
    // Blur behind the island and the Control Center, no open/close animation on the
    // layers, and floating settings and first-run windows. Added at runtime, so nothing in the
    // user's config changes; Hyprland drops them on reload, so they are added again.
    // Lua config (0.55+): hyprctl eval; hyprland.conf: hyprctl keyword.
    readonly property bool rulesOn: Config.v.appearance.hyprRules
    onRulesOnChanged: if (rulesOn) applyRules()
    Component.onCompleted: applyRules()
    readonly property var layers: [
        { id: "ostrov_island", ns: "^ostrov$", blur: true, alpha: 0.1 },
        { id: "ostrov_cc", ns: "^ostrov-cc$", blur: true, alpha: 0.3 },
        { id: "ostrov_fx", ns: "^ostrov-(lyrics|halo|snow)$", blur: false }
    ]
    readonly property string settingsTitle: "^Ostrov · .*$"
    readonly property string welcomeTitle: "^Ostrov — .*$"
    readonly property var ownWindows: [
        { id: "ostrov_settings", title: settingsTitle, size: "920 660" },
        { id: "ostrov_welcome", title: welcomeTitle, size: "720 560" }
    ]
    function applyRules() {
        if (!rulesOn) return;
        let lua = "", conf = [];
        for (const l of layers) {
            lua += 'hl.layer_rule({ name = "' + l.id + '", match = { namespace = "' + l.ns + '" }, no_anim = true'
                 + (l.blur ? ", blur = true, ignore_alpha = " + l.alpha : "") + " })\n";
            conf.push("layerrule", "no_anim true,match:namespace " + l.ns);
            if (l.blur) conf.push("layerrule", "blur true,match:namespace " + l.ns, "layerrule", "ignore_alpha " + l.alpha + ",match:namespace " + l.ns);
        }
        for (const w of ownWindows) {
            lua += 'hl.window_rule({ name = "' + w.id + '", match = { title = "' + w.title + '" }, float = true, center = true, size = "' + w.size + '" })\n';
            conf.push("windowrule", "float true,match:title " + w.title, "windowrule", "center true,match:title " + w.title,
                      "windowrule", "size " + w.size + ",match:title " + w.title);
        }
        rulesProc.command = ["sh", "-c",
            'r=$(hyprctl eval "$1" 2>&1); case "$r" in ok*) echo eval; exit;; esac; shift; '
            + 'while [ $# -ge 2 ]; do hyprctl keyword "$1" "$2" >/dev/null 2>&1; shift 2; done; echo keyword',
            "sh", lua].concat(conf);
        rulesProc.running = true;
    }
    Process {
        id: rulesProc
        stdout: StdioCollector { onStreamFinished: console.info("ostrov: hyprland rules via", text.trim()) }
    }
}
