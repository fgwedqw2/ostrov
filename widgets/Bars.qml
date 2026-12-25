// Audio bars. Reads levels (0..1) from cava; when paused they settle to a calm line.
import QtQuick

Row {
    id: bars

    property var levels: []          // 0..1, any length
    property int count: 5
    property real barWidth: 3
    property real minHeight: 3
    property real maxHeight: 16
    property color color: "white"
    property bool active: true

    spacing: 2.5
    height: maxHeight

    function level(i) {
        const n = levels.length;
        if (!active || n === 0) return 0;
        // average the cava bands that fall into bar i
        const from = Math.floor(i * n / count), to = Math.max(from + 1, Math.floor((i + 1) * n / count));
        let s = 0;
        for (let k = from; k < to; k++) s += levels[k];
        return Math.min(1, Math.pow(s / (to - from), 0.65));
    }

    Repeater {
        model: bars.count
        Rectangle {
            required property int index
            anchors.verticalCenter: parent.verticalCenter
            width: bars.barWidth
            radius: width / 2
            color: bars.color
            height: bars.minHeight + (bars.maxHeight - bars.minHeight) * bars.level(index)
            Behavior on height { enabled: !bars.active; NumberAnimation { duration: 260; easing.type: Easing.OutCubic } }
        }
    }
}
