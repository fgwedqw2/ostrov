// Dota 2 match result: hero, win / loss, K/D/A, last hits, GPM, XPM, today's record.
import QtQuick
import Quickshell.Widgets
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "dotaend"
    inDelay: 90
    width: 404; height: 132
    property var r: null
    Connections {
        target: Dota
        function onResultChanged() { if (Dota.result) v.r = Dota.result; }
    }
    readonly property color tone: r?.win ? Theme.green : Theme.red

    ClippingRectangle {
        id: hero
        x: 16; y: 16
        width: 56; height: 56; radius: 14
        color: Theme.a1
        Image { anchors.fill: parent; source: Dota.heroSrc(v.r); fillMode: Image.PreserveAspectCrop; asynchronous: true; sourceSize: Qt.size(256, 144) }
    }
    Column {
        x: 84; anchors.verticalCenter: hero.verticalCenter
        Text {
            text: I18n.tr("dota.match", { t: Dota.clock(v.r?.dur ?? 0) })
            color: Theme.faint
            font.family: Theme.font; font.pixelSize: 12; font.weight: Font.Medium
            font.features: { "tnum": 1 }
        }
        Text {
            text: I18n.tr(v.r?.win ? "dota.win" : "dota.loss")
            color: v.tone
            font.family: Theme.display; font.pixelSize: 21; font.weight: Font.DemiBold
            font.letterSpacing: -0.3
        }
        Text {
            text: (v.r?.name ?? "") + ((v.r?.lvl ?? 0) > 0 ? "  ·  " + I18n.tr("dota.level", { n: v.r.lvl }) : "")
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 13
        }
    }
    Column {
        anchors.right: parent.right; anchors.rightMargin: 18
        anchors.verticalCenter: hero.verticalCenter
        spacing: 1
        Text {
            anchors.right: parent.right
            text: (v.r?.k ?? 0) + " / " + (v.r?.d ?? 0) + " / " + (v.r?.a ?? 0)
            color: Theme.text
            font.family: Theme.display; font.pixelSize: 22; font.weight: Font.DemiBold
            font.features: { "tnum": 1 }
            font.letterSpacing: -0.3
        }
        Text {
            anchors.right: parent.right
            text: I18n.tr("dota.kda")
            color: Theme.faint
            font.family: Theme.font; font.pixelSize: 11; font.weight: Font.Medium
        }
    }
    Rectangle {
        x: 16; y: 86
        width: parent.width - 32; height: 1
        color: Theme.alpha(Theme.text, 0.09)
    }
    Row {
        x: 16; y: 94
        width: parent.width - 32
        Repeater {
            model: {
                const r = v.r, t = Dota.today;
                return [
                    { label: I18n.tr("dota.lastHits"), value: (r?.lh ?? 0) + " / " + (r?.dn ?? 0), color: Theme.text },
                    { label: "GPM", value: String(r?.gpm ?? 0), color: Theme.text },
                    { label: "XPM", value: String(r?.xpm ?? 0), color: Theme.text },
                    { label: I18n.tr("dota.today"), value: t.wins + " – " + (t.games - t.wins),
                      color: t.games === 0 ? Theme.text : t.wins * 2 > t.games ? Theme.green : t.wins * 2 < t.games ? Theme.red : Theme.text }
                ];
            }
            delegate: Column {
                required property var modelData
                width: (v.width - 32) / 4
                spacing: 1
                Text {
                    text: modelData.label
                    color: Theme.faint
                    font.family: Theme.font; font.pixelSize: 11; font.weight: Font.Medium
                }
                Text {
                    text: modelData.value
                    color: modelData.color
                    font.family: Theme.font; font.pixelSize: 15; font.weight: Font.DemiBold
                    font.features: { "tnum": 1 }
                }
            }
        }
    }
}
