// Living background for the weather card, like the iOS Weather app:
// snow drifting, rain streaks, stars twinkling at night, a warm wash on a
// clear day. Runs only while the card is open. Kept away from the rounded
// corners (the card clips to its bounding box).
import QtQuick

Item {
    id: fx

    property string kind: ""      // "snow" | "rain" | "stars" | "sun" | ""
    property bool running: false
    property real radius: 36

    // soft colour wash for the mood
    Rectangle {
        anchors.fill: parent
        radius: fx.radius
        opacity: fx.kind === "" ? 0 : 1
        Behavior on opacity { NumberAnimation { duration: 500 } }
        gradient: Gradient {
            orientation: Gradient.Horizontal
            GradientStop { position: 0.0; color: "transparent" }
            GradientStop {
                position: 1.0
                color: fx.kind === "sun" ? Qt.rgba(1, 0.84, 0.04, 0.20)
                     : fx.kind === "stars" ? Qt.rgba(0.36, 0.42, 1, 0.16)
                     : fx.kind === "rain" ? Qt.rgba(0.39, 0.82, 1, 0.14)
                     : fx.kind === "snow" ? Qt.rgba(0.75, 0.9, 1, 0.14) : "transparent"
            }
        }
        SequentialAnimation on opacity {
            running: fx.running && fx.kind === "sun"
            loops: Animation.Infinite
            NumberAnimation { to: 0.6; duration: 2600; easing.type: Easing.InOutSine }
            NumberAnimation { to: 1; duration: 2600; easing.type: Easing.InOutSine }
        }
    }

    // ---- snow
    Repeater {
        model: fx.kind === "snow" ? 26 : 0
        delegate: Rectangle {
            id: f
            required property int index
            readonly property real depth: Math.random()
            width: 2 + depth * 2.5; height: width; radius: width / 2
            color: "white"
            opacity: 0.25 + depth * 0.5
            x: fx.radius * 0.8 + Math.random() * (fx.width - fx.radius * 1.6) + sway
            property real sway: 0
            NumberAnimation on y {
                running: fx.running
                loops: Animation.Infinite
                from: -8 - Math.random() * fx.height
                to: fx.height + 4
                duration: 7000 - f.depth * 3000 + Math.random() * 2000
            }
            SequentialAnimation on sway {
                running: fx.running
                loops: Animation.Infinite
                NumberAnimation { to: 6 + f.depth * 6; duration: 1800 + Math.random() * 1200; easing.type: Easing.InOutSine }
                NumberAnimation { to: -(6 + f.depth * 6); duration: 1800 + Math.random() * 1200; easing.type: Easing.InOutSine }
            }
        }
    }

    // ---- rain
    Repeater {
        model: fx.kind === "rain" ? 22 : 0
        delegate: Rectangle {
            required property int index
            width: 1.2; height: 9 + Math.random() * 7
            radius: 0.6
            rotation: 12
            color: Qt.rgba(0.6, 0.85, 1, 0.35 + Math.random() * 0.25)
            x: fx.radius + Math.random() * (fx.width - fx.radius * 2)
            NumberAnimation on y {
                running: fx.running
                loops: Animation.Infinite
                from: -20 - Math.random() * fx.height
                to: fx.height + 4
                duration: 900 + Math.random() * 500
            }
        }
    }

    // ---- stars
    Repeater {
        model: fx.kind === "stars" ? 22 : 0
        delegate: Rectangle {
            id: st
            required property int index
            readonly property real big: Math.random()
            width: 1.4 + big * 1.6; height: width; radius: width / 2
            color: "white"
            x: fx.radius + Math.random() * (fx.width - fx.radius * 2)
            y: 10 + Math.random() * (fx.height * 0.55)
            opacity: 0.2
            SequentialAnimation on opacity {
                running: fx.running
                loops: Animation.Infinite
                PauseAnimation { duration: Math.random() * 1500 }
                NumberAnimation { to: 0.3 + st.big * 0.6; duration: 1200 + Math.random() * 1400; easing.type: Easing.InOutSine }
                NumberAnimation { to: 0.12; duration: 1200 + Math.random() * 1400; easing.type: Easing.InOutSine }
            }
        }
    }
}
