// Synced lyrics on the desktop, under the windows (layer "bottom", above the
// wallpaper). Apple Music style: the current line is bright, the lines around
// it fade and soften with distance, and the block glides up on each new line.
// Uses the island's lyrics (same choice and shift). No input: clicks go through.
// On / off: modules.desktopLyrics in config.json (or the Control Center).
import QtQuick
import QtQuick.Effects
import Quickshell
import Quickshell.Wayland
import Quickshell.Widgets
import Quickshell.Io
import qs.core
import qs.services

PanelWindow {
    id: dl

    required property var island

    // only as big as the text block, left of centre
    screen: island.screen
    readonly property int scrW: screen?.width ?? 1920
    readonly property int scrH: screen?.height ?? 1080
    anchors { top: true; left: true }
    margins.top: Math.round(scrH * 0.5 - 270)
    margins.left: Math.round(scrW * 0.065) - 20
    implicitWidth: Math.min(880, scrW * 0.48) + 40
    implicitHeight: 540
    color: "transparent"
    exclusionMode: ExclusionMode.Ignore
    WlrLayershell.namespace: "ostrov-lyrics"
    // preview: shown over the windows for a moment (quickshell ipc ... call lyrics preview true)
    property bool preview: false
    WlrLayershell.layer: preview ? WlrLayer.Overlay : WlrLayer.Bottom
    WlrLayershell.keyboardFocus: WlrKeyboardFocus.None
    mask: Region {}

    IpcHandler {
        target: "ostrov-lyrics"
        function preview(on: bool): void { dl.preview = on; }
    }

    readonly property bool wanted: Config.v.modules.desktopLyrics && Music.hasMusic && Lyrics.hasLyrics && !Hypr.gameMode
    visible: wanted || block.opacity > 0.01

    // current line from the island's playback position
    readonly property var lines: Lyrics.lines
    readonly property int current: {
        const ls = lines;
        if (!ls.length) return -1;
        const pos = Music.position / Lyrics.scale + 0.2 + Lyrics.offset;
        let cur = -1;
        for (let i = 0; i < ls.length; i++) {
            if (ls[i].t <= pos) cur = i; else break;
        }
        return cur;
    }
    readonly property int focusLine: Math.max(0, current)

    Item {
        id: block
        x: 20
        y: 20
        width: parent.width - 40
        height: 500
        opacity: dl.wanted ? (Music.playing ? 1 : 0.5) : 0
        Behavior on opacity { NumberAnimation { duration: 700; easing.type: Easing.OutCubic } }

        // -------------------------------------------------------- track header
        Row {
            id: header
            spacing: 14
            opacity: 0.92
            ClippingRectangle {
                width: 50; height: 50; radius: 13
                color: Qt.rgba(1, 1, 1, 0.08)
                visible: Music.art !== ""
                Image {
                    anchors.fill: parent
                    source: Music.art
                    sourceSize: Qt.size(100, 100)
                    fillMode: Image.PreserveAspectCrop
                    asynchronous: true
                }
            }
            Column {
                anchors.verticalCenter: parent.verticalCenter
                spacing: 2
                Text {
                    text: Music.title
                    width: Math.min(implicitWidth, block.width - 70)
                    elide: Text.ElideRight
                    color: "white"
                    font.family: Theme.font
                    font.weight: Font.DemiBold
                    font.pixelSize: 16
                }
                Text {
                    text: Music.artist
                    width: Math.min(implicitWidth, block.width - 70)
                    elide: Text.ElideRight
                    color: Qt.rgba(1, 1, 1, 0.6)
                    font.family: Theme.font
                    font.weight: Font.Medium
                    font.pixelSize: 14
                }
            }
            layer.enabled: true
            layer.effect: MultiEffect { shadowEnabled: true; shadowOpacity: 0.45; shadowBlur: 0.7; shadowVerticalOffset: 1 }
        }

        // -------------------------------------------------------- lines
        Item {
            id: viewport
            anchors.left: parent.left
            anchors.right: parent.right
            anchors.top: header.bottom
            anchors.topMargin: 26
            anchors.bottom: parent.bottom
            clip: true          // past lines never run into the header
            // one soft shadow for all lines (cheap: a single layer)
            layer.enabled: true
            layer.effect: MultiEffect { shadowEnabled: true; shadowOpacity: 0.4; shadowBlur: 0.7; shadowVerticalOffset: 2 }

            readonly property real anchorY: 78      // where the current line sits

            Column {
                id: col
                width: parent.width
                spacing: 20
                // glide so the focused line rests at anchorY
                y: viewport.anchorY - (rep.count > dl.focusLine && rep.itemAt(dl.focusLine) ? rep.itemAt(dl.focusLine).y : 0)
                Behavior on y { NumberAnimation { duration: 720; easing.type: Easing.OutQuint } }

                Repeater {
                    id: rep
                    model: dl.lines
                    delegate: Item {
                        id: line
                        required property var modelData
                        required property int index
                        readonly property int d: index - dl.focusLine
                        readonly property bool isCurrent: d === 0 && dl.current >= 0
                        readonly property bool near: d >= -1 && d <= 5
                        width: col.width
                        height: near ? txt.implicitHeight : 0
                        visible: near

                        Text {
                            id: txt
                            width: parent.width
                            text: line.modelData.s !== "" ? line.modelData.s : "♪"
                            wrapMode: Text.WordWrap
                            color: "white"
                            font.family: Theme.display
                            font.weight: Font.Bold
                            font.pixelSize: 40
                            lineHeight: 1.08
                            transformOrigin: Item.Left
                            opacity: line.isCurrent ? 1
                                   : line.d < 0 ? (line.d === -1 ? 0.30 : 0.10)
                                   : [0.42, 0.42, 0.26, 0.15, 0.08, 0.04][Math.min(5, line.d)]
                            scale: line.isCurrent ? 1 : 0.955
                            Behavior on opacity { NumberAnimation { duration: 600; easing.type: Easing.OutCubic } }
                            Behavior on scale { NumberAnimation { duration: 700; easing.type: Easing.OutQuint } }

                        }
                    }
                }
            }
        }
    }
}
