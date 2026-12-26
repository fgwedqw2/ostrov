import QtQuick
import qs.core
import qs.services
import qs.settings

SPage {
    id: pg
    title: I18n.tr("settings.pages.games")

    component GameSection: SSection {
        id: sec
        required property string game
        required property string name
        required property string about
        readonly property bool on: game === "dota" ? Gsi.dotaOn : Gsi.cs2On
        readonly property bool live: game === "dota" ? Dota.live : Cs2.live
        // where the file is, whether we listen, a match on (inside: an inline component can't see pg)
        readonly property string statusText: {
            if (!Deps.has("python3")) return I18n.tr("settings.games.noPython");
            if (!on) return I18n.tr("off");
            const n = Gsi.installs[game] ?? -1;
            let s = n < 0 ? I18n.tr("settings.games.checking")
                  : n === 0 ? I18n.tr("settings.games.notFound_" + game)
                  : I18n.tr("settings.games.installed_" + game, { n: n });
            if (Gsi.listening) s += "  ·  " + I18n.tr("settings.games.listening", { port: Config.v.games.port });
            if (live) s += "  ·  " + I18n.tr("settings.games.live");
            return s;
        }
        title: name
        enabled: Config.v.modules.games
        opacity: enabled ? 1 : 0.45
        SSwitchRow { key: "games." + sec.game; label: sec.name; desc: sec.about }
        SRow {
            enabled: sec.on
            label: I18n.tr("settings.games.status")
            desc: sec.statusText
            Text {
                readonly property bool good: sec.on && (Gsi.installs[sec.game] ?? 0) > 0 && Gsi.listening
                text: good ? "\ue184" : "\ue4e0"
                color: good ? Theme.green : Theme.orange
                font.family: Theme.icons; font.pixelSize: 20
            }
        }
        SRow {
            enabled: sec.on
            label: I18n.tr("settings.games.file")
            desc: I18n.tr("settings.games.fileDesc_" + sec.game)
            Row {
                spacing: 8
                SButton { label: I18n.tr("settings.games.reinstall"); onClicked: Gsi.reinstall() }
                SButton { label: I18n.tr("settings.games.remove"); kind: "danger"; onClicked: Gsi.removeFiles(sec.game) }
            }
        }
    }

    SSection {
        SSwitchRow { key: "modules.games"; label: I18n.tr("settings.games.on"); desc: I18n.tr("settings.games.onDesc") }
    }
    GameSection { game: "dota"; name: "Dota 2"; about: I18n.tr("settings.games.dotaDesc") }
    GameSection { game: "cs2"; name: "Counter-Strike 2"; about: I18n.tr("settings.games.cs2Desc") }
    SSection {
        title: I18n.tr("settings.games.connection")
        enabled: Config.v.modules.games
        opacity: enabled ? 1 : 0.45
        footer: I18n.tr("settings.games.footer")
        SRow {
            enabled: Gsi.dotaOn || Gsi.cs2On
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
