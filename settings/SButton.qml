// Button: normal, primary (accent) or danger.
import QtQuick
import qs.core

Item {
    id: b
    property string label
    property string icon: ""
    property string kind: "normal"
    property bool busy: false
    signal clicked()
    width: rowc.width + 28; height: 32
    opacity: enabled ? 1 : 0.4
    scale: ma.pressed ? 0.96 : 1
    Behavior on scale { NumberAnimation { duration: 100 } }
    Rectangle {
        anchors.fill: parent; radius: 9
        color: b.kind === "primary" ? (ma.containsMouse ? Qt.lighter(Ui.accent, 1.08) : Ui.accent)
             : b.kind === "danger" ? Theme.alpha(Ui.danger, ma.containsMouse ? 0.3 : 0.2)
             : (ma.containsMouse ? Theme.alpha(Theme.text, 0.16) : Ui.field)
    }
    Row {
        id: rowc
        anchors.centerIn: parent
        spacing: 7
        Text {
            visible: b.icon !== ""
            anchors.verticalCenter: parent.verticalCenter
            text: b.icon
            color: lbl.color
            font.family: Theme.icons; font.pixelSize: 14
        }
        Text {
            id: lbl
            anchors.verticalCenter: parent.verticalCenter
            text: b.busy ? "…" : b.label
            color: b.kind === "primary" ? Ui.accentText : b.kind === "danger" ? Ui.danger : Theme.text
            font.family: Theme.font; font.pixelSize: 13; font.weight: Font.DemiBold
        }
    }
    MouseArea {
        id: ma
        anchors.fill: parent
        hoverEnabled: true
        cursorShape: Qt.PointingHandCursor
        onClicked: if (!b.busy) b.clicked()
    }
}
