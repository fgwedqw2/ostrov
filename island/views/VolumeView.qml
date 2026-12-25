// Volume OSD.
import QtQuick
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    required property var island
    shown: island.mode === "osd"
    inDelay: 40
    width: 300; height: 34

    Text {
        x: 15; anchors.verticalCenter: parent.verticalCenter
        text: Audio.glyph
        color: Theme.text
        font.family: Theme.icons; font.pixelSize: 17
    }
    Rectangle {
        x: 46; anchors.verticalCenter: parent.verticalCenter
        width: parent.width - 46 - 56; height: 6; radius: 3
        color: Theme.alpha(Theme.text, 0.16)
        Rectangle {
            height: parent.height; radius: 3
            width: Math.max(height, parent.width * (Audio.muted ? 0 : Math.min(1, Audio.volume)))
            color: Audio.muted ? Theme.faint : Theme.text
            Behavior on width { SpringAnimation { spring: 5; damping: 0.42; epsilon: 0.3 } }
        }
    }
    Text {
        anchors.right: parent.right; anchors.rightMargin: 16
        anchors.verticalCenter: parent.verticalCenter
        text: Audio.muted ? I18n.tr("volume.muted") : Math.round(Audio.volume * 100)
        color: Theme.text
        font.family: Theme.font; font.pixelSize: 13; font.weight: Font.DemiBold
        font.features: { "tnum": 1 }
    }
}
