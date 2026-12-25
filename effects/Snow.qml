// New Year: light snow on the desktop, behind the windows (same layer as the
// desktop lyrics). It only falls while the desktop is actually in view: an
// empty workspace on the island's screen, nothing fullscreen, no game mode. Otherwise it stops
// completely (no redraws). Dec 15 .. Jan 10, or as effects.seasonal says (Theme.newYear).
import QtQuick
import Quickshell
import Quickshell.Wayland
import Quickshell.Hyprland
import qs.core
import qs.services

PanelWindow {
    id: snow

    required property var island

    screen: island.screen
    anchors { top: true; bottom: true; left: true; right: true }
    color: "transparent"
    exclusionMode: ExclusionMode.Ignore
    WlrLayershell.namespace: "ostrov-snow"
    WlrLayershell.layer: WlrLayer.Bottom
    WlrLayershell.keyboardFocus: WlrKeyboardFocus.None
    mask: Region {}

    readonly property int windows: Hypr.windows
    readonly property bool on: Theme.newYear && !Hypr.fullscreen && !Hypr.gameMode && windows === 0
    visible: on || field.opacity > 0.01

    Item {
        id: field
        anchors.fill: parent
        opacity: snow.on ? 1 : 0
        Behavior on opacity { NumberAnimation { duration: 900; easing.type: Easing.InOutQuad } }

        Repeater {
            model: 48
            delegate: Rectangle {
                id: flake
                required property int index
                readonly property real depth: Math.random()          // 0 far .. 1 near
                readonly property real startX: Math.random() * snow.width
                width: 2 + depth * 3.5; height: width; radius: width / 2
                color: "white"
                opacity: 0.28 + depth * 0.5
                x: startX + sway
                property real sway: 0
                y: -10

                NumberAnimation on y {
                    running: field.visible && snow.on
                    loops: Animation.Infinite
                    from: -10 - Math.random() * snow.height   // stagger the first fall
                    to: snow.height + 10
                    duration: 16000 - flake.depth * 8000 + Math.random() * 3000
                }
                SequentialAnimation on sway {
                    running: field.visible && snow.on
                    loops: Animation.Infinite
                    NumberAnimation { to: 14 + flake.depth * 12; duration: 2600 + Math.random() * 1800; easing.type: Easing.InOutSine }
                    NumberAnimation { to: -(14 + flake.depth * 12); duration: 2600 + Math.random() * 1800; easing.type: Easing.InOutSine }
                }
            }
        }
    }
}
