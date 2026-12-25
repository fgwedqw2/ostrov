import QtQuick
import Quickshell
import qs.core
import qs.services
import qs.settings

SPage {
    title: I18n.tr("settings.pages.general")

    SSection {
        title: I18n.tr("settings.general.language")
        SSegRow {
            key: "language"
            label: I18n.tr("settings.general.languageLabel")
            options: [
                { value: "auto", label: I18n.tr("settings.general.langAuto") },
                { value: "ru", label: "Русский" },
                { value: "en", label: "English" }
            ]
        }
    }

    SSection {
        title: I18n.tr("settings.general.screen")
        SSegRow {
            key: "appearance.monitor"
            label: I18n.tr("settings.general.monitor")
            desc: I18n.tr("settings.general.monitorDesc")
            options: [
                { value: "focused", label: I18n.tr("settings.general.monFocused") },
                { value: "primary", label: I18n.tr("settings.general.monFirst") }
            ].concat(Quickshell.screens.map(s => ({ value: s.name, label: s.name })))
        }
        SSliderRow {
            key: "appearance.offsetY"
            label: I18n.tr("settings.general.offset")
            desc: I18n.tr("settings.general.offsetDesc")
            from: 0; to: 40; suffix: " px"
        }
    }

    SSection {
        title: I18n.tr("settings.general.hide")
        SSwitchRow {
            key: "behavior.hideOnFullscreen"
            label: I18n.tr("settings.general.hideFullscreen")
            desc: I18n.tr("settings.general.hideFullscreenDesc")
        }
        SSwitchRow {
            key: "behavior.hideInGameMode"
            label: I18n.tr("settings.general.hideGame")
            desc: I18n.tr("settings.general.hideGameDesc")
        }
        SRow {
            stacked: true
            label: I18n.tr("settings.general.gameCommand")
            desc: I18n.tr("settings.general.gameCommandDesc")
            STextField {
                id: cmd
                width: parent.width
                mono: true
                placeholder: "hyde-shell gamemode"
                text: Config.v.gameMode.command
                onEdited: t => cmdSave.restart()
                onAccepted: t => Config.set("gameMode.command", t.trim())
                Timer { id: cmdSave; interval: 800; onTriggered: Config.set("gameMode.command", cmd.text.trim()) }
            }
        }
    }
}
