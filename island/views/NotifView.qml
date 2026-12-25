// Notification: avatar (round) or app icon (rounded square), app · now, title, text.
import QtQuick
import Quickshell.Widgets
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "notif"
    inDelay: 90
    width: 412; height: 78
    // keep the last one while the layer fades out
    property var n: null
    Connections {
        target: Notifs
        function onCurrentChanged() { if (Notifs.current) v.n = Notifs.current; }
    }

    ClippingRectangle {
        id: pic
        x: 14; anchors.verticalCenter: parent.verticalCenter
        width: 46; height: 46
        // a square picture (an avatar) goes round, like iOS; app icons stay rounded squares
        readonly property bool avatar: (v.n?.image ?? "") !== "" && img.status === Image.Ready
            && img.implicitHeight > 0 && Math.abs(img.implicitWidth / img.implicitHeight - 1) < 0.25
        radius: avatar ? 23 : 13
        color: Theme.alpha(Theme.a3, 0.55)
        Image {
            id: img
            anchors.fill: parent
            source: v.n?.image || v.n?.icon || ""
            fillMode: Image.PreserveAspectCrop
            asynchronous: true
            sourceSize: Qt.size(96, 96)
            visible: status === Image.Ready
        }
        Text {
            anchors.centerIn: parent
            visible: img.status !== Image.Ready
            text: "\ue0ce"
            color: Theme.text
            font.family: Theme.icons; font.pixelSize: 21
        }
    }
    // small app icon on the avatar's corner
    Rectangle {
        visible: pic.avatar && badge.status === Image.Ready
        x: pic.x + pic.width - 15; y: pic.y + pic.height - 15
        width: 20; height: 20; radius: 6
        color: Theme.bg
        Image {
            id: badge
            anchors.centerIn: parent
            width: 16; height: 16
            source: pic.avatar ? (v.n?.icon ?? "") : ""
            sourceSize: Qt.size(32, 32)
            asynchronous: true
        }
    }
    Column {
        x: 72; anchors.verticalCenter: parent.verticalCenter
        width: parent.width - 72 - 20
        spacing: 1
        Text {
            width: parent.width
            text: (v.n?.app ?? "") + "  ·  " + I18n.tr("now")
            color: Theme.faint
            font.family: Theme.font; font.pixelSize: 11
            elide: Text.ElideRight
        }
        Text {
            width: parent.width
            text: v.n?.summary ?? ""
            color: Theme.text
            font.family: Theme.font; font.pixelSize: 15; font.weight: Font.DemiBold
            elide: Text.ElideRight
        }
        Text {
            width: parent.width
            visible: text !== ""
            text: v.n?.body ?? ""
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 13
            elide: Text.ElideRight
        }
    }
}
