// Compact: cover · title (gliding when long) · bars.
import QtQuick
import Quickshell.Widgets
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "compact"
    readonly property real wantW: Math.min(340, Math.max(200, scroll.implicitWidth + 112))
    width: wantW; height: 30

    ClippingRectangle {
        x: 5; anchors.verticalCenter: parent.verticalCenter
        width: 21; height: 21; radius: 6
        color: Theme.a1
        Image { anchors.fill: parent; source: Music.art; fillMode: Image.PreserveAspectCrop; asynchronous: true; sourceSize: Qt.size(64, 64) }
    }
    Item {
        id: tclip
        x: 34
        width: parent.width - 34 - 52
        height: parent.height
        clip: true
        readonly property real overflow: Math.max(0, scroll.implicitWidth - width)
        // at rest: one line, cut with "…"
        Text {
            id: still
            anchors.verticalCenter: parent.verticalCenter
            visible: !marquee.running
            width: tclip.width
            text: Music.title
            color: Music.playing ? Theme.text : Theme.dim
            font.family: Theme.font; font.pixelSize: 13
            font.weight: Font.DemiBold; font.letterSpacing: -0.1
            elide: Text.ElideRight
        }
        // while playing: the whole title, gliding (a separate line, never elided)
        Text {
            id: scroll
            anchors.verticalCenter: parent.verticalCenter
            visible: marquee.running
            text: Music.title
            color: still.color
            font: still.font
        }
        SequentialAnimation {
            id: marquee
            running: tclip.overflow > 4 && Music.playing && v.shown && !Theme.eco
            loops: Animation.Infinite
            onRunningChanged: scroll.x = 0
            PauseAnimation { duration: 2400 }
            NumberAnimation { target: scroll; property: "x"; to: -tclip.overflow; duration: tclip.overflow * 30; easing.type: Easing.InOutSine }
            PauseAnimation { duration: 1800 }
            NumberAnimation { target: scroll; property: "x"; to: 0; duration: tclip.overflow * 30; easing.type: Easing.InOutSine }
        }
    }
    Bars {
        anchors.right: parent.right; anchors.rightMargin: 13
        anchors.verticalCenter: parent.verticalCenter
        count: 5; maxHeight: 15; minHeight: 3; barWidth: 3
        levels: Music.levels
        active: Music.playing
        color: Music.playing ? Music.accent : Theme.faint
    }
}
