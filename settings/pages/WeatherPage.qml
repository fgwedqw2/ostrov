import QtQuick
import qs.core
import qs.services
import qs.settings

SPage {
    id: pg
    title: I18n.tr("settings.pages.weather")
    readonly property var cfg: Config.v.weather
    property var results: []
    property string status: ""              // "", "searching", "none"

    function find(q) {
        q = q.trim();
        if (!q) return;
        status = "searching";
        results = [];
        Weather.search(q, r => { pg.results = r; pg.status = r.length ? "" : "none"; });
    }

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
            Column {
                width: parent.width
                spacing: 10
                Row {
                    spacing: 8
                    STextField {
                        id: q
                        width: 300
                        placeholder: I18n.tr("settings.weather.searchHint")
                        onAccepted: t => pg.find(t)
                    }
                    SButton { label: I18n.tr("settings.weather.find"); icon: "\ue30c"; busy: pg.status === "searching"; enabled: q.text.trim() !== ""; onClicked: pg.find(q.text) }
                }
                Text {
                    visible: pg.status === "none"
                    text: I18n.tr("settings.weather.notFound")
                    color: Theme.orange
                    font.family: Theme.font; font.pixelSize: 13
                }
                Column {
                    width: parent.width
                    visible: pg.results.length > 0
                    Repeater {
                        model: pg.results
                        delegate: Item {
                            required property var modelData
                            width: parent.width; height: 44
                            Rectangle { anchors.fill: parent; radius: 9; color: rma.containsMouse ? Ui.hover : "transparent" }
                            Column {
                                x: 10; anchors.verticalCenter: parent.verticalCenter
                                Text {
                                    text: modelData.name
                                    color: Theme.text
                                    font.family: Theme.font; font.pixelSize: 14; font.weight: Font.Medium
                                }
                                Text {
                                    text: [modelData.region, modelData.country].filter(x => x).join(", ")
                                    color: Theme.dim
                                    font.family: Theme.font; font.pixelSize: 12
                                }
                            }
                            Text {
                                anchors.right: parent.right; anchors.rightMargin: 10
                                anchors.verticalCenter: parent.verticalCenter
                                text: modelData.lat.toFixed(2) + ", " + modelData.lon.toFixed(2)
                                color: Theme.faint
                                font.family: Theme.font; font.pixelSize: 12
                                font.features: { "tnum": 1 }
                            }
                            MouseArea {
                                id: rma
                                anchors.fill: parent
                                hoverEnabled: true
                                cursorShape: Qt.PointingHandCursor
                                onClicked: { Weather.setPlace(modelData); pg.results = []; q.text = ""; }
                            }
                        }
                    }
                }
            }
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
