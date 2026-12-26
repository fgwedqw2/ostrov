import QtQuick
import qs.core
import qs.services
import qs.settings

SPage {
    id: pg
    title: I18n.tr("settings.pages.weather")
    readonly property var cfg: Config.v.weather

    SSection {
        footer: I18n.tr("settings.weather.footer")
        SSwitchRow { key: "modules.weather"; label: I18n.tr("settings.weather.on"); desc: I18n.tr("settings.weather.onDesc") }
    }

    SSection {
        title: I18n.tr("settings.weather.place")
        enabled: Config.v.modules.weather
        opacity: enabled ? 1 : 0.45
        SRow {
            label: pg.cfg.city || I18n.tr("settings.weather.noCity")
            desc: pg.cfg.lat !== null ? pg.cfg.lat.toFixed(2) + ", " + pg.cfg.lon.toFixed(2)
                  + (Weather.ok ? "  ·  " + Weather.deg(Weather.now.temp) + ", " + Weather.name(Weather.now.code).toLowerCase() : "")
                  : I18n.tr("settings.weather.noCityDesc")
            Text {
                text: "\ue316"
                color: pg.cfg.lat !== null ? Theme.a8 : Theme.faint
                font.family: Theme.icons; font.pixelSize: 20
            }
        }
        SRow {
            stacked: true
            label: I18n.tr("settings.weather.search")
            CitySearch {}
        }
    }

    SSection {
        title: I18n.tr("settings.weather.show")
        enabled: Config.v.modules.weather
        opacity: enabled ? 1 : 0.45
        SSegRow {
            key: "weather.units"
            label: I18n.tr("settings.weather.units")
            options: [{ value: "metric", label: "°C · " + I18n.tr("settings.weather.kmh") }, { value: "imperial", label: "°F · mph" }]
        }
        SSwitchRow { key: "weather.morningCard"; label: I18n.tr("settings.weather.morning"); desc: I18n.tr("settings.weather.morningDesc") }
        SSwitchRow { key: "weather.rainAlerts"; label: I18n.tr("settings.weather.rain"); desc: I18n.tr("settings.weather.rainDesc") }
        SSwitchRow { key: "effects.weatherFx"; label: I18n.tr("settings.weather.fx"); desc: I18n.tr("settings.weather.fxDesc") }
        SRow {
            label: I18n.tr("settings.weather.showNow")
            SButton { label: I18n.tr("settings.weather.showBtn"); enabled: Weather.ok; onClicked: Weather.morning() }
        }
    }
}
