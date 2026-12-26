pragma Singleton
// Valve's Game State Integration for Dota 2 and Counter-Strike 2. tools/gsi.py listens on
// localhost and prints a JSON line per change; Dota and Cs2 keep the state. The GSI file is
// written into every install of the games turned on (tools/gsi-setup.sh), with a token made
// on first run. One port and one token for both games.
import QtQuick
import qs.core
import Quickshell
import Quickshell.Io

Singleton {
    id: g

    readonly property bool dotaOn: Config.v.modules.games && Config.v.games.dota
    readonly property bool cs2On: Config.v.modules.games && Config.v.games.cs2
    readonly property bool enabled: (dotaOn || cs2On) && Deps.has("python3")
    readonly property string games: [dotaOn ? "dota" : "", cs2On ? "cs2" : ""].filter(s => s !== "").join(",")
    readonly property string token: Config.v.games.token
    readonly property int port: Config.v.games.port
    readonly property bool listening: gsi.running
    // where the GSI files are, per game: -1 not checked yet, 0 game not found, N installs
    property var installs: ({ dota: -1, cs2: -1 })

    // setup runs on the next tick: called inside a binding update (enabled turns on when
    // Deps is ready, a new token...) it would read stale values and the write was skipped
    onEnabledChanged: Qt.callLater(setup)
    onGamesChanged: Qt.callLater(setup)
    onTokenChanged: Qt.callLater(setup)
    Component.onCompleted: Qt.callLater(setup)
    Connections { target: Config; function onLoadedChanged() { Qt.callLater(g.setup); } }
    function setup() {
        if (!enabled || !Config.loaded) return;     // never make a token before the file is read
        if (!token) {
            let s = "";
            for (let i = 0; i < 24; i++) s += "0123456789abcdef"[Math.floor(Math.random() * 16)];
            Config.set("games.token", "ostrov-" + s);
            return;                         // onTokenChanged comes back here
        }
        setupProc.removing = "";
        setupProc.running = true;
    }
    function reinstall() { if (enabled && token) { setupProc.removing = ""; setupProc.running = true; } }
    function removeFiles(game) { setupProc.removing = game; setupProc.running = true; }

    Process {
        id: setupProc
        property string removing: ""
        command: removing !== "" ? [Paths.tool("gsi-setup.sh"), "--remove", removing]
                                 : [Paths.tool("gsi-setup.sh"), String(g.port), g.token, g.games]
        stdout: SplitParser {
            onRead: line => {
                const w = line.split(" ");
                if (w[0] === "written" || w[0] === "removed") console.info("ostrov: gsi:", w[0], w[1]);
                if (w[0] === "found") g.installs = Object.assign({}, g.installs, { [w[1]]: +w[2] });
                if (w[0] === "removed") g.installs = Object.assign({}, g.installs, { [w[1]]: 0 });
            }
        }
        onExited: if (removing !== "") { g.installs = Object.assign({}, g.installs, { [removing]: 0 }); removing = ""; }
    }

    Process {
        id: gsi
        running: g.enabled && g.token !== "" && !g.restarting && !g.cooling
        command: ["python3", "-I", Paths.tool("gsi.py")]
        environment: ({ OSTROV_GSI_PORT: String(g.port), OSTROV_GSI_TOKEN: g.token,
                        OSTROV_STATE: Paths.state, OSTROV_CACHE: Paths.cache })
        stdout: SplitParser { onRead: data => { if (data.startsWith('{"t":"cs.')) Cs2.onLine(data); else Dota.onLine(data); } }
        // crashed or the port was busy: wait 10 s and try again (a flag, so the binding above stays)
        onExited: if (g.enabled && !g.restarting) { g.cooling = true; restart.restart(); }
    }
    property bool cooling: false
    Timer { id: restart; interval: 10000; onTriggered: g.cooling = false }
    // a new port: write the GSI files again and listen there
    property bool restarting: false
    onPortChanged: if (enabled && token) { restarting = true; portTimer.restart(); }
    Timer { id: portTimer; interval: 700; onTriggered: { g.restarting = false; Qt.callLater(g.setup); } }
}
