import QtQuick
import qs.core
import qs.services
import qs.settings

SPage {
    title: I18n.tr("settings.pages.music")

    SSection {
        SSwitchRow { key: "modules.music"; label: I18n.tr("settings.music.music"); desc: I18n.tr("settings.music.musicDesc") }
        SSwitchRow { key: "effects.musicGlow"; enabled: Config.v.modules.music; label: I18n.tr("settings.music.glow"); desc: I18n.tr("settings.music.glowDesc") }
    }

    SSection {
        title: I18n.tr("settings.music.lyrics")
        footer: I18n.tr("settings.music.lyricsFooter")
        SSwitchRow { key: "modules.lyrics"; enabled: Config.v.modules.music; label: I18n.tr("settings.music.lyricsOn"); desc: I18n.tr("settings.music.lyricsDesc") }
        SSwitchRow { key: "modules.desktopLyrics"; enabled: Config.v.modules.music && Config.v.modules.lyrics; label: I18n.tr("settings.music.desktop"); desc: I18n.tr("settings.music.desktopDesc") }
    }

    SSection {
        title: I18n.tr("settings.music.bars")
        SRow {
            label: Deps.has("cava") ? I18n.tr("settings.music.cavaYes") : I18n.tr("settings.music.cavaNo")
            desc: Deps.has("cava") ? I18n.tr("settings.music.cavaYesDesc") : I18n.tr("settings.music.cavaNoDesc")
            Text {
                text: Deps.has("cava") ? "\ue184" : "\ue4e0"
                color: Deps.has("cava") ? Theme.green : Theme.orange
                font.family: Theme.icons; font.pixelSize: 20
            }
        }
    }
}
