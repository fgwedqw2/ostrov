// Small pill: a label with an optional × (remove) or + (add).
import QtQuick
import qs.core

Item {
    id: c
    property string label
    property string mark: ""                // "x" | "+" | ""
    signal clicked()
    width: rowc.width + 22; height: 28
    Rectangle {
        anchors.fill: parent; radius: 14
        color: ma.containsMouse ? Theme.alpha(Theme.text, 0.16) : Ui.field
    }
    Row {
        id: rowc
        anchors.centerIn: parent
        spacing: 6
        Text {
            anchors.verticalCenter: parent.verticalCenter
            text: c.label
            color: Theme.text
            font.family: Theme.font; font.pixelSize: 12; font.weight: Font.Medium
        }
        Text {
            visible: c.mark !== ""
            anchors.verticalCenter: parent.verticalCenter
            text: c.mark === "x" ? "\ue4f6" : "\ue3d4"
            color: Theme.dim
            font.family: Theme.iconsBold; font.pixelSize: 11
        }
    }
    MouseArea {
        id: ma
        anchors.fill: parent
        hoverEnabled: true
        cursorShape: Qt.PointingHandCursor
        onClicked: c.clicked()
    }
}
