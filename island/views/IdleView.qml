// Idle: the clock, and the weather next to it.
import QtQuick
import Quickshell
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "idle"
    readonly property real wantW: Weather.ok ? row.implicitWidth + 30 : 112
    width: wantW; height: 30

    SystemClock { id: clock; precision: SystemClock.Minutes }
    Row {
        id: row
        anchors.centerIn: parent
        spacing: 8
        Text {
            anchors.verticalCenter: parent.verticalCenter
            text: Qt.formatTime(clock.date, "HH:mm")
            color: Theme.text
            font.family: Theme.font; font.pixelSize: 14; font.weight: Font.DemiBold
            font.features: { "tnum": 1 }
        }
        Rectangle {
            visible: Weather.ok
            anchors.verticalCenter: parent.verticalCenter
            width: 3; height: 3; radius: 1.5
            color: Theme.faint
        }
        Text {
            visible: Weather.ok
            anchors.verticalCenter: parent.verticalCenter
            text: Weather.now ? Weather.icon(Weather.now.code, Weather.now.day) : ""
            color: Weather.now ? Weather.color(Weather.now.code, Weather.now.day) : Theme.text
            font.family: Theme.icons; font.pixelSize: 14
        }
        Text {
            visible: Weather.ok
            anchors.verticalCenter: parent.verticalCenter
            leftPadding: -3
            text: Weather.now ? Weather.deg(Weather.now.temp) : ""
            color: Theme.alpha(Theme.text, 0.85)
            font.family: Theme.font; font.pixelSize: 14; font.weight: Font.DemiBold
            font.features: { "tnum": 1 }
        }
    }
}
