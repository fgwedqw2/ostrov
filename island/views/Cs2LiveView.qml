// Counter-Strike 2 live match: side · score · K/D/A · the round (buy time, health, bomb...).
import QtQuick
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "cs2"
    readonly property real wantW: row.implicitWidth + 30
    readonly property var m: Cs2.match
    width: wantW; height: 30

    component Num: Text {
        font.family: Theme.font; font.pixelSize: 13; font.weight: Font.DemiBold
        font.features: { "tnum": 1 }
        color: Theme.text
    }
    component Dot: Rectangle {
        anchors.verticalCenter: parent.verticalCenter
        width: 3; height: 3; radius: 1.5
        color: Theme.faint
    }
    // what the round is doing, in one glance
    readonly property var state: {
        const m = v.m;
        if (!m) return { icon: "", text: "", color: Theme.dim };
        if (m.bomb === "planted" && Cs2.bombLeft >= 0) return { icon: "\uee0a", text: Cs2.bombLeft + " " + I18n.tr("cs2.sec"), color: Theme.red };
        if (m.phase === "warmup") return { icon: "", text: I18n.tr("cs2.warmup"), color: Theme.dim };
        if (m.phase === "intermission") return { icon: "", text: I18n.tr("cs2.halftime"), color: Theme.dim };
        if (!m.alive) return { icon: "\ue916", text: I18n.tr("cs2.dead"), color: Theme.faint };
        if (m.rphase === "freezetime") return { icon: "", text: Cs2.money(m.money), color: Theme.green };
        return { icon: "\ue2a8", text: String(m.hp), color: m.hp > 30 ? Theme.dim : Theme.red };
    }

    Row {
        id: row
        anchors.centerIn: parent
        spacing: 9
        Rectangle {
            anchors.verticalCenter: parent.verticalCenter
            width: Math.max(21, side.implicitWidth + 10); height: 19; radius: 6
            color: Theme.alpha(Cs2.teamColor(v.m?.team), 0.2)
            Text {
                id: side
                anchors.centerIn: parent
                text: v.m?.team ?? ""
                color: Cs2.teamColor(v.m?.team)
                font.family: Theme.font; font.pixelSize: 11; font.weight: Font.Bold
            }
        }
        Row {
            anchors.verticalCenter: parent.verticalCenter
            Num { text: v.m?.us ?? 0 }
            Num { text: " : "; color: Theme.faint }
            Num { text: v.m?.them ?? 0; color: Theme.alpha(Theme.text, 0.78) }
        }
        Dot {}
        Row {
            anchors.verticalCenter: parent.verticalCenter
            Num { text: v.m?.k ?? 0; font.weight: Font.Medium; color: Theme.dim }
            Num { text: " / "; color: Theme.faint; font.weight: Font.Medium }
            Num { text: v.m?.d ?? 0; font.weight: Font.Medium; color: Theme.dim }
            Num { text: " / "; color: Theme.faint; font.weight: Font.Medium }
            Num { text: v.m?.a ?? 0; font.weight: Font.Medium; color: Theme.dim }
        }
        Dot {}
        Row {
            anchors.verticalCenter: parent.verticalCenter
            spacing: 4
            Text {
                anchors.verticalCenter: parent.verticalCenter
                visible: text !== ""
                text: v.state.icon
                color: v.state.color
                font.family: Theme.icons; font.pixelSize: 13
            }
            Num { anchors.verticalCenter: parent.verticalCenter; text: v.state.text; color: v.state.color; font.weight: Font.Medium }
        }
    }
}
