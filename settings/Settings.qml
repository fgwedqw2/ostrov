// Ostrov settings: a normal window (floating, by Ostrov's own Hyprland rule).
// Every change is live and saved to ~/.config/ostrov/config.json at once.
// Open: right click on the island -> gear, or `ostrov settings [page]`.
import QtQuick
import Quickshell
import qs.core
import qs.services

FloatingWindow {
    id: win
    title: "Ostrov · " + I18n.tr("settings.title")
    implicitWidth: 920
    implicitHeight: 660
    minimumSize: Qt.size(760, 520)
    color: Ui.bg

    readonly property var pages: [
        { id: "general", icon: "\ue270" },
        { id: "appearance", icon: "\ue6c8" },
        { id: "island", icon: "\ue7c8" },
        { id: "music", icon: "\ue340" },
        { id: "notifications", icon: "\ue0ce" },
        { id: "weather", icon: "\ue540" },
        { id: "timer", icon: "\ue492" },
        { id: "screen", icon: "\ue472" },
        { id: "effects", icon: "\ue6a2" },
        { id: "games", icon: "\ue26e" },
        { id: "about", icon: "\ue2ce" }
    ]
    readonly property string page: pages.some(p => p.id === App.settingsPage) ? App.settingsPage : "general"

    // ------------------------------------------------------------------ sidebar
    Rectangle {
        id: side
        width: 232; height: parent.height
        color: Ui.side
        Rectangle { anchors.right: parent.right; width: 1; height: parent.height; color: Ui.line }

        Row {
            x: 22; y: 22
            spacing: 12
            // the logo: a tiny island
            Rectangle {
                anchors.verticalCenter: parent.verticalCenter
                width: 40; height: 16; radius: 8
                color: "#000000"
                border.width: 1; border.color: Theme.alpha(Theme.text, 0.18)
                Rectangle { x: 28; anchors.verticalCenter: parent.verticalCenter; width: 6; height: 6; radius: 3; color: Theme.a8 }
            }
            Column {
                anchors.verticalCenter: parent.verticalCenter
                Text {
                    text: "Ostrov"
                    color: Theme.text
                    font.family: Theme.display; font.pixelSize: 17; font.weight: Font.DemiBold
                }
                Text {
                    text: App.version
                    color: Theme.faint
                    font.family: Theme.font; font.pixelSize: 11
                }
            }
        }

        Column {
            x: 12; y: 82
            width: parent.width - 24
            spacing: 2
            Repeater {
                model: win.pages
                delegate: Item {
                    id: item
                    required property var modelData
                    readonly property bool current: win.page === modelData.id
                    width: parent.width; height: 36
                    Rectangle {
                        anchors.fill: parent; radius: 9
                        color: item.current ? Theme.alpha(Ui.accent, 0.22) : ma.containsMouse ? Ui.hover : "transparent"
                    }
                    Row {
                        x: 12; anchors.verticalCenter: parent.verticalCenter
                        spacing: 12
                        Text {
                            anchors.verticalCenter: parent.verticalCenter
                            width: 18
                            horizontalAlignment: Text.AlignHCenter
                            text: modelData.icon
                            color: item.current ? Theme.a9 : Theme.dim
                            font.family: Theme.icons; font.pixelSize: 16
                        }
                        Text {
                            anchors.verticalCenter: parent.verticalCenter
                            text: I18n.tr("settings.pages." + modelData.id)
                            color: item.current ? Theme.text : Theme.alpha(Theme.text, 0.82)
                            font.family: Theme.font; font.pixelSize: 14; font.weight: item.current ? Font.DemiBold : Font.Medium
                        }
                    }
                    MouseArea {
                        id: ma
                        anchors.fill: parent
                        hoverEnabled: true
                        cursorShape: Qt.PointingHandCursor
                        onClicked: App.settingsPage = item.modelData.id
                    }
                }
            }
        }
    }

    // ------------------------------------------------------------------ page
    Loader {
        id: pageLoader
        x: side.width; width: parent.width - side.width; height: parent.height
        source: Qt.resolvedUrl("pages/" + win.page.charAt(0).toUpperCase() + win.page.slice(1) + "Page.qml")
        opacity: status === Loader.Ready ? 1 : 0
        onSourceChanged: fade.restart()
        NumberAnimation { id: fade; target: pageLoader; property: "opacity"; from: 0; to: 1; duration: 160; easing.type: Easing.OutCubic }
    }
}
