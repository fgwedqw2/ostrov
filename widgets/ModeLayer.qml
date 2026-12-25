// One "page" of the island (compact, player, volume...). It fades and scales in a
// beat after the capsule starts to morph, and gets out of the way fast when hidden,
// so content never squeezes while the shape changes.
import QtQuick

Item {
    id: layer

    property bool shown: false
    property real inDelay: 70

    opacity: 0
    scale: 0.94
    visible: opacity > 0.001
    enabled: shown
    transformOrigin: Item.Center

    Component.onCompleted: if (shown) { opacity = 1; scale = 1; }
    onShownChanged: {
        fadeIn.stop();
        fadeOut.stop();
        (shown ? fadeIn : fadeOut).start();
    }

    SequentialAnimation {
        id: fadeIn
        PauseAnimation { duration: layer.inDelay }
        ParallelAnimation {
            NumberAnimation { target: layer; property: "opacity"; to: 1; duration: 240; easing.type: Easing.OutCubic }
            NumberAnimation { target: layer; property: "scale"; to: 1; duration: 420; easing.type: Easing.OutBack; easing.overshoot: 1.1 }
        }
    }
    ParallelAnimation {
        id: fadeOut
        NumberAnimation { target: layer; property: "opacity"; to: 0; duration: 110; easing.type: Easing.InQuad }
        NumberAnimation { target: layer; property: "scale"; to: 0.96; duration: 140; easing.type: Easing.InQuad }
    }
}
