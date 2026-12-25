pragma Singleton
// Dota 2 through Valve's Game State Integration: tools/dota-gsi.py listens on
// localhost and prints a JSON line per change. While a match is on (and you are
// out of the game) the island shows hero · K/D/A · clock; pops for respawn,
// Roshan and Aegis; a result card when it ends. The GSI file is written into
// every Dota 2 install found (tools/dota-setup.sh), with a token made on first run.
import QtQuick
import qs.core
import Quickshell
import Quickshell.Io

Singleton {
    id: d

    readonly property bool enabled: Config.v.modules.games && Config.v.games.dota && Deps.has("python3")
    property var match: null            // live match
    property var result: null           // finished match, not seen yet
    property var today: ({ games: 0, wins: 0 })
    property real respawnAt: 0
    property real nowMs: Date.now()
    readonly property bool live: match !== null && stale.running
    readonly property int respawn: match && !match.alive ? Math.max(0, Math.ceil((respawnAt - nowMs) / 1000)) : 0
    property bool ticking: false        // the island shows the respawn countdown
    signal ended(bool win)

    Timer { id: stale; interval: 45000 }    // Dota sends a heartbeat every 30 s
    Timer {
        interval: 1000; repeat: true
        running: d.live && !d.match.alive && d.ticking
        onTriggered: d.nowMs = Date.now()
    }
    Timer { id: resultTimer; interval: 9000; onTriggered: d.result = null }
    function showResult() { resultTimer.restart(); }
    function pauseResult() { resultTimer.stop(); }

    function team(t) { return t === "radiant" ? I18n.tr("dota.radiant") : t === "dire" ? I18n.tr("dota.dire") : ""; }
    readonly property color roshColor: Theme.orange
    readonly property color aegisColor: Theme.yellow
    // Roshan / Aegis countdowns on the match clock
    readonly property int roshMin: match && match.rk != null ? match.rk + 480 - match.clock : -9999
    readonly property int roshMax: match && match.rk != null ? match.rk + 660 - match.clock : -9999
    readonly property int aegisLeft: match && match.ak != null ? match.ak + 300 - match.clock : -9999
    function clock(s) {
        const neg = s < 0; s = Math.abs(Math.floor(s));
        return (neg ? "−" : "") + Math.floor(s / 60) + ":" + String(s % 60).padStart(2, "0");
    }
    function heroSrc(m) { return m && m.img ? "file://" + m.img : ""; }

    function onLine(line) {
        let x;
        try { x = JSON.parse(line); } catch (e) { return; }
        if (x.t === "live") {
            const m = match;
            if (!m || m.alive !== x.alive || m.resp !== x.resp) respawnAt = Date.now() + x.resp * 1000;
            if (m && !m.alive && x.alive)
                Pops.showGame({ icon: "", image: heroSrc(x), color: Theme.green, title: I18n.tr("dota.respawned"),
                                sub: I18n.tr("dota.toBattle", { hero: x.name }) });
            if (x.rk != null && (!m || m.rk !== x.rk))
                Pops.showGame({ icon: "\ue916", color: roshColor, title: I18n.tr("dota.roshKilled"),
                                sub: (x.rt ? team(x.rt) + "  ·  " : "") + I18n.tr("dota.roshRespawn", { a: clock(x.rk + 480), b: clock(x.rk + 660) }) });
            else if (m && x.rk != null && m.rk === x.rk && m.clock < x.rk + 480 && x.clock >= x.rk + 480)
                Pops.showGame({ icon: "\ue916", color: roshColor, title: I18n.tr("dota.roshMaybe"),
                                sub: I18n.tr("dota.windowUntil", { t: clock(x.rk + 660) }) });
            if (x.ak != null && (!m || m.ak !== x.ak))
                Pops.showGame({ icon: "\ue40a", color: aegisColor, title: I18n.tr("dota.aegis"),
                                sub: I18n.tr("dota.aegisBurns", { t: clock(x.ak + 300) }) });
            nowMs = Date.now();
            match = x;
            result = null;
            stale.restart();
        } else if (x.t === "idle") {
            match = null;
        } else if (x.t === "end") {
            match = null;
            result = x;
            today = x.today;
        } else if (x.t === "today") {
            today = { games: x.games, wins: x.wins };
        }
    }

    // ------------------------------------------------------------------ token + GSI file + listener
    readonly property string token: Config.v.games.token
    readonly property int port: Config.v.games.port
    // setup runs on the next tick: called inside a binding update (enabled turns on when
    // Deps is ready, a new token...) it would read stale values and the write was skipped
    onEnabledChanged: Qt.callLater(setup)
    Component.onCompleted: Qt.callLater(setup)
    Connections { target: Config; function onLoadedChanged() { Qt.callLater(d.setup); } }
    function setup() {
        if (!enabled || !Config.loaded) return;     // never make a token before the file is read
        if (!token) {
            let s = "";
            for (let i = 0; i < 24; i++) s += "0123456789abcdef"[Math.floor(Math.random() * 16)];
            Config.set("games.token", "ostrov-" + s);
            return;                         // onTokenChanged comes back here
        }
        setupProc.running = true;
    }
    onTokenChanged: Qt.callLater(setup)
    // where the GSI file is: -1 not checked yet, 0 no Dota 2 found, N installs
    property int installs: -1
    property int _found: 0
    Process {
        id: setupProc
        property bool removing: false
        command: removing ? [Paths.tool("dota-setup.sh"), "--remove"] : [Paths.tool("dota-setup.sh"), String(d.port), d.token]
        onStarted: d._found = 0
        stdout: SplitParser {
            onRead: line => {
                if (line.startsWith("written")) console.info("ostrov: dota:", line);
                if (line.startsWith("written") || line.startsWith("same")) d._found++;
            }
        }
        onExited: { d.installs = removing ? 0 : d._found; removing = false; }
    }
    function reinstall() { if (enabled && token) { setupProc.removing = false; setupProc.running = true; } }
    function removeFiles() { setupProc.removing = true; setupProc.running = true; }
    readonly property bool listening: gsi.running
    Process {
        id: gsi
        running: d.enabled && d.token !== "" && !d.restarting && !d.cooling
        command: ["python3", "-I", Paths.tool("dota-gsi.py")]
        environment: ({ OSTROV_GSI_PORT: String(d.port), OSTROV_GSI_TOKEN: d.token,
                        OSTROV_STATE: Paths.state, OSTROV_CACHE: Paths.cache })
        stdout: SplitParser { onRead: data => d.onLine(data) }
        // crashed or the port was busy: wait 10 s and try again (a flag, so the binding above stays)
        onExited: if (d.enabled && !d.restarting) { d.cooling = true; restart.restart(); }
    }
    property bool cooling: false
    Timer { id: restart; interval: 10000; onTriggered: d.cooling = false }
    // a new port: write the GSI file again and listen there
    property bool restarting: false
    onPortChanged: if (enabled && token) { restarting = true; portTimer.restart(); }
    Timer { id: portTimer; interval: 700; onTriggered: { d.restarting = false; Qt.callLater(d.setup); } }
}
