import QtQuick
import qs.core
import qs.services
import qs.settings

SPage {
    title: I18n.tr("settings.pages.island")

    SSection {
        title: I18n.tr("settings.island.mouse")
        footer: I18n.tr("settings.island.mouseFooter")
        SSwitchRow { key: "behavior.hoverExpand"; label: I18n.tr("settings.island.hover"); desc: I18n.tr("settings.island.hoverDesc") }
        SSwitchRow { key: "behavior.scrollVolume"; label: I18n.tr("settings.island.scroll") }
        SSwitchRow { key: "behavior.middleClickPlayPause"; label: I18n.tr("settings.island.middle") }
    }

    SSection {
        title: I18n.tr("settings.island.show")
        SSwitchRow { key: "behavior.peekOnTrackChange"; label: I18n.tr("settings.island.peek"); desc: I18n.tr("settings.island.peekDesc") }
        SSwitchRow { key: "modules.volumeOsd"; label: I18n.tr("settings.island.volume"); desc: I18n.tr("settings.island.volumeDesc") }
        SSwitchRow { key: "modules.keyboard"; label: I18n.tr("settings.island.keyboard"); desc: I18n.tr("settings.island.keyboardDesc") }
        SSwitchRow { key: "modules.mic"; label: I18n.tr("settings.island.mic"); desc: I18n.tr("settings.island.micDesc") }
    }
}
