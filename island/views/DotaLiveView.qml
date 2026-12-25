// Dota 2 live match: hero · K/D/A · clock (or respawn) · Roshan · Aegis.
import QtQuick
import Quickshell.Widgets
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "dota"
    readonly property real wantW: row.implicitWidth + 30
    readonly property var m: Dota.match
    width: wantW; height: 30

    component Num: Text {
        font.family: Theme.font; font.pixelSize: 13; font.weight: Font.DemiBold
        font.features: { "tnum": 1 }
        color: Theme.text
    }
    Row {
        id: row
        anchors.centerIn: parent
        spacing: 9
        ClippingRectangle {
            anchors.verticalCenter: parent.verticalCenter
            width: 21; height: 21; radius: 6
            color: Theme.a1
            Image { anchors.fill: parent; source: Dota.heroSrc(v.m); fillMode: Image.PreserveAspectCrop; asynchronous: true; sourceSize: Qt.size(128, 72) }
        }
        Row {
            anchors.verticalCenter: parent.verticalCenter
            Num { text: v.m?.k ?? 0 }
            Num { text: " / "; color: Theme.faint }
            Num { text: v.m?.d ?? 0; color: Theme.alpha(Theme.text, 0.78) }
            Num { text: " / "; color: Theme.faint }
            Num { text: v.m?.a ?? 0 }
        }
        Rectangle {
            anchors.verticalCenter: parent.verticalCenter
            width: 3; height: 3; radius: 1.5
            color: Theme.faint
        }
        Num {
            anchors.verticalCenter: parent.verticalCenter
            text: !v.m ? "" : !v.m.alive ? I18n.tr("dota.respawn", { n: Dota.respawn })
                : v.m.paused ? I18n.tr("dota.pause") : Dota.clock(v.m.clock)
            color: v.m && !v.m.alive ? Theme.red : Theme.dim
            font.weight: Font.Medium
        }
        // Roshan: time to the earliest respawn, then "≤" the end of the window
        Row {
            anchors.verticalCenter: parent.verticalCenter
            visible: Dota.roshMax > 0
            spacing: 4
            readonly property color tone: Dota.roshMin > 0 ? Theme.alpha(Dota.roshColor, 0.75) : Dota.roshColor
            Text { anchors.verticalCenter: parent.verticalCenter; text: "\ue916"; color: parent.tone; font.family: Theme.icons; font.pixelSize: 13 }
            Num {
                anchors.verticalCenter: parent.verticalCenter
                text: Dota.roshMin > 0 ? Dota.clock(Dota.roshMin) : "≤" + Dota.clock(Dota.roshMax)
                color: parent.tone
            }
        }
        Row {
            anchors.verticalCenter: parent.verticalCenter
            visible: Dota.aegisLeft > 0
            spacing: 4
            Text { anchors.verticalCenter: parent.verticalCenter; text: "\ue40a"; color: Dota.aegisColor; font.family: Theme.icons; font.pixelSize: 13 }
            Num { anchors.verticalCenter: parent.verticalCenter; text: Dota.clock(Dota.aegisLeft); color: Dota.aegisColor }
        }
    }
}
