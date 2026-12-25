// Timer finished (iPhone-like): ringing bell, time since, Repeat / Stop.
import QtQuick
import qs.core
import qs.services
import qs.widgets

ModeLayer {
    id: v
    required property var island
    shown: island.mode === "timerdone"
    inDelay: 90
    width: 384; height: 128
    readonly property bool ringingHere: Timers.ringing && v.shown

    Rectangle {
        x: 16; y: 16
        width: 40; height: 40; radius: 20
        color: Theme.alpha(Timers.color, 0.25)
        Text {
            anchors.centerIn: parent
            text: "\ue5e8"
            color: Timers.color
            font.family: Theme.icons; font.pixelSize: 19
            SequentialAnimation on rotation {
                running: v.ringingHere
                loops: Animation.Infinite
                onRunningChanged: if (!running) parent.rotation = 0
                NumberAnimation { to: 16; duration: 70; easing.type: Easing.OutQuad }
                NumberAnimation { to: -14; duration: 120; easing.type: Easing.InOutQuad }
                NumberAnimation { to: 10; duration: 110; easing.type: Easing.InOutQuad }
                NumberAnimation { to: -6; duration: 100; easing.type: Easing.InOutQuad }
                NumberAnimation { to: 0; duration: 90; easing.type: Easing.OutQuad }
                PauseAnimation { duration: 700 }
            }
        }
        Rectangle {
            id: pulse
            anchors.centerIn: parent
            width: parent.width; height: width; radius: width / 2
            color: "transparent"
            border.width: 2
            border.color: Timers.color
            opacity: 0
            SequentialAnimation {
                running: v.ringingHere
                loops: Animation.Infinite
                ParallelAnimation {
                    NumberAnimation { target: pulse; property: "width"; from: 40; to: 60; duration: 1100; easing.type: Easing.OutCubic }
                    NumberAnimation { target: pulse; property: "opacity"; from: 0.6; to: 0; duration: 1100; easing.type: Easing.OutCubic }
                }
                PauseAnimation { duration: 350 }
            }
        }
    }
    Column {
        x: 68; y: 15
        Text {
            text: I18n.tr("timer.doneOf", { t: Timers.fmtTotal(Timers.last) })
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 12; font.weight: Font.Medium
        }
        Text {
            text: I18n.tr("timer.done")
            color: Theme.text
            font.family: Theme.display; font.pixelSize: 18; font.weight: Font.DemiBold
            font.letterSpacing: -0.2
        }
    }
    Text {
        anchors.right: parent.right; anchors.rightMargin: 18
        y: 24
        text: "−" + Timers.fmt(Math.floor(Timers.overtime))
        color: Timers.color
        font.family: Theme.display; font.pixelSize: 20; font.weight: Font.DemiBold
        font.features: { "tnum": 1 }
    }
    Row {
        x: 16; y: 70
        spacing: 10
        CapsuleButton {
            width: (v.width - 42) / 2
            label: I18n.tr("timer.repeat"); glyph: "\ue036"
            accent: Timers.color; tracker: v.island.hover
            onClicked: Timers.repeat()
        }
        CapsuleButton {
            width: (v.width - 42) / 2
            label: I18n.tr("timer.stop"); glyph: "\ue4f6"; primary: true
            accent: Timers.color; tracker: v.island.hover
            onClicked: { Timers.dismiss(); Theme.play("tick"); }
        }
    }
}
