// Segmented control: options [{ value, label }], one selected.
import QtQuick
import qs.core

Item {
    id: seg
    property var options: []
    property var current
    signal picked(var value)
    readonly property int sel: options.findIndex(o => o.value === current)
    width: row.width + 6; height: 32
    Rectangle { anchors.fill: parent; radius: 10; color: Ui.field }
    Rectangle {
        visible: seg.sel >= 0
        readonly property Item target: seg.sel >= 0 ? rep.itemAt(seg.sel) : null
        x: 3 + (target?.x ?? 0); y: 3
        width: target?.width ?? 0; height: parent.height - 6
        radius: 8
        color: Theme.alpha(Theme.text, 0.16)
        Behavior on x { NumberAnimation { duration: 180; easing.type: Easing.OutCubic } }
        Behavior on width { NumberAnimation { duration: 180; easing.type: Easing.OutCubic } }
    }
    Row {
        id: row
        x: 3; y: 3
        height: parent.height - 6
        Repeater {
            id: rep
            model: seg.options
            delegate: Item {
                required property var modelData
                required property int index
                width: Math.max(44, t.implicitWidth + 24); height: row.height
                Text {
                    id: t
                    anchors.centerIn: parent
                    text: modelData.label
                    color: seg.sel === index ? Theme.text : Theme.dim
                    font.family: Theme.font; font.pixelSize: 13; font.weight: seg.sel === index ? Font.DemiBold : Font.Medium
                }
                MouseArea {
                    anchors.fill: parent
                    cursorShape: Qt.PointingHandCursor
                    onClicked: seg.picked(modelData.value)
                }
            }
        }
    }
}
