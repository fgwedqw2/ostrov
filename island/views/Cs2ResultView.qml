// Counter-Strike 2 match result: map, win / loss, score, K/D/A, MVPs, points, today's record.
import QtQuick
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "cs2end"
    inDelay: 90
    width: 404; height: 132
    property var r: null
    Connections {
        target: Cs2
        function onResultChanged() { if (Cs2.result) v.r = Cs2.result; }
    }
    readonly property bool teams: r !== null && r.win !== null && r.win !== undefined
    readonly property color tone: !teams || r.draw ? Theme.alpha(Theme.text, 0.6) : r.win ? Theme.green : Theme.red

    Rectangle {
        id: badge
        x: 16; y: 16
        width: 56; height: 56; radius: 14
        color: Theme.alpha(Cs2.teamColor(v.r?.team), 0.2)
        Text {
            anchors.centerIn: parent
            text: "\ue1d6"
            color: Cs2.teamColor(v.r?.team)
            font.family: Theme.icons; font.pixelSize: 28
        }
    }
    Column {
        x: 84; anchors.verticalCenter: badge.verticalCenter
        width: 190
        Text {
            width: parent.width
            text: (v.r?.name ?? "") + (v.r?.mode ? "  ·  " + Cs2.modeName(v.r.mode) : "")
            color: Theme.faint
            elide: Text.ElideRight
            font.family: Theme.font; font.pixelSize: 12; font.weight: Font.Medium
        }
        Text {
            text: I18n.tr(!v.teams ? "cs2.over" : v.r.draw ? "cs2.draw" : v.r.win ? "cs2.win" : "cs2.loss")
            color: v.teams && !v.r.draw ? v.tone : Theme.text
            font.family: Theme.display; font.pixelSize: 21; font.weight: Font.DemiBold
            font.letterSpacing: -0.3
        }
        Text {
            text: (v.teams ? (v.r?.us ?? 0) + " : " + (v.r?.them ?? 0) + "  ·  " : "") + Dota.clock(v.r?.dur ?? 0)
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 13
            font.features: { "tnum": 1 }
        }
    }
    Column {
        anchors.right: parent.right; anchors.rightMargin: 18
        anchors.verticalCenter: badge.verticalCenter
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
                const r = v.r, t = Cs2.today;
                const kd = (r?.k ?? 0) / Math.max(1, r?.d ?? 0);
                return [
                    { label: "MVP", value: String(r?.mvps ?? 0), color: Theme.text },
                    { label: I18n.tr("cs2.points"), value: String(r?.score ?? 0), color: Theme.text },
                    { label: "K/D", value: kd.toFixed(2), color: kd >= 1 ? Theme.text : Theme.alpha(Theme.text, 0.78) },
                    { label: I18n.tr("dota.today"), value: t.wins + " – " + t.losses,
                      color: t.games === 0 ? Theme.text : t.wins > t.losses ? Theme.green : t.wins < t.losses ? Theme.red : Theme.text }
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
