// A row with a switch bound to a config key; the whole row is clickable.
import QtQuick
import qs.core

SRow {
    id: r
    property string key
    readonly property bool value: !!Config.get(key)
    MouseArea {
        parent: r
        anchors.fill: parent
        z: -1
        cursorShape: Qt.PointingHandCursor
        enabled: r.enabled
        onClicked: Config.set(r.key, !r.value)
    }
    SSwitch { checked: r.value; enabled: r.enabled; onToggled: v => Config.set(r.key, v) }
}
