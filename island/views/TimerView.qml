// Timer / stopwatch, opened: ring, time, pause and stop.
import QtQuick
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "timer"
    inDelay: 90
    width: 316; height: 66

    Ring {
        id: ring
        x: 14; anchors.verticalCenter: parent.verticalCenter
        width: 40; height: 40; thickness: 3.5
        progress: Timers.frac
        color: Timers.color
    }
    Text {
        anchors.centerIn: ring
        text: Timers.kind === "stopwatch" ? "\ue492" : "\ue2b8"
        color: Timers.color
        font.family: Theme.icons; font.pixelSize: 16
    }
    Column {
        x: 66; anchors.verticalCenter: parent.verticalCenter
        spacing: -1
        Text {
            text: Timers.kind === "stopwatch" ? I18n.tr("timer.stopwatch") : I18n.tr(Timers.paused ? "timer.paused" : "timer.timer")
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 12; font.weight: Font.Medium
        }
        Text {
            text: Timers.text
            color: Timers.paused ? Theme.dim : Timers.color
            font.family: Theme.display; font.pixelSize: 26; font.weight: Font.DemiBold
            font.features: { "tnum": 1 }
            font.letterSpacing: -0.3
        }
    }
    Row {
        anchors.right: parent.right; anchors.rightMargin: 12
        anchors.verticalCenter: parent.verticalCenter
        spacing: 8
        Repeater {
            model: [
                { icon: Timers.paused ? "\ue3d0" : "\ue39e", act: "pause", tint: true },
                { icon: "\ue4f6", act: "stop", tint: false }
            ]
            delegate: Item {
                required property var modelData
                width: 40; height: 40
                scale: bma.pressed ? 0.88 : 1
                Behavior on scale { SpringAnimation { spring: 6; damping: 0.4; epsilon: 0.002 } }
                Rectangle {
                    anchors.fill: parent; radius: 20
                    color: modelData.tint ? Theme.alpha(Timers.color, bma.containsMouse ? 0.38 : 0.28)
                                          : Theme.alpha(Theme.text, bma.containsMouse ? 0.2 : 0.12)
                }
                Text {
                    anchors.centerIn: parent
                    text: modelData.icon
                    color: modelData.tint ? Timers.color : Theme.text
                    font.family: modelData.tint ? Theme.icons : Theme.iconsBold; font.pixelSize: modelData.tint ? 17 : 15
                }
                MouseArea {
                    id: bma
                    anchors.fill: parent
                    hoverEnabled: true
                    cursorShape: Qt.PointingHandCursor
                    onClicked: modelData.act === "pause" ? Timers.pause() : (Timers.stop(), Theme.play("tick"))
                }
            }
        }
    }
}
