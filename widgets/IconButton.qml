// Round glyph button: soft highlight on hover, springy press.
import QtQuick
import qs.core

Item {
    id: btn

    property string glyph: ""
    property real size: 20
    property color color: Theme.text
    property bool enabledLook: true
    signal clicked()

    implicitWidth: size + 20
    implicitHeight: size + 20
    opacity: enabledLook ? 1 : 0.35

    Rectangle {
        anchors.centerIn: parent
        width: parent.width
        height: width
        radius: width / 2
        color: Theme.alpha(Theme.text, ma.pressed ? 0.16 : ma.containsMouse ? 0.09 : 0)
        Behavior on color { ColorAnimation { duration: 140 } }
    }

    Text {
        id: label
        anchors.centerIn: parent
        text: btn.glyph
        color: btn.color
        font.family: Theme.icons
        font.pixelSize: btn.size
        scale: ma.pressed ? 0.82 : 1
        Behavior on scale { SpringAnimation { spring: 6; damping: 0.38; epsilon: 0.005 } }
    }

    MouseArea {
        id: ma
        anchors.fill: parent
        hoverEnabled: true
        cursorShape: Qt.PointingHandCursor
        onClicked: if (btn.enabledLook) btn.clicked()
    }
}
