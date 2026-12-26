// The island: a capsule at the top of the screen that morphs between pages.
// Which page is shown (mode) is decided here from the services' state, most
// urgent first; each page lives in views/.
import QtQuick
import Quickshell
import Quickshell.Io
import Quickshell.Wayland
import qs.core
import qs.services
import qs.widgets
import qs.effects
import "views"

PanelWindow {
    id: win

    required property var cc                  // the Control Center window

    screen: Hypr.screen
    anchors.top: true
    implicitWidth: 620
    implicitHeight: 240
    color: "transparent"
    exclusionMode: ExclusionMode.Ignore
    WlrLayershell.namespace: "ostrov"
    // above bars; under fullscreen apps (and faded out there)
    WlrLayershell.layer: Hypr.fullscreen ? WlrLayer.Top : WlrLayer.Overlay
    WlrLayershell.keyboardFocus: WlrKeyboardFocus.None
    mask: Region {
        item: win.mode === "hidden" ? noInput : pill
        Region { item: bubble.shown ? bubble : noInput }
    }
    Item { id: noInput; width: 0; height: 0 }

    readonly property Item pillItem: pill     // for the glow / garland layer
    readonly property var hover: hov
    readonly property real top: Config.v.appearance.offsetY

    // ------------------------------------------------------------------ state
    property bool pinned: false
    property bool hoverOpen: false
    property bool hoverBlocked: false         // collapsed by a click while hovered: wait for leave
    property bool osd: false
    property bool peek: false
    property bool kbOsd: false
    property bool wxShow: false
    Timer { id: peekTimer; interval: 3400; onTriggered: win.peek = false }
    Timer { id: osdTimer; interval: 1400; onTriggered: win.osd = false }
    Timer { id: kbTimer; interval: 1200; onTriggered: win.kbOsd = false }
    Timer { id: wxTimer; interval: 7000; onTriggered: win.wxShow = false }
    Timer { id: notifTimer; interval: Notifs.timeoutMs; onTriggered: Notifs.close() }

    readonly property string mode: Hypr.fullscreen || Hypr.gameMode ? "hidden"
        : Timers.done ? "timerdone"
        : (pinned || hoverOpen) && Music.hasMusic ? "player"
        : Timers.open && Timers.kind !== "" ? "timer"
        : Notifs.current ? "notif"
        : osd ? "osd"
        : Dota.result ? "dotaend"
        : Cs2.result ? "cs2end"
        : Pops.active ? "pop"
        : Dota.live ? "dota"
        : Cs2.live ? "cs2"
        : Weather.ok && (wxShow || (hoverOpen && !Music.hasMusic)) ? "weather"
        : peek && Music.hasMusic ? "peek"
        : Music.hasMusic ? "compact"
        : "idle"

    onModeChanged: {
        if (mode !== "player") hoverOpen = hoverOpen && hov.hovered;
        if (mode === "dotaend") {
            Dota.showResult();
            Theme.play(Dota.result?.win ? "chime" : "pop");
            if (Dota.result?.win && Config.v.effects.confetti && !Theme.eco) confettiDelay.restart();
        }
        if (mode === "cs2end") {
            Cs2.showResult();
            Theme.play(Cs2.result?.win ? "chime" : "pop");
            if (Cs2.result?.win && Config.v.effects.confetti && !Theme.eco) confettiDelay.restart();
        }
        if (mode === "pop") Theme.play("chime", 0.28);
        if (mode === "idle" || mode === "compact") Weather.maybeMorning();
        if (mode !== "hidden") Notifs.releaseHeld();
        else { Dota.pauseResult(); Cs2.pauseResult(); }
    }
    // what the services should keep fresh while it is on screen
    Binding { target: Music; property: "barsWanted"; value: win.mode === "compact" || win.mode === "peek" || win.mode === "player" }
    Binding { target: Music; property: "positionWanted"; value: win.mode === "player" }
    Binding { target: Dota; property: "ticking"; value: win.mode === "dota" }
    Binding { target: Cs2; property: "ticking"; value: win.mode === "cs2" }

    Connections {
        target: Music
        function onTrackChanged() {
            if (!App.ready || !Config.v.behavior.peekOnTrackChange || win.mode === "player") return;
            win.peek = true;
            peekTimer.restart();
        }
        function onGone() { win.pinned = false; }
    }
    Connections {
        target: Audio
        function onChanged() {
            if (!Config.v.modules.volumeOsd || win.cc.open) return;
            win.osd = true;
            osdTimer.restart();
        }
    }
    Connections {
        target: Hypr
        function onLayoutSwitched() {
            if (!Config.v.modules.keyboard || !App.ready || win.cc.open) return;
            win.kbOsd = true;
            kbTimer.restart();
        }
    }
    Connections {
        target: Weather
        function onMorning() { win.wxShow = true; wxTimer.restart(); }
    }
    Connections {
        target: Timers
        function onFinished() { win.pinned = false; win.hoverOpen = false; }
    }
    Connections {
        target: Notifs
        function onArrived() { if (!hov.hovered) notifTimer.restart(); }
    }

    // ------------------------------------------------------------------ size
    readonly property real targetW: {
        switch (mode) {
        case "player": return 424;
        case "timer": return 316;
        case "timerdone": return 384;
        case "peek": return 380;
        case "notif": return 412;
        case "osd": return 300;
        case "dota": return dotaView.wantW;
        case "dotaend": return 404;
        case "cs2": return cs2View.wantW;
        case "cs2end": return 404;
        case "pop": return popView.wantW;
        case "compact": return compactView.wantW;
        case "weather": return 404;
        case "hidden": return Music.hasMusic ? compactView.wantW : idleView.wantW;
        default: return idleView.wantW;
        }
    }
    readonly property real targetH: {
        switch (mode) {
        case "player": return Lyrics.hasLyrics ? 212 : 188;
        case "timer": return 66;
        case "timerdone": return 128;
        case "peek": return 58;
        case "notif": return 78;
        case "osd": return 34;
        case "dotaend": return 132;
        case "cs2end": return 132;
        case "pop": return 50;
        case "weather": return 160;
        default: return 30;
        }
    }
    readonly property bool bigPage: mode === "player" || mode === "timerdone" || mode === "dotaend" || mode === "cs2end" || mode === "weather"

    // ------------------------------------------------------------------ input
    function collapse() { pinned = false; hoverOpen = false; hoverBlocked = hov.hovered; }
    function clickPill(button) {
        if (button === Qt.RightButton) { cc.open = !cc.open; return; }
        if (button === Qt.MiddleButton) { if (Config.v.behavior.middleClickPlayPause) Music.toggle(); return; }
        switch (mode) {
        case "notif": Notifs.activate(); return;
        case "dotaend": Dota.result = null; return;
        case "cs2end": Cs2.result = null; return;
        case "weather": wxShow = false; collapse(); return;
        case "pop": Pops.dismiss(); return;
        case "timerdone": return;
        case "timer": Timers.open = false; return;
        case "player": collapse(); return;
        }
        if (!Music.hasMusic) { cc.open = !cc.open; return; }
        pinned = true;
        peek = false;
    }
    Timer {
        id: hoverIn; interval: 280
        onTriggered: if (hov.hovered && Config.v.behavior.hoverExpand && !win.hoverBlocked
                         && ["notif", "timer", "timerdone", "dotaend", "cs2end", "pop"].indexOf(win.mode) < 0) win.hoverOpen = true
    }
    Timer {
        id: hoverOut; interval: 420
        onTriggered: if (!hov.hovered) win.hoverOpen = false
    }

    // ------------------------------------------------------------------ IPC: quickshell ipc -p <dir> call ostrov <fn>
    IpcHandler {
        target: "ostrov"
        function toggle(): void {
            if (win.mode === "player") { win.pinned = false; win.hoverOpen = false; }
            else if (Music.hasMusic) win.pinned = true;
        }
        function expand(): void { if (Music.hasMusic) win.pinned = true; }
        function collapse(): void { win.pinned = false; win.hoverOpen = false; }
        // only the state: a game mode script calls this back, so the command must not run again here
        function gameMode(on: bool): void { Hypr.gameToggle = on; if (on) { win.pinned = false; win.hoverOpen = false; } }
        function controlCenter(): void { win.cc.open = !win.cc.open; }
        function controlPage(name: string): void { win.cc.open = true; win.cc.page = name; }
        function timer(minutes: real): void { Timers.start(minutes * 60); }
        function stopwatch(): void { Timers.startStopwatch(); }
        function stopTimer(): void { Timers.stop(); Timers.dismiss(); }
        function showTimer(): void { if (Timers.kind !== "") { win.pinned = false; win.hoverOpen = false; Timers.open = true; } }
        function lyricShift(seconds: real): void { Lyrics.shift(seconds); }
        function lyricNext(): void { Lyrics.next(); }
        function lyricReset(): void { Lyrics.reset(); }
        function weather(): void { if (Weather.ok) { win.wxShow = true; wxTimer.restart(); } else Weather.refresh(); }
        function peek(): void { if (Music.hasMusic) { win.peek = true; peekTimer.restart(); } }
        function dnd(): void { Notifs.toggleDnd(); }
        function settings(page: string): void { App.openSettings(page); }
        function welcome(): void { App.openWelcome(); }
        function set(key: string, json: string): void {
            try { Config.set(key, JSON.parse(json)); } catch (e) { Config.set(key, json); }
        }
    }

    // ================================================================= second activity
    // A small round bubble next to the capsule while a timer runs (like iOS with two
    // live activities), the keyboard layout for a second after a switch, and an
    // orange dot while an app uses the microphone.
    Item {
        id: bubble
        readonly property bool shown: Timers.kind !== "" && win.mode !== "hidden" && win.mode !== "timer" && win.mode !== "timerdone"
        x: pill.x + pill.width + 7
        y: win.top
        width: 30; height: 30
        opacity: shown ? 1 : 0
        scale: shown ? (bubHov.hovered ? 1.08 : 1) : 0.3
        Behavior on opacity { NumberAnimation { duration: 200; easing.type: Easing.OutCubic } }
        Behavior on scale { SpringAnimation { spring: 4; damping: 0.3; epsilon: 0.002 } }
        visible: opacity > 0.01

        HoverHandler { id: bubHov }
        Rectangle { anchors.fill: parent; radius: 15; color: Theme.alpha(Theme.bg, Math.max(Theme.opacity, 0.45)) }
        Glass { visible: Theme.glass; anchors.fill: parent; radius: 15; rim: 0.85; glow: 0.12; tracker: bubHov }
        Ring {
            anchors.centerIn: parent
            width: 22; height: 22; thickness: 2.5
            progress: Timers.frac
            color: Timers.paused ? Theme.faint : Timers.color
        }
        Text {
            anchors.centerIn: parent
            text: Timers.kind === "stopwatch" ? "\ue492" : "\ue2b8"
            color: Timers.paused ? Theme.faint : Timers.color
            font.family: Theme.icons; font.pixelSize: 10
        }
        MouseArea {
            anchors.fill: parent
            cursorShape: Qt.PointingHandCursor
            acceptedButtons: Qt.LeftButton | Qt.RightButton
            onClicked: mouse => {
                if (mouse.button === Qt.RightButton) { Timers.pause(); return; }
                win.pinned = false; win.hoverOpen = false; Timers.open = true;
                Theme.play("tick");
            }
        }
    }
    Item {
        id: kbBubble
        readonly property bool shown: win.kbOsd && win.mode !== "hidden"
        x: (bubble.shown ? bubble.x + bubble.width : pill.x + pill.width) + 7
        y: win.top
        width: 30; height: 30
        opacity: shown ? 1 : 0
        scale: shown ? 1 : 0.3
        Behavior on opacity { NumberAnimation { duration: 200; easing.type: Easing.OutCubic } }
        Behavior on scale { SpringAnimation { spring: 4.5; damping: 0.28; epsilon: 0.002 } }
        Behavior on x { SpringAnimation { spring: 3.4; damping: 0.3; epsilon: 0.3 } }
        visible: opacity > 0.01

        Rectangle { anchors.fill: parent; radius: 15; color: Theme.alpha(Theme.bg, Math.max(Theme.opacity, 0.45)) }
        Glass { visible: Theme.glass; anchors.fill: parent; radius: 15; rim: 0.85; glow: 0.12 }
        Item {
            anchors.fill: parent
            clip: true
            Text {
                id: kbText
                anchors.centerIn: parent
                text: Hypr.layoutCode
                color: Theme.text
                font.family: Theme.font; font.pixelSize: 11; font.weight: Font.Bold
                font.letterSpacing: 0.3
                transform: Translate { id: kbRoll }
            }
        }
        Connections {
            target: Hypr
            function onLayoutCodeChanged() { if (kbBubble.shown) kbRollAnim.restart(); }
        }
        ParallelAnimation {
            id: kbRollAnim
            NumberAnimation { target: kbRoll; property: "y"; from: 10; to: 0; duration: 340; easing.type: Easing.OutBack; easing.overshoot: 1.3 }
            NumberAnimation { target: kbText; property: "opacity"; from: 0; to: 1; duration: 200; easing.type: Easing.OutCubic }
        }
    }
    Rectangle {
        id: micDot
        readonly property bool shown: Audio.micInUse && win.mode !== "hidden"
        x: (kbBubble.shown ? kbBubble.x + kbBubble.width : bubble.shown ? bubble.x + bubble.width : pill.x + pill.width) + 7
        y: win.top + 15 - height / 2
        width: 8; height: 8; radius: 4
        color: Theme.orange
        opacity: shown ? 1 : 0
        scale: shown ? 1 : 0.2
        Behavior on opacity { NumberAnimation { duration: 220 } }
        Behavior on scale { SpringAnimation { spring: 4; damping: 0.3; epsilon: 0.002 } }
        Behavior on x { SpringAnimation { spring: 3.4; damping: 0.3; epsilon: 0.3 } }
        Rectangle {
            anchors.centerIn: parent
            width: 16; height: 16; radius: 8
            color: Theme.alpha(Theme.orange, 0.28)
            z: -1
        }
    }

    // ================================================================= the capsule
    Item {
        id: pill
        anchors.horizontalCenter: parent.horizontalCenter
        y: win.top
        width: win.targetW
        height: win.targetH
        readonly property real targetRadius: win.targetH <= 40 ? win.targetH / 2 : (win.bigPage ? 36 : 28)
        property real radius: targetRadius

        // one spring for the whole shape: a little overshoot, settles fast
        Behavior on width { SpringAnimation { spring: 3.4; damping: 0.29; epsilon: 0.3; mass: 1.0 } }
        Behavior on height { SpringAnimation { spring: 3.4; damping: 0.29; epsilon: 0.3; mass: 1.0 } }
        Behavior on radius { SpringAnimation { spring: 3.4; damping: 0.35; epsilon: 0.2 } }

        transformOrigin: Item.Top
        scale: bg.pressed ? 0.97 : hov.hovered && (win.mode === "compact" || win.mode === "idle") ? 1.045 : 1
        Behavior on scale { SpringAnimation { spring: 5; damping: 0.32; epsilon: 0.002 } }

        opacity: win.mode === "hidden" ? 0 : 1
        Behavior on opacity { NumberAnimation { duration: 220; easing.type: Easing.OutCubic } }

        HoverHandler {
            id: hov
            onHoveredChanged: {
                if (hovered) { hoverOut.stop(); hoverIn.restart(); notifTimer.stop(); }
                else {
                    hoverIn.stop(); hoverOut.restart(); win.hoverBlocked = false;
                    if (Notifs.current) notifTimer.restart();
                }
            }
        }

        Rectangle {
            id: shape
            clip: true
            anchors.fill: parent
            radius: pill.radius
            readonly property bool solid: ["player", "notif", "peek", "dotaend", "cs2end", "weather"].indexOf(win.mode) >= 0
            color: Theme.alpha(Theme.bg, solid ? Math.max(Theme.opacity, 0.5) : Theme.opacity)
            Behavior on color { ColorAnimation { duration: 260 } }

            // soft colour wash from the cover, on the music pages
            Rectangle {
                anchors.fill: parent
                radius: pill.radius
                opacity: win.mode === "player" || win.mode === "peek" ? 1 : 0
                Behavior on opacity { NumberAnimation { duration: 400; easing.type: Easing.OutCubic } }
                gradient: Gradient {
                    orientation: Gradient.Horizontal
                    GradientStop { position: 0.0; color: Theme.alpha(Music.accent, 0.30) }
                    GradientStop { position: 0.55; color: Theme.alpha(Music.accent, 0.06) }
                    GradientStop { position: 1.0; color: "transparent" }
                }
            }
            // green / red / tinted wash behind results and pops
            Rectangle {
                id: toneWash
                anchors.fill: parent
                radius: pill.radius
                opacity: win.mode === "dotaend" || win.mode === "cs2end" || win.mode === "pop" ? 1 : 0
                Behavior on opacity { NumberAnimation { duration: 400; easing.type: Easing.OutCubic } }
                readonly property color tone: win.mode === "pop" ? popView.tone : win.mode === "cs2end" ? cs2Result.tone : resultView.tone
                gradient: Gradient {
                    orientation: Gradient.Horizontal
                    GradientStop { position: 0.0; color: Theme.alpha(toneWash.tone, 0.26) }
                    GradientStop { position: 0.6; color: Theme.alpha(toneWash.tone, 0.05) }
                    GradientStop { position: 1.0; color: "transparent" }
                }
            }

            MouseArea {
                id: bg
                anchors.fill: parent
                acceptedButtons: Qt.LeftButton | Qt.RightButton | Qt.MiddleButton
                cursorShape: Qt.PointingHandCursor
                onClicked: mouse => win.clickPill(mouse.button)
                onWheel: wheel => { if (Config.v.behavior.scrollVolume) Audio.nudge(wheel.angleDelta.y > 0); }
            }

            IdleView { id: idleView; island: win; anchors.horizontalCenter: parent.horizontalCenter }
            WeatherCard { island: win; anchors.horizontalCenter: parent.horizontalCenter }
            CompactView { id: compactView; island: win; anchors.horizontalCenter: parent.horizontalCenter }
            PeekView { island: win; anchors.horizontalCenter: parent.horizontalCenter }
            PlayerView { island: win; anchors.horizontalCenter: parent.horizontalCenter }
            VolumeView { island: win; anchors.horizontalCenter: parent.horizontalCenter }
            DotaLiveView { id: dotaView; island: win; anchors.horizontalCenter: parent.horizontalCenter }
            Cs2LiveView { id: cs2View; island: win; anchors.horizontalCenter: parent.horizontalCenter }
            PopView { id: popView; island: win; anchors.horizontalCenter: parent.horizontalCenter }
            DotaResultView { id: resultView; island: win; anchors.horizontalCenter: parent.horizontalCenter }
            Cs2ResultView { id: cs2Result; island: win; anchors.horizontalCenter: parent.horizontalCenter }
            TimerView { island: win; anchors.horizontalCenter: parent.horizontalCenter }
            TimerDoneView { island: win; anchors.horizontalCenter: parent.horizontalCenter }
            NotifView { island: win; anchors.horizontalCenter: parent.horizontalCenter }
        }

        // liquid-glass edge
        Glass {
            visible: Theme.glass
            anchors.fill: parent
            radius: pill.radius
            rim: 0.85; glow: 0.12; sheen: 0.04
            tracker: hov
        }
    }

    Confetti { id: confetti; anchors.fill: parent }
    Timer { id: confettiDelay; interval: 380; onTriggered: confetti.burst(win.width / 2, win.top + 132 * 0.45) }
}
