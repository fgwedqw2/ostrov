// One line in a section: label (+ description) on the left, a control on the right.
import QtQuick
import qs.core

Item {
    id: row
    property string label
    property string desc
    property bool stacked: false            // control goes under the text, full width
    default property alias control: slot.data
    width: parent ? parent.width : 400
    height: stacked ? texts.height + slot.height + 34 : Math.max(54, texts.height + 26)
    opacity: enabled ? 1 : 0.42

    Rectangle {
        visible: !row.Positioner.isFirstItem
        x: Ui.pad; width: parent.width - Ui.pad; height: 1
        color: Ui.line
    }
    Column {
        id: texts
        x: Ui.pad
        y: row.stacked ? 14 : (row.height - height) / 2
        width: row.stacked ? row.width - 2 * Ui.pad : row.width - 3 * Ui.pad - slot.width
        spacing: 2
        Text {
            width: parent.width
            text: row.label
            color: Theme.text
            font.family: Theme.font; font.pixelSize: 14; font.weight: Font.Medium
            wrapMode: Text.Wrap
        }
        Text {
            width: parent.width
            visible: row.desc !== ""
            text: row.desc
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 12
            wrapMode: Text.Wrap
            lineHeight: 1.1
        }
    }
    Item {
        id: slot
        x: row.stacked ? Ui.pad : row.width - Ui.pad - width
        y: row.stacked ? texts.y + texts.height + 10 : (row.height - height) / 2
        width: row.stacked ? row.width - 2 * Ui.pad : childrenRect.width
        height: childrenRect.height
    }
}
