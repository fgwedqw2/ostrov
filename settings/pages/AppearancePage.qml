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
        ThemeGrid {}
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
