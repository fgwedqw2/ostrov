// Short pop: picture or tinted glyph, title, line, a pinging dot (respawn, Roshan,
// weather alerts, "while you were playing"...).
import QtQuick
import Quickshell.Widgets
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "pop"
    inDelay: 60
    readonly property real wantW: Math.max(268, text.implicitWidth + 54 + 46)
    width: wantW; height: 50
    // keep the last pop while the layer fades out
    property var p: null
    Connections {
        target: Pops
        function onActiveChanged() { if (Pops.active) v.p = Pops.active; }
    }
    readonly property color tone: p?.color ?? Theme.green
    readonly property bool picture: (p?.icon ?? "") === ""

    ClippingRectangle {
        x: 10; anchors.verticalCenter: parent.verticalCenter
        width: 32; height: 32; radius: v.picture ? 10 : 16
        color: v.picture ? Theme.a1 : Theme.alpha(v.tone, 0.24)
        Image {
            anchors.fill: parent
            visible: v.picture
            source: v.picture ? (v.p?.image ?? "") : ""
            fillMode: Image.PreserveAspectCrop
            asynchronous: true
            sourceSize: Qt.size(128, 72)
        }
        Text {
            anchors.centerIn: parent
            visible: !v.picture
            text: v.p?.icon ?? ""
            color: v.tone
            font.family: Theme.icons; font.pixelSize: 17
        }
    }
    Column {
        id: text
        x: 54; anchors.verticalCenter: parent.verticalCenter
        Text {
            text: v.p?.title ?? ""
            color: Theme.text
            font.family: Theme.display; font.pixelSize: 15; font.weight: Font.DemiBold
            font.letterSpacing: -0.1
        }
        Text {
            text: v.p?.sub ?? ""
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 12
            font.features: { "tnum": 1 }
        }
    }
    Item {
        anchors.right: parent.right; anchors.rightMargin: 20
        anchors.verticalCenter: parent.verticalCenter
        width: 10; height: 10
        Rectangle {
            id: ping
            anchors.centerIn: parent
            width: 10; height: width; radius: width / 2
            color: "transparent"
            border.width: 2; border.color: v.tone
            opacity: 0
        }
        Rectangle { anchors.fill: parent; radius: 5; color: v.tone }
        SequentialAnimation {
            running: v.shown && !Theme.eco
            loops: Animation.Infinite
            ParallelAnimation {
                NumberAnimation { target: ping; property: "width"; from: 10; to: 26; duration: 900; easing.type: Easing.OutCubic }
                NumberAnimation { target: ping; property: "opacity"; from: 0.7; to: 0; duration: 900; easing.type: Easing.OutCubic }
            }
            PauseAnimation { duration: 250 }
        }
    }
}
