import QtQuick
import qs.core
import qs.services
import qs.settings

SPage {
    title: I18n.tr("settings.pages.timer")

    SSection {
        footer: I18n.tr("settings.timer.footer")
        SSwitchRow { key: "modules.timer"; label: I18n.tr("settings.timer.on"); desc: I18n.tr("settings.timer.onDesc") }
    }

    SSection {
        title: I18n.tr("settings.timer.sounds")
        SSwitchRow {
            key: "sounds.enabled"
            label: I18n.tr("settings.timer.soundsOn")
            desc: Deps.has("pw-play") || Deps.has("paplay") ? I18n.tr("settings.timer.soundsDesc") : I18n.tr("settings.timer.noPlayer")
        }
        SSliderRow {
            key: "sounds.volume"
            enabled: Config.v.sounds.enabled
            label: I18n.tr("settings.timer.volume")
            from: 0; to: 100; step: 5; factor: 100; suffix: "%"
        }
        SRow {
            enabled: Config.v.sounds.enabled
            label: I18n.tr("settings.timer.test")
            Row {
                spacing: 8
                Repeater {
                    model: ["chime", "pop", "tick", "ring"]
                    SButton { required property string modelData; label: I18n.tr("settings.timer.snd." + modelData); onClicked: Theme.play(modelData) }
                }
            }
        }
    }
}
