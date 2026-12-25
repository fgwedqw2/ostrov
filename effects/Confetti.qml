// A short burst of confetti (after a won match). burst(x, y) throws ~40 pieces
// up and out from a point; they tumble down and fade in about 1.6 s.
import QtQuick

Item {
    id: root
    property var colors: ["#30d158", "#ffd60a", "#64d2ff", "#ff6ac1", "#ff9f0a", "#ffffff"]

    function burst(cx, cy) {
        for (let i = 0; i < 40; i++)
            piece.createObject(root, { cx: cx + (Math.random() - 0.5) * 120, cy: cy, seed: i });
    }

    Component {
        id: piece
        Rectangle {
            id: p
            property real cx
            property real cy
            property int seed
            readonly property real angle: (-90 + (Math.random() - 0.5) * 150) * Math.PI / 180
            readonly property real speed: 90 + Math.random() * 120
            width: 4 + Math.random() * 4
            height: Math.random() < 0.5 ? width : width * 0.45
            radius: height < width ? 1 : width / 2
            color: root.colors[seed % root.colors.length]
            x: cx; y: cy
            antialiasing: true

            ParallelAnimation {
                running: true
                onFinished: p.destroy()
                NumberAnimation { target: p; property: "x"; to: p.cx + Math.cos(p.angle) * p.speed * 1.3; duration: 1600; easing.type: Easing.OutCubic }
                SequentialAnimation {
                    NumberAnimation { target: p; property: "y"; to: p.cy + Math.sin(p.angle) * p.speed * 0.55; duration: 420; easing.type: Easing.OutQuad }
                    NumberAnimation { target: p; property: "y"; to: p.cy + 120 + Math.random() * 60; duration: 1180; easing.type: Easing.InQuad }
                }
                NumberAnimation { target: p; property: "rotation"; to: (Math.random() - 0.5) * 900; duration: 1600 }
                SequentialAnimation {
                    PauseAnimation { duration: 1000 }
                    NumberAnimation { target: p; property: "opacity"; to: 0; duration: 600 }
                }
            }
        }
    }
}
