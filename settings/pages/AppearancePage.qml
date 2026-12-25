import QtQuick
import Quickshell
import qs.core
import qs.services
import qs.settings

SPage {
    id: pg
    title: I18n.tr("settings.pages.appearance")

    // live preview: the island over a busy background, so opacity shows
    Rectangle {
        width: parent.width; height: 132
        radius: Ui.radius
        clip: true
        gradient: Gradient {
            orientation: Gradient.Horizontal
            GradientStop { position: 0; color: "#3a2f6b" }
            GradientStop { position: 0.5; color: "#b4567a" }
            GradientStop { position: 1; color: "#e8a35c" }
        }
        Repeater {
            model: 9
            Rectangle {
                required property int index
                x: index * 90 - 20; y: (index % 3) * 40 - 10
                width: 70; height: 70; radius: 35
                color: Qt.rgba(1, 1, 1, 0.12)
            }
        }
        SystemClock { id: clock; precision: SystemClock.Minutes }
        Row {
            anchors.centerIn: parent
            spacing: 14
            // compact island
            Rectangle {
                anchors.verticalCenter: parent.verticalCenter
                width: 200; height: 30; radius: 15
                color: Theme.alpha(Theme.bg, Theme.opacity)
                border.width: Theme.glass ? 1 : 0
                border.color: Theme.alpha("#ffffff", 0.16)
                Rectangle { x: 5; anchors.verticalCenter: parent.verticalCenter; width: 21; height: 21; radius: 6; color: Theme.a3 }
                Text {
                    x: 34; anchors.verticalCenter: parent.verticalCenter
                    text: I18n.tr("settings.appearance.sampleTrack")
                    color: Theme.text
                    font.family: Theme.font; font.pixelSize: 13; font.weight: Font.DemiBold
                }
                Row {
                    anchors.right: parent.right; anchors.rightMargin: 13
                    anchors.verticalCenter: parent.verticalCenter
                    spacing: 2
                    Repeater {
                        model: [9, 14, 7, 12, 5]
                        Rectangle { required property int modelData; anchors.verticalCenter: parent.verticalCenter; width: 3; height: modelData; radius: 1.5; color: Theme.a8 }
                    }
                }
            }
            // idle island
            Rectangle {
                anchors.verticalCenter: parent.verticalCenter
                width: 112; height: 30; radius: 15
                color: Theme.alpha(Theme.bg, Theme.opacity)
                border.width: Theme.glass ? 1 : 0
                border.color: Theme.alpha("#ffffff", 0.16)
                Text {
                    anchors.centerIn: parent
                    text: Qt.formatTime(clock.date, "HH:mm")
                    color: Theme.text
                    font.family: Theme.font; font.pixelSize: 14; font.weight: Font.DemiBold
                    font.features: { "tnum": 1 }
                }
            }
        }
    }

    SSection {
        title: I18n.tr("settings.appearance.theme")
        footer: Config.v.appearance.theme === "auto" ? I18n.tr("settings.appearance.autoNow", { name: I18n.tr("themes." + Theme.source) }) : ""
        Item {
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
    }

    SSection {
        visible: Config.v.appearance.theme === "custom"
        title: I18n.tr("settings.appearance.custom")
        SColorRow { key: "appearance.customColors.bg"; label: I18n.tr("settings.appearance.colorBg") }
        SColorRow { key: "appearance.customColors.text"; label: I18n.tr("settings.appearance.colorText") }
        SColorRow { key: "appearance.customColors.accent"; label: I18n.tr("settings.appearance.colorAccent") }
    }

    SSection {
        title: I18n.tr("settings.appearance.capsule")
        SSliderRow {
            key: "appearance.opacity"
            label: I18n.tr("settings.appearance.opacity")
            desc: I18n.tr("settings.appearance.opacityDesc")
            from: 20; to: 100; suffix: "%"
        }
        SSwitchRow {
            key: "appearance.glass"
            label: I18n.tr("settings.appearance.glass")
            desc: I18n.tr("settings.appearance.glassDesc")
        }
        SSwitchRow {
            key: "appearance.accentFromCover"
            label: I18n.tr("settings.appearance.cover")
            desc: I18n.tr("settings.appearance.coverDesc")
        }
    }
}
