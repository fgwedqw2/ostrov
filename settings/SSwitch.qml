// iOS-style switch.
import QtQuick
import qs.core

Item {
    id: sw
    property bool checked: false
    signal toggled(bool value)
    width: 46; height: 28
    opacity: enabled ? 1 : 0.4
    Rectangle {
        anchors.fill: parent; radius: 14
        color: sw.checked ? Ui.accent : Theme.alpha(Theme.text, 0.16)
        Behavior on color { ColorAnimation { duration: 150 } }
    }
    Rectangle {
        y: 3; width: 22; height: 22; radius: 11
        x: sw.checked ? sw.width - width - 3 : 3
        color: "#ffffff"
        Behavior on x { NumberAnimation { duration: 170; easing.type: Easing.OutCubic } }
    }
    MouseArea {
        anchors.fill: parent
        cursorShape: Qt.PointingHandCursor
        onClicked: sw.toggled(!sw.checked)
    }
}
