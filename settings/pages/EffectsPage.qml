import QtQuick
import qs.core
import qs.services
import qs.settings

SPage {
    title: I18n.tr("settings.pages.effects")

    SSection {
        title: I18n.tr("settings.effects.holidays")
        footer: Theme.newYear ? I18n.tr("settings.effects.onNow") : ""
        SSegRow {
            key: "effects.seasonal"
            label: I18n.tr("settings.effects.seasonal")
            desc: I18n.tr("settings.effects.seasonalDesc")
            options: [
                { value: "auto", label: I18n.tr("seasonal.auto") },
                { value: "always", label: I18n.tr("seasonal.always") },
                { value: "off", label: I18n.tr("seasonal.off") }
            ]
        }
    }

    SSection {
        title: I18n.tr("settings.effects.anim")
        SSwitchRow { key: "effects.confetti"; label: I18n.tr("settings.effects.confetti"); desc: I18n.tr("settings.effects.confettiDesc") }
        SSwitchRow { key: "effects.eco"; label: I18n.tr("settings.effects.eco"); desc: I18n.tr("settings.effects.ecoDesc") }
    }
}
