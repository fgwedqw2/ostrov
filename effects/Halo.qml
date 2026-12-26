// A layer just under the island (no blur on it): a soft glow in the cover colour
// that breathes with the bass while music plays, and a New Year garland of tiny
// bulbs hanging under the capsule. Same size and place as the island window,
// so it can follow the capsule's shape exactly. Never takes input.
import QtQuick
import QtQuick.Effects
import QtQuick.Shapes
import Quickshell
import Quickshell.Wayland
import qs.core
import qs.services

PanelWindow {
    id: halo

    required property var island
    readonly property Item pill: island.pillItem

    screen: island.screen
    anchors.top: true
    implicitWidth: 620
    implicitHeight: 240
    color: "transparent"
    exclusionMode: ExclusionMode.Ignore
    WlrLayershell.namespace: "ostrov-halo"
    WlrLayershell.layer: WlrLayer.Top
    WlrLayershell.keyboardFocus: WlrKeyboardFocus.None
    mask: Region {}
    visible: !Hypr.fullscreen && !Hypr.gameMode && !Theme.eco

    readonly property bool glowOn: Config.v.effects.musicGlow && Music.playing && Music.hasMusic
        && (island.mode === "compact" || island.mode === "peek" || island.mode === "player")
    // low bars from cava (0..1), smoothed a little
    property real bass: 0
    readonly property real bassIn: {
        const l = Music.levels;
        if (!glowOn || !l || !l.length) return 0;
        let s = 0;
        const n = Math.min(2, l.length);
        for (let i = 0; i < n; i++) s += l[i];
        return s / n;
    }
    // sampled 15x a second, and only redrawn when the change is visible: every frame
    // of this layer costs CPU on the NVIDIA driver, so it stays cheap
    Timer {
        interval: 66; repeat: true
        running: halo.glowOn && halo.visible
        onTriggered: {
            const next = halo.bass * 0.5 + halo.bassIn * 0.5;
            if (Math.abs(next - halo.bass) > 0.04) halo.bass = next;
        }
    }

    readonly property bool garlandOn: Theme.newYear
        && (island.mode === "idle" || island.mode === "compact" || island.mode === "dota" || island.mode === "cs2")
    property real phase: 0
    Timer {
        interval: 200; repeat: true
        running: halo.garlandOn && halo.visible
        onTriggered: halo.phase += 0.2
    }

    // while the capsule is small, nothing spills past the bar onto the windows (they start at y 49)
    Item {
        id: stage
        width: 620
        height: halo.pill && halo.pill.height > 40 ? 240 : 48
        clip: true

    // ---------------------------------------------------------------- music glow
    Item {
        anchors.fill: parent
        opacity: halo.glowOn ? 1 : 0
        Behavior on opacity { NumberAnimation { duration: 320; easing.type: Easing.OutCubic } }
        visible: opacity > 0.01
        RectangularShadow {
            x: halo.pill.x; y: halo.pill.y
            width: halo.pill.width; height: halo.pill.height
            radius: halo.pill.radius
            transformOrigin: Item.Top
            scale: halo.pill.scale
            blur: 24 + halo.bass * 18
            spread: 2 + halo.bass * 3
            color: Theme.alpha(Music.accent, 0.95)
            opacity: 0.62 + halo.bass * 0.38
        }
    }

    // ---------------------------------------------------------------- New Year garland
    Item {
        id: garland
        x: halo.pill.x + 14
        y: halo.pill.y + halo.pill.height - 2
        width: Math.max(0, halo.pill.width - 28)
        height: 14
        opacity: halo.garlandOn ? 1 : 0
        Behavior on opacity { NumberAnimation { duration: 400; easing.type: Easing.OutCubic } }
        visible: opacity > 0.01

        readonly property int count: Math.max(5, Math.round(width / 34))
        readonly property real sag: 5
        function sagAt(t) { return sag * Math.sin(Math.PI * t); }

        // the wire
        Shape {
            anchors.fill: parent
            preferredRendererType: Shape.CurveRenderer
            ShapePath {
                strokeColor: Theme.alpha(Theme.text, 0.22)
                strokeWidth: 1
                fillColor: "transparent"
                startX: 0; startY: 0
                PathQuad { x: garland.width; y: 0; controlX: garland.width / 2; controlY: garland.sag * 2 }
            }
        }
        Repeater {
            model: garland.count
            delegate: Item {
                id: bulb
                required property int index
                readonly property real t: (index + 0.5) / garland.count
                readonly property color tint: ["#ff453a", "#ffd60a", "#30d158", "#64d2ff", "#ff6ac1"][index % 5]
                x: t * garland.width - width / 2
                y: garland.sagAt(t) - 1
                width: 5; height: 7
                RectangularShadow {
                    anchors.fill: parent
                    radius: 2.5
                    blur: 7
                    spread: 1
                    color: bulb.tint
                    opacity: lamp.opacity * 0.9
                }
                Rectangle {
                    id: lamp
                    anchors.fill: parent
                    radius: 2.5
                    color: bulb.tint
                    opacity: 0.4 + 0.55 * (0.5 + 0.5 * Math.sin(halo.phase * (1.6 + (bulb.index % 3) * 0.35) + bulb.index * 1.7))
                    // slow twinkle, each bulb on its own beat
                }
            }
        }
    }
    }
}
