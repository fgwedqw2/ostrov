pragma Singleton
// Which optional programs are installed. Features that need a missing one hide
// themselves or fall back (no cava: calm fake bars; no hyprsunset: no brightness).
import QtQuick
import Quickshell
import Quickshell.Io

Singleton {
    id: d
    property var found: ({})
    property bool ready: false
    function has(bin) { return !!found[bin]; }
    readonly property var wanted: ["cava", "hyprsunset", "pw-play", "paplay", "python3", "busctl",
        "dunstctl", "makoctl", "swaync-client", "pavucontrol", "hyde-shell", "wpctl"]

    Process {
        running: true
        command: ["sh", "-c", "for b in \"$@\"; do command -v \"$b\" >/dev/null 2>&1 && echo \"$b\"; done", "sh"].concat(d.wanted)
        stdout: StdioCollector {
            onStreamFinished: {
                const f = {};
                for (const b of text.split("\n")) if (b) f[b] = true;
                d.found = f;
                d.ready = true;
                const missing = d.wanted.filter(b => !f[b]);
                if (missing.length) console.info("ostrov: not installed (optional):", missing.join(" "));
            }
        }
    }
}
