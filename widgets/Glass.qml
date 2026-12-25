// Liquid-glass edge (shaders/glass.frag). Put it over a translucent shape
// of the same size and radius; Hyprland blurs what is behind the window.
// Give it a HoverHandler as `tracker` and the light follows the pointer.
import QtQuick

ShaderEffect {
    id: g
    property real radius: 20
    property real rim: 0.9          // edge light
    property real glow: 0.14        // inner edge glow (glass thickness)
    property real sheen: 0.05       // top sheen
    property color tint: "white"
    property var tracker: null

    readonly property size size: Qt.size(width, height)
    readonly property bool tracking: !!tracker && tracker.hovered
    property point mouse: Qt.point(width * 0.2, 0)
    property real hover: tracking ? 1 : 0
    Behavior on hover { NumberAnimation { duration: 320; easing.type: Easing.OutCubic } }

    Connections {
        target: g.tracking ? g.tracker : null
        function onPointChanged() {
            const sp = g.tracker.point.scenePosition;
            g.mouse = g.mapFromItem(null, sp.x, sp.y);
        }
    }

    blending: true
    fragmentShader: Qt.resolvedUrl("../assets/shaders/glass.frag.qsb")
}
