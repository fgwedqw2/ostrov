pragma Singleton
// One timer or stopwatch at a time. When a timer ends it rings (assets/sounds/ring.wav)
// until stopped or repeated, goes quiet after 90 s, and the card stays up to 10 min.
import QtQuick
import qs.core
import Quickshell
import Quickshell.Io

Singleton {
    id: t

    readonly property bool enabled: Config.v.modules.timer
    property string kind: ""                // "", "timer", "stopwatch"
    property real total: 0
    property real endMs: 0
    property real leftPaused: 0
    property real swStartMs: 0
    property real swAccum: 0
    property bool paused: false
    property bool open: false               // shown big in the island
    property bool done: false
    property real nowMs: Date.now()
    property real last: Store.get("timerLast", 300)
    property real doneAtMs: 0
    property bool ringing: false
    signal finished()

    Timer {
        interval: t.open ? 200 : 1000
        repeat: true
        running: t.kind !== "" && !t.paused
        onTriggered: {
            t.nowMs = Date.now();
            if (t.kind === "timer" && t.left <= 0) t.finish();
        }
    }
    readonly property real left: kind !== "timer" ? 0
        : paused ? leftPaused : Math.max(0, (endMs - nowMs) / 1000)
    readonly property real elapsed: kind !== "stopwatch" ? 0
        : swAccum + (paused ? 0 : Math.max(0, (nowMs - swStartMs) / 1000))
    readonly property real frac: kind === "timer" ? (total > 0 ? left / total : 0) : (elapsed % 60) / 60
    readonly property string text: kind === "timer" ? fmt(Math.ceil(left)) : fmt(Math.floor(elapsed))
    readonly property color color: Theme.orange
    readonly property real overtime: done ? Math.max(0, (nowMs - doneAtMs) / 1000) : 0

    function fmt(s) {
        s = Math.max(0, s);
        const h = Math.floor(s / 3600), m = Math.floor(s % 3600 / 60), x = s % 60;
        return (h > 0 ? h + ":" + String(m).padStart(2, "0") : String(m)) + ":" + String(x).padStart(2, "0");
    }
    function fmtTotal(s) {
        if (s >= 60 && s % 60 === 0) return I18n.tr("timer.min", { n: s / 60 });
        return fmt(s);
    }
    function start(sec) {
        if (!enabled || sec <= 0) return;
        kind = "timer"; total = sec; endMs = Date.now() + sec * 1000;
        paused = false; done = false; nowMs = Date.now();
        Theme.play("pop", 0.3);
    }
    function startStopwatch() {
        if (!enabled) return;
        kind = "stopwatch"; swAccum = 0; swStartMs = Date.now();
        paused = false; done = false; nowMs = Date.now();
        Theme.play("pop", 0.3);
    }
    function pause() {
        const now = Date.now();
        if (paused) {
            if (kind === "timer") endMs = now + leftPaused * 1000;
            else swStartMs = now;
            paused = false;
        } else {
            if (kind === "timer") leftPaused = left;
            else swAccum = elapsed;
            paused = true;
        }
        nowMs = now;
        Theme.play("tick");
    }
    function stop() { kind = ""; open = false; paused = false; }
    function finish() {
        last = total;
        Store.set("timerLast", total);
        stop();
        doneAtMs = Date.now();
        nowMs = doneAtMs;
        done = true;
        ringing = true;
        ringer.running = true;
        ringLimit.restart();
        doneTimer.restart();
        finished();
    }
    function dismiss() { ringing = false; ringer.running = false; done = false; }
    function repeat() { dismiss(); start(last); }

    Process {
        id: ringer
        command: Deps.has("pw-play") ? ["pw-play", "--volume", String(0.6 * Config.v.sounds.volume), Paths.asset("sounds/ring.wav")]
                                     : ["paplay", Paths.asset("sounds/ring.wav")]
        onExited: if (t.ringing) ringGap.restart()
    }
    Timer { id: ringGap; interval: 350; onTriggered: if (t.ringing) ringer.running = true }
    Timer { id: ringLimit; interval: 90000; onTriggered: { t.ringing = false; ringer.running = false; } }
    Timer { id: doneTimer; interval: 600000; onTriggered: t.dismiss() }
    Timer {
        interval: 1000; repeat: true
        running: t.done
        onTriggered: t.nowMs = Date.now()
    }
}
