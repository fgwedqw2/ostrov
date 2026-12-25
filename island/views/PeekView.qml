// Peek: a new track for a few seconds.
import QtQuick
import Quickshell.Widgets
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "peek"
    width: 380; height: 58

    ClippingRectangle {
        x: 9; anchors.verticalCenter: parent.verticalCenter
        width: 40; height: 40; radius: 11
        color: Theme.a1
        Image { anchors.fill: parent; source: Music.art; fillMode: Image.PreserveAspectCrop; asynchronous: true; sourceSize: Qt.size(128, 128) }
    }
    Column {
        x: 60; anchors.verticalCenter: parent.verticalCenter
        width: parent.width - 60 - 62
        spacing: 1
        Text {
            width: parent.width
            text: Music.title
            color: Theme.text
            font.family: Theme.display; font.pixelSize: 15; font.weight: Font.DemiBold; font.letterSpacing: -0.1
            elide: Text.ElideRight
        }
        Text {
            width: parent.width
            text: Music.artist || Music.source
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 13
            elide: Text.ElideRight
        }
    }
    Bars {
        anchors.right: parent.right; anchors.rightMargin: 20
        anchors.verticalCenter: parent.verticalCenter
        count: 6; maxHeight: 22; minHeight: 3; barWidth: 3.5
        levels: Music.levels
        active: Music.playing
        color: Music.playing ? Music.accent : Theme.faint
    }
}
