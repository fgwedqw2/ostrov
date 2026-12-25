import QtQuick
import qs.core
import qs.services
import qs.settings

SPage {
    title: I18n.tr("settings.pages.screen")
    readonly property var cfg: Config.v.screen

    SSection {
        visible: !Display.available
        SRow {
            label: I18n.tr("settings.screen.need")
            desc: I18n.tr("settings.screen.needDesc")
            Text { text: "\ue4e0"; color: Theme.orange; font.family: Theme.icons; font.pixelSize: 20 }
        }
    }

    SSection {
        visible: Display.available
        title: I18n.tr("settings.screen.night")
        SSwitchRow { key: "screen.nightLight"; label: I18n.tr("settings.screen.nightOn"); desc: I18n.tr("settings.screen.nightDesc") }
        SSliderRow {
            key: "screen.warmth"
            label: I18n.tr("settings.screen.warmth")
            desc: I18n.tr("settings.screen.warmthDesc")
            from: 2500; to: 5500; step: 100; suffix: " K"
        }
    }

    SSection {
        visible: Display.available
        title: I18n.tr("settings.screen.brightness")
        footer: I18n.tr("settings.screen.brightnessFooter")
        SSliderRow {
            key: "screen.brightness"
            label: I18n.tr("settings.screen.level")
            from: 30; to: 100; factor: 100; suffix: "%"
        }
    }
}
