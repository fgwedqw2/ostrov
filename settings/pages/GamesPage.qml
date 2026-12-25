import QtQuick
import qs.core
import qs.services
import qs.settings

SPage {
    id: pg
    title: I18n.tr("settings.pages.games")
    readonly property bool dotaOn: Config.v.modules.games && Config.v.games.dota

    SSection {
        SSwitchRow { key: "modules.games"; label: I18n.tr("settings.games.on"); desc: I18n.tr("settings.games.onDesc") }
    }

    SSection {
        title: "Dota 2"
        enabled: Config.v.modules.games
        opacity: enabled ? 1 : 0.45
        footer: I18n.tr("settings.games.footer")
        SSwitchRow { key: "games.dota"; label: "Dota 2"; desc: I18n.tr("settings.games.dotaDesc") }
        SRow {
            enabled: pg.dotaOn
            label: I18n.tr("settings.games.status")
            desc: {
                if (!Deps.has("python3")) return I18n.tr("settings.games.noPython");
                if (!pg.dotaOn) return I18n.tr("off");
                let s = Dota.installs < 0 ? I18n.tr("settings.games.checking")
                      : Dota.installs === 0 ? I18n.tr("settings.games.notFound")
                      : I18n.tr("settings.games.installed", { n: Dota.installs });
                if (Dota.listening) s += "  ·  " + I18n.tr("settings.games.listening", { port: Config.v.games.port });
                if (Dota.live) s += "  ·  " + I18n.tr("settings.games.live");
                return s;
            }
            Text {
                readonly property bool good: pg.dotaOn && Dota.installs > 0 && Dota.listening
                text: good ? "\ue184" : "\ue4e0"
                color: good ? Theme.green : Theme.orange
                font.family: Theme.icons; font.pixelSize: 20
            }
        }
        SRow {
            enabled: pg.dotaOn
            label: I18n.tr("settings.games.file")
            desc: I18n.tr("settings.games.fileDesc")
            Row {
                spacing: 8
                SButton { label: I18n.tr("settings.games.reinstall"); onClicked: Dota.reinstall() }
                SButton { label: I18n.tr("settings.games.remove"); kind: "danger"; onClicked: Dota.removeFiles() }
            }
        }
        SRow {
            enabled: pg.dotaOn
            label: I18n.tr("settings.games.port")
            desc: I18n.tr("settings.games.portDesc")
            STextField {
                width: 100
                mono: true
                text: String(Config.v.games.port)
                validator: t => /^\d+$/.test(t) && +t >= 1024 && +t <= 65535
                onAccepted: t => { if (valid && +t !== Config.v.games.port) Config.set("games.port", +t); }
            }
        }
    }
}
