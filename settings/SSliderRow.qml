// A row with a slider bound to a config key. factor: shown = stored * factor (0..1 -> %).
import QtQuick
import qs.core

SRow {
    id: r
    property string key
    property real from: 0
    property real to: 100
    property real step: 1
    property real factor: 1
    property string suffix: ""
    property var format: null               // v => text
    readonly property real stored: Number(Config.get(key) ?? 0)
    Row {
        spacing: 12
        Text {
            anchors.verticalCenter: parent.verticalCenter
            width: 58
            horizontalAlignment: Text.AlignRight
            text: r.format ? r.format(s.value) : Math.round(s.value) + r.suffix
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 13; font.weight: Font.Medium
            font.features: { "tnum": 1 }
        }
        SSlider {
            id: s
            anchors.verticalCenter: parent.verticalCenter
            from: r.from; to: r.to; step: r.step
            value: r.stored * r.factor
            onMoved: v => Config.set(r.key, v / r.factor, false)
            onReleased: v => Config.set(r.key, v / r.factor)
        }
    }
}
