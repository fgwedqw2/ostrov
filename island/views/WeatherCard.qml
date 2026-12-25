// Weather card: now, feels like, high / low, the next six hours.
import QtQuick
import Quickshell
import qs.core
import qs.services
import qs.widgets
import qs.effects

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "weather"
    inDelay: 110
    width: 404; height: 160
    readonly property var w: Weather.now

    SystemClock { id: clock; precision: SystemClock.Minutes }
    WeatherFx {
        anchors.fill: parent
        z: -1
        radius: 36
        running: v.shown && !Theme.eco
        visible: Config.v.effects.weatherFx
        kind: Weather.fx
    }
    Text {
        x: 20; y: 14
        text: (Config.v.weather.city ? Config.v.weather.city + "  ·  " : "") + I18n.date(clock.date)
        color: Theme.dim
        font.family: Theme.font; font.pixelSize: 12; font.weight: Font.Medium
    }
    Row {
        x: 18; y: 30
        spacing: 10
        Text {
            anchors.verticalCenter: parent.verticalCenter
            text: v.w ? Weather.deg(v.w.temp) : ""
            color: Theme.text
            font.family: Theme.display; font.pixelSize: 42; font.weight: Font.Medium
            font.letterSpacing: -1.2
            font.features: { "tnum": 1 }
        }
        Text {
            anchors.verticalCenter: parent.verticalCenter
            text: v.w ? Weather.icon(v.w.code, v.w.day) : ""
            color: v.w ? Weather.color(v.w.code, v.w.day) : Theme.text
            font.family: Theme.icons; font.pixelSize: 28
        }
    }
    Column {
        anchors.right: parent.right; anchors.rightMargin: 20
        y: 18
        spacing: 2
        Text {
            anchors.right: parent.right
            text: v.w ? Weather.name(v.w.code) : ""
            color: Theme.text
            font.family: Theme.font; font.pixelSize: 15; font.weight: Font.DemiBold
        }
        Text {
            anchors.right: parent.right
            text: v.w ? I18n.tr("weather.feels", { t: Weather.deg(v.w.feels) }) : ""
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 13
            font.features: { "tnum": 1 }
        }
        Text {
            anchors.right: parent.right
            text: v.w ? I18n.tr("weather.hiLo", { hi: Weather.deg(v.w.hi), lo: Weather.deg(v.w.lo) }) : ""
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 13
            font.features: { "tnum": 1 }
        }
    }
    Rectangle {
        x: 18; y: 88
        width: parent.width - 36; height: 1
        color: Theme.alpha(Theme.text, 0.09)
    }
    Row {
        x: 18; y: 96
        width: parent.width - 36
        Repeater {
            model: v.w ? v.w.hours : []
            delegate: Column {
                required property var modelData
                width: (v.width - 36) / 6
                spacing: 3
                Text {
                    anchors.horizontalCenter: parent.horizontalCenter
                    text: modelData.h
                    color: Theme.faint
                    font.family: Theme.font; font.pixelSize: 11; font.weight: Font.Medium
                    font.features: { "tnum": 1 }
                }
                Item {
                    anchors.horizontalCenter: parent.horizontalCenter
                    width: 30; height: 18
                    Text {
                        anchors.centerIn: parent
                        anchors.verticalCenterOffset: modelData.pop >= 30 ? -3 : 0
                        text: Weather.icon(modelData.code, modelData.day)
                        color: Weather.color(modelData.code, modelData.day)
                        font.family: Theme.icons; font.pixelSize: 16
                    }
                    Text {
                        anchors.horizontalCenter: parent.horizontalCenter
                        anchors.bottom: parent.bottom; anchors.bottomMargin: -7
                        visible: modelData.pop >= 30
                        text: modelData.pop + "%"
                        color: Theme.sky
                        font.family: Theme.font; font.pixelSize: 9; font.weight: Font.DemiBold
                    }
                }
                Text {
                    anchors.horizontalCenter: parent.horizontalCenter
                    text: Weather.deg(modelData.temp)
                    color: Theme.text
                    font.family: Theme.font; font.pixelSize: 14; font.weight: Font.DemiBold
                    font.features: { "tnum": 1 }
                }
            }
        }
    }
}
