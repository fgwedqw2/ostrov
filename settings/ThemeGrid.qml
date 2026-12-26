// Theme cards (Aa + accent dot) for every built-in theme; a click picks it.
// Used by the appearance page and the first-run window.
import QtQuick
import qs.core

Item {
    id: grid
    width: parent.width
    height: flow.height + 2 * Ui.pad
    Flow {
        id: flow
        x: Ui.pad; y: Ui.pad
        width: parent.width - 2 * Ui.pad
        spacing: 10
        Repeater {
            model: Theme.themeNames
            delegate: Item {
                id: card
                required property string modelData
                readonly property var pal: Theme.paletteOf(modelData)
                readonly property bool ok: pal !== null
                readonly property bool current: Config.v.appearance.theme === modelData
                width: 104; height: 86
                opacity: ok ? 1 : 0.4
                Rectangle {
                    width: parent.width; height: 58; radius: 12
                    color: card.pal?.bg ?? "#222"
                    border.width: card.current ? 2 : 1
                    border.color: card.current ? Ui.accent : Ui.line
                    Text {
                        x: 12; anchors.verticalCenter: parent.verticalCenter
                        text: "Aa"
                        color: card.pal?.text ?? "#fff"
                        font.family: Theme.display; font.pixelSize: 20; font.weight: Font.DemiBold
                    }
                    Rectangle {
                        anchors.right: parent.right; anchors.rightMargin: 12
                        anchors.verticalCenter: parent.verticalCenter
                        width: 16; height: 16; radius: 8
                        color: card.pal?.accent ?? "#888"
                    }
                    Text {
                        visible: card.modelData === "auto"
                        anchors.right: parent.right; anchors.rightMargin: 7; y: 5
                        text: "\ue6a2"
                        color: card.pal?.text ?? "#fff"
                        font.family: Theme.icons; font.pixelSize: 10
                        opacity: 0.7
                    }
                }
                Text {
                    y: 64; width: parent.width
                    horizontalAlignment: Text.AlignHCenter
                    text: I18n.tr("themes." + card.modelData)
                    color: card.current ? Theme.text : Theme.dim
                    font.family: Theme.font; font.pixelSize: 12; font.weight: card.current ? Font.DemiBold : Font.Medium
                    elide: Text.ElideRight
                }
                MouseArea {
                    anchors.fill: parent
                    enabled: card.ok
                    cursorShape: Qt.PointingHandCursor
                    onClicked: Config.set("appearance.theme", card.modelData)
                }
            }
        }
    }
}
