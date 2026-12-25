// Progress ring (timer): faint track plus a rounded arc from 12 o'clock.
import QtQuick
import qs.core
import QtQuick.Shapes

Item {
    id: ring
    property real progress: 0          // 0..1
    property real thickness: 3
    property color color: "#ff9f0a"
    property color trackColor: Theme.alpha(color, 0.22)
    property real shown: progress
    Behavior on shown { NumberAnimation { duration: 400; easing.type: Easing.OutCubic } }

    Shape {
        anchors.fill: parent
        preferredRendererType: Shape.CurveRenderer
        ShapePath {
            strokeColor: ring.trackColor
            strokeWidth: ring.thickness
            fillColor: "transparent"
            PathAngleArc {
                centerX: ring.width / 2; centerY: ring.height / 2
                radiusX: (ring.width - ring.thickness) / 2; radiusY: radiusX
                startAngle: 0; sweepAngle: 360
            }
        }
        ShapePath {
            strokeColor: ring.color
            strokeWidth: ring.thickness
            fillColor: "transparent"
            capStyle: ShapePath.RoundCap
            PathAngleArc {
                centerX: ring.width / 2; centerY: ring.height / 2
                radiusX: (ring.width - ring.thickness) / 2; radiusY: radiusX
                startAngle: -90; sweepAngle: 360 * Math.max(0.001, Math.min(1, ring.shown))
            }
        }
    }
}
