pragma Singleton
// Counter-Strike 2 through Valve's Game State Integration (lines from tools/gsi.py, see Gsi).
// While a match is on (and you are out of the game) the island shows the score, K/D/A and
// the round: buy time with your money, your health, the bomb countdown. Pops for the bomb
// and each round's result; a result card when the match ends.
import QtQuick
import qs.core
import Quickshell

Singleton {
    id: c

    property var match: null            // live match
    property var result: null           // finished match, not seen yet
    property var today: ({ games: 0, wins: 0, losses: 0 })
    property real nowMs: Date.now()
    readonly property bool live: match !== null && stale.running
    property bool ticking: false        // the island shows the bomb countdown
    // seconds to the explosion while the bomb is planted, else -1
    readonly property int bombLeft: match && match.bomb === "planted" && match.boom
        ? Math.max(0, Math.ceil(match.boom - nowMs / 1000)) : -1
    readonly property color ctColor: "#8db4ff"
    readonly property color tColor: "#f0b257"
    function teamColor(t) { return t === "CT" ? ctColor : tColor; }
    function modeName(m) {
        const s = I18n.tr("cs2.modes." + m);
        return s === "cs2.modes." + m ? m : s;
    }
    function money(n) { return "$" + String(n).replace(/\B(?=(\d{3})+(?!\d))/g, " "); }

    Timer { id: stale; interval: 45000 }    // the game sends a heartbeat every 30 s
    Timer {
        interval: 500; repeat: true
        running: c.live && c.ticking && c.match.bomb === "planted"
        onTriggered: c.nowMs = Date.now()
    }
    Timer { id: resultTimer; interval: 9000; onTriggered: c.result = null }
    function showResult() { resultTimer.restart(); }
    function pauseResult() { resultTimer.stop(); }

    function onLine(line) {
        let x;
        try { x = JSON.parse(line); } catch (e) { return; }
        if (x.t === "cs.live") {
            const m = match;
            nowMs = Date.now();
            if (x.bomb === "planted" && x.boom && (!m || m.bomb !== "planted"))
                Pops.showGame({ icon: "\uee0a", color: Theme.red, title: I18n.tr("cs2.planted"),
                                sub: I18n.tr("cs2.boomIn", { n: Math.max(0, Math.round(x.boom - nowMs / 1000)) }) });
            if (x.rphase === "over" && x.rw && (!m || m.rphase !== "over")) {
                const won = x.rw === x.team;
                const how = x.bomb === "defused" ? I18n.tr("cs2.defused") : x.bomb === "exploded" ? I18n.tr("cs2.exploded") : "";
                Pops.showGame({ icon: won ? "\ue67e" : "\ue4f8", color: won ? Theme.green : Theme.red,
                                title: I18n.tr(won ? "cs2.roundWon" : "cs2.roundLost"),
                                sub: x.us + " : " + x.them + (how ? "  ·  " + how : "") });
            }
            match = x;
            result = null;
            stale.restart();
        } else if (x.t === "cs.idle") {
            match = null;
        } else if (x.t === "cs.end") {
            match = null;
            result = x;
            today = x.today;
        } else if (x.t === "cs.today") {
            today = { games: x.games, wins: x.wins, losses: x.losses };
        }
    }
}
