// Wide pill button with a glyph and a label (timer card: Repeat / Stop).
import QtQuick
import qs.core

Item {
    id: cb
    property string label
    property string glyph
    property bool primary: false
    property color accent: Theme.orange
    property var tracker: null
    signal clicked()
    height: 44
    scale: cbma.pressed ? 0.95 : 1
    Behavior on scale { SpringAnimation { spring: 6; damping: 0.4; epsilon: 0.002 } }
    Rectangle {
        anchors.fill: parent; radius: 22
        color: cb.primary ? Theme.alpha(cb.accent, cbma.containsMouse ? 1 : 0.9)
                          : Theme.alpha(Theme.text, cbma.containsMouse ? 0.2 : 0.12)
        Behavior on color { ColorAnimation { duration: 140 } }
    }
    Glass { visible: Theme.glass; anchors.fill: parent; radius: 22; rim: cb.primary ? 1 : 0.8; glow: 0.14; sheen: cb.primary ? 0.1 : 0.05; tracker: cb.tracker }
    Row {
        anchors.centerIn: parent
        spacing: 8
        Text {
            anchors.verticalCenter: parent.verticalCenter
            text: cb.glyph
            color: cb.primary ? "#1c1c1e" : Theme.text
            font.family: Theme.iconsBold; font.pixelSize: 15
        }
        Text {
            anchors.verticalCenter: parent.verticalCenter
            text: cb.label
            color: cb.primary ? "#1c1c1e" : Theme.text
            font.family: Theme.font; font.pixelSize: 15; font.weight: Font.DemiBold
        }
    }
    MouseArea {
        id: cbma
        anchors.fill: parent
        hoverEnabled: true
        cursorShape: Qt.PointingHandCursor
        onClicked: cb.clicked()
    }
}
