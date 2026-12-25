// Horizontal slider: drag, click, or wheel. moved() while dragging, released() at the end.
import QtQuick
import qs.core

Item {
    id: sl
    property real from: 0
    property real to: 100
    property real step: 1
    property real value: 0
    signal moved(real v)
    signal released(real v)
    width: 220; height: 24
    readonly property real frac: to > from ? (Math.max(from, Math.min(to, value)) - from) / (to - from) : 0
    function at(x) {
        const raw = from + Math.max(0, Math.min(1, x / width)) * (to - from);
        return Math.round(raw / step) * step;
    }
    Rectangle {
        anchors.verticalCenter: parent.verticalCenter
        width: parent.width; height: 6; radius: 3
        color: Theme.alpha(Theme.text, 0.16)
        Rectangle { width: Math.max(6, parent.width * sl.frac); height: parent.height; radius: 3; color: Ui.accent }
    }
    Rectangle {
        anchors.verticalCenter: parent.verticalCenter
        x: sl.frac * (sl.width - width)
        width: 20; height: 20; radius: 10
        color: "#ffffff"
        border.width: 1; border.color: Theme.alpha("#000000", 0.12)
        scale: ma.pressed ? 1.12 : 1
        Behavior on scale { NumberAnimation { duration: 120 } }
    }
    MouseArea {
        id: ma
        anchors.fill: parent
        anchors.margins: -6
        cursorShape: Qt.PointingHandCursor
        onPressed: m => sl.moved(sl.at(m.x - 6))
        onPositionChanged: m => { if (pressed) sl.moved(sl.at(m.x - 6)); }
        onReleased: m => sl.released(sl.at(m.x - 6))
        onWheel: w => {
            const v = Math.max(sl.from, Math.min(sl.to, sl.value + (w.angleDelta.y > 0 ? sl.step : -sl.step)));
            sl.released(Math.round(v / sl.step) * sl.step);
        }
    }
}
