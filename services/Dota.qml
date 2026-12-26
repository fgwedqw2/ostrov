pragma Singleton
// Dota 2 through Valve's Game State Integration (lines from tools/gsi.py, see Gsi).
// While a match is on (and you are out of the game) the island shows hero · K/D/A ·
// clock; pops for respawn, Roshan and Aegis; a result card when it ends.
import QtQuick
import qs.core
import Quickshell
import Quickshell.Io

Singleton {
    id: d

    property var match: null            // live match
    property var result: null           // finished match, not seen yet
    property var today: ({ games: 0, wins: 0, losses: 0 })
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
            today = { games: x.games, wins: x.wins, losses: x.losses ?? x.games - x.wins };
        }
    }
}
