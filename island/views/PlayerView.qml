// Player: big cover, title, the current lyric line, progress, controls.
// Over the lyric line: wheel shifts it earlier / later, click tries the next
// matching lyrics, right click resets.
import QtQuick
import Quickshell.Widgets
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "player"
    inDelay: 110
    readonly property bool lyrics: Lyrics.hasLyrics
    width: 424; height: lyrics ? 212 : 188

    ClippingRectangle {
        id: bigCover
        x: 20; y: 20
        width: 64; height: 64; radius: 14
        color: Theme.a1
        Image {
            anchors.fill: parent; source: Music.art
            fillMode: Image.PreserveAspectCrop; asynchronous: true; sourceSize: Qt.size(192, 192)
            opacity: status === Image.Ready ? 1 : 0
            Behavior on opacity { NumberAnimation { duration: 300 } }
        }
    }
    Column {
        x: 98; anchors.verticalCenter: bigCover.verticalCenter
        width: parent.width - 98 - 70
        spacing: 3
        Text {
            width: parent.width
            text: Music.title
            color: Theme.text
            font.family: Theme.display; font.pixelSize: 17; font.weight: Font.DemiBold
            font.letterSpacing: -0.2
            elide: Text.ElideRight
        }
        Text {
            width: parent.width
            text: Music.artist || Music.source || "—"
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 15
            font.letterSpacing: -0.1
            elide: Text.ElideRight
        }
    }
    Bars {
        anchors.right: parent.right; anchors.rightMargin: 22
        anchors.verticalCenter: bigCover.verticalCenter
        count: 6; maxHeight: 22; minHeight: 3; barWidth: 3
        levels: Music.levels
        active: Music.playing
        color: Music.playing ? Music.accent : Theme.faint
    }

    // current lyric line, cross-faded
    Text {
        id: lyricText
        x: 20; y: 94
        width: parent.width - 40
        visible: v.lyrics
        property string target: Lyrics.current
        onTargetChanged: swap.restart()
        Component.onCompleted: text = target
        color: Theme.alpha(Theme.text, 0.9)
        font.family: Theme.font; font.pixelSize: 14; font.weight: Font.Medium
        font.letterSpacing: -0.1
        elide: Text.ElideRight
        transform: Translate { id: lift }
    }
    MouseArea {
        x: 14; y: 88
        width: parent.width - 28; height: 28
        visible: v.lyrics
        acceptedButtons: Qt.LeftButton | Qt.RightButton
        cursorShape: Qt.PointingHandCursor
        onClicked: mouse => { if (mouse.button === Qt.RightButton) Lyrics.reset(); else Lyrics.next(); }
        onWheel: wheel => Lyrics.shift(wheel.angleDelta.y > 0 ? 0.25 : -0.25)
    }
    SequentialAnimation {
        id: swap
        ParallelAnimation {
            NumberAnimation { target: lyricText; property: "opacity"; to: 0; duration: 140; easing.type: Easing.InQuad }
            NumberAnimation { target: lift; property: "y"; to: -4; duration: 140; easing.type: Easing.InQuad }
        }
        ScriptAction { script: { lyricText.text = lyricText.target; lift.y = 5; } }
        ParallelAnimation {
            NumberAnimation { target: lyricText; property: "opacity"; to: 1; duration: 260; easing.type: Easing.OutCubic }
            NumberAnimation { target: lift; property: "y"; to: 0; duration: 320; easing.type: Easing.OutBack; easing.overshoot: 1.4 }
        }
    }

    // progress: elapsed · bar · remaining
    Text {
        x: 20; width: 40
        anchors.verticalCenter: seek.verticalCenter
        text: Music.fmt(seek.frac * Music.length)
        color: Theme.faint
        font.family: Theme.font; font.pixelSize: 11; font.weight: Font.Medium
        font.features: { "tnum": 1 }
    }
    Item {
        id: seek
        x: 66; y: v.lyrics ? 124 : 100
        width: parent.width - 132; height: 20
        property real dragFrac: -1
        readonly property real frac: dragFrac >= 0 ? dragFrac
            : (Music.length > 0 ? Math.min(1, Music.position / Music.length) : 0)
        Rectangle {
            anchors.verticalCenter: parent.verticalCenter
            width: parent.width
            height: seekMa.containsMouse || seek.dragFrac >= 0 ? 9 : 6
            radius: height / 2
            color: Theme.alpha(Theme.text, 0.18)
            Behavior on height { SpringAnimation { spring: 6; damping: 0.4; epsilon: 0.05 } }
            Rectangle {
                height: parent.height; radius: parent.radius
                width: Math.max(height, parent.width * seek.frac)
                color: Theme.alpha(Theme.text, 0.9)
                Behavior on width { enabled: seek.dragFrac < 0; NumberAnimation { duration: 480; easing.type: Easing.Linear } }
            }
        }
        MouseArea {
            id: seekMa
            anchors.fill: parent
            hoverEnabled: true
            cursorShape: Qt.PointingHandCursor
            enabled: Music.player?.canSeek ?? false
            function fracAt(x) { return Math.max(0, Math.min(1, x / width)); }
            onPressed: mouse => seek.dragFrac = fracAt(mouse.x)
            onPositionChanged: mouse => { if (pressed) seek.dragFrac = fracAt(mouse.x); }
            onReleased: {
                Music.seek(seek.dragFrac * Music.length);
                seek.dragFrac = -1;
            }
        }
    }
    Text {
        anchors.right: parent.right; anchors.rightMargin: 20; width: 40
        anchors.verticalCenter: seek.verticalCenter
        horizontalAlignment: Text.AlignRight
        text: "-" + Music.fmt(Music.length - seek.frac * Music.length)
        color: Theme.faint
        font.family: Theme.font; font.pixelSize: 11; font.weight: Font.Medium
        font.features: { "tnum": 1 }
    }

    Row {
        anchors.horizontalCenter: parent.horizontalCenter
        y: v.lyrics ? 152 : 128
        spacing: 30
        IconButton {
            anchors.verticalCenter: parent.verticalCenter
            glyph: "\ue5a4"; size: 25
            enabledLook: Music.player?.canGoPrevious ?? false
            onClicked: Music.previous()
        }
        IconButton {
            anchors.verticalCenter: parent.verticalCenter
            glyph: Music.playing ? "\ue39e" : "\ue3d0"; size: 31
            onClicked: Music.toggle()
        }
        IconButton {
            anchors.verticalCenter: parent.verticalCenter
            glyph: "\ue5a6"; size: 25
            enabledLook: Music.player?.canGoNext ?? false
            onClicked: Music.next()
        }
    }
}
