// iOS-style Control Center that drops down from the island (right click on it).
// Liquid-glass modules: player 2x2 (with output picker), round toggles 2x2,
// volume and brightness sliders, action tiles. Pages: audio output, timer.
// Esc or a click outside closes it.
import QtQuick
import Quickshell
import Quickshell.Io
import Quickshell.Wayland
import Quickshell.Widgets
import Quickshell.Services.Pipewire
import qs.core
import qs.services
import qs.widgets

PanelWindow {
    id: cc

    required property var island        // the island window (pinned, screen)
    property bool open: false
    property string hint: ""
    property string page: ""            // "", "output", "timer"

    screen: island.screen
    anchors { top: true; bottom: true; left: true; right: true }
    color: "transparent"
    exclusionMode: ExclusionMode.Ignore
    WlrLayershell.namespace: "ostrov-cc"
    WlrLayershell.layer: WlrLayer.Overlay
    WlrLayershell.keyboardFocus: open ? WlrKeyboardFocus.Exclusive : WlrKeyboardFocus.None
    visible: open || panel.opacity > 0.01

    onOpenChanged: {
        if (open) {
            hint = "";
            page = "";
            Notifs.refreshDnd();
            panel.stage = 0;
            reveal.restart();
            panel.forceActiveFocus();
            Theme.play("pop", 0.2);
        }
    }
    function close() { open = false; }
    function run(cmd) { Quickshell.execDetached(cmd); close(); }
    function tick() { Theme.play("tick"); }
    function flip(key) { Config.set(key, !Config.get(key)); }
    function onOff(b) { return I18n.tr(b ? "on" : "off"); }

    // click outside closes
    MouseArea {
        anchors.fill: parent
        acceptedButtons: Qt.AllButtons
        onClicked: cc.close()
    }

    // ------------------------------------------------------------------ building blocks
    component Platter: Rectangle {
        id: pl
        property real stage: 1
        property int order: 0
        property var tracker: null
        readonly property real p: Math.max(0, Math.min(1, (stage - order * 0.045) / 0.6))
        readonly property real e: 1 - Math.pow(1 - p, 3)
        radius: 26
        color: Theme.alpha(Theme.text, 0.06)
        opacity: e
        transform: Translate { y: (1 - pl.e) * 14 }
        Glass { anchors.fill: parent; radius: pl.radius; rim: 0.75; glow: 0.12; tracker: pl.tracker }
    }

    // round (circle) or square toggle / action button
    component Toggle: Item {
        id: tg
        property string icon
        property bool on: false
        property bool round: false
        property int size: 72
        property string iconFont: Theme.icons
        property real stage: 1
        property int order: 0
        property var tracker: null
        property color onColor: Theme.alpha(Theme.a8, 0.92)
        readonly property bool hovered: ma.containsMouse
        readonly property real p: Math.max(0, Math.min(1, (stage - order * 0.045) / 0.6))
        readonly property real e: 1 - Math.pow(1 - p, 3)
        signal clicked()
        signal wheel(bool up)

        width: size; height: size
        opacity: e
        transform: Translate { y: (1 - tg.e) * 14 }
        scale: ma.pressed ? 0.9 : 1
        Behavior on scale { SpringAnimation { spring: 6; damping: 0.38; epsilon: 0.002 } }

        Rectangle {
            anchors.fill: parent
            radius: tg.round ? width / 2 : 22
            color: tg.on ? tg.onColor : Theme.alpha(Theme.text, ma.containsMouse ? 0.15 : 0.07)
            Behavior on color { ColorAnimation { duration: 200; easing.type: Easing.OutCubic } }
        }
        Glass {
            anchors.fill: parent
            radius: tg.round ? width / 2 : 22
            rim: tg.on ? 1 : 0.8; glow: tg.on ? 0.22 : 0.12; sheen: tg.on ? 0.1 : 0.05
            tracker: tg.tracker
        }
        Text {
            anchors.centerIn: parent
            text: tg.icon
            color: tg.on ? Theme.bg : Theme.text
            font.family: tg.iconFont
            font.pixelSize: Math.round(tg.size * (tg.round ? 0.4 : 0.34))
            Behavior on color { ColorAnimation { duration: 200 } }
        }
        MouseArea {
            id: ma
            anchors.fill: parent
            hoverEnabled: true
            cursorShape: Qt.PointingHandCursor
            onClicked: { Theme.play("tick"); tg.clicked(); }
            onWheel: wheel => tg.wheel(wheel.angleDelta.y > 0)
        }
    }

    // tall iOS slider: fills from the bottom, icon flips colour under the fill
    component VSlider: Item {
        id: vs
        property real value: 0
        property string icon
        property real stage: 1
        property int order: 0
        property var tracker: null
        readonly property bool hovered: ma.containsMouse || ma.pressed
        readonly property real p: Math.max(0, Math.min(1, (stage - order * 0.045) / 0.6))
        readonly property real e: 1 - Math.pow(1 - p, 3)
        signal moved(real v)
        signal released()

        property real shown: value
        Behavior on shown { enabled: !ma.pressed; SpringAnimation { spring: 5; damping: 0.45; epsilon: 0.002 } }

        opacity: e
        transform: Translate { y: (1 - vs.e) * 14 }
        scale: ma.pressed ? 1.035 : 1
        Behavior on scale { SpringAnimation { spring: 5; damping: 0.35; epsilon: 0.002 } }

        ClippingRectangle {
            anchors.fill: parent
            radius: 26
            color: Theme.alpha(Theme.text, ma.containsMouse || ma.pressed ? 0.12 : 0.07)
            Rectangle {
                anchors.bottom: parent.bottom
                width: parent.width
                height: parent.height * Math.max(0, Math.min(1, vs.shown))
                color: Theme.alpha(Theme.text, 0.92)
            }
        }
        Glass { anchors.fill: parent; radius: 26; rim: 0.8; glow: 0.12; tracker: vs.tracker }
        Text {
            anchors.horizontalCenter: parent.horizontalCenter
            anchors.bottom: parent.bottom; anchors.bottomMargin: 18
            text: vs.icon
            color: vs.shown * vs.height > 30 ? Theme.bg : Theme.text
            font.family: Theme.icons
            font.pixelSize: 24
            Behavior on color { ColorAnimation { duration: 150 } }
        }
        MouseArea {
            id: ma
            anchors.fill: parent
            hoverEnabled: true
            cursorShape: Qt.PointingHandCursor
            function at(y) { return Math.max(0, Math.min(1, 1 - y / height)); }
            onPressed: mouse => vs.moved(at(mouse.y))
            onPositionChanged: mouse => { if (pressed) vs.moved(at(mouse.y)); }
            onReleased: vs.released()
            onWheel: wheel => { vs.moved(Math.max(0, Math.min(1, vs.value + (wheel.angleDelta.y > 0 ? 0.05 : -0.05)))); vs.released(); }
        }
    }

    // a row in a page list (outputs)
    component ListRow: Item {
        id: lr
        property string icon
        property string label
        property bool current: false
        property var tracker: null
        signal clicked()
        height: 52
        scale: lrma.pressed ? 0.97 : 1
        Behavior on scale { SpringAnimation { spring: 6; damping: 0.4; epsilon: 0.002 } }
        Rectangle {
            anchors.fill: parent
            radius: 18
            color: lr.current ? Theme.alpha(Theme.a8, 0.9) : Theme.alpha(Theme.text, lrma.containsMouse ? 0.13 : 0.06)
            Behavior on color { ColorAnimation { duration: 180 } }
        }
        Glass { anchors.fill: parent; radius: 18; rim: 0.75; glow: 0.1; tracker: lr.tracker }
        Text {
            x: 16; anchors.verticalCenter: parent.verticalCenter
            text: lr.icon
            color: lr.current ? Theme.bg : Theme.text
            font.family: Theme.icons; font.pixelSize: 20
        }
        Text {
            x: 50; anchors.verticalCenter: parent.verticalCenter
            width: parent.width - 50 - 44
            text: lr.label
            color: lr.current ? Theme.bg : Theme.text
            font.family: Theme.font; font.pixelSize: 14; font.weight: Font.Medium
            elide: Text.ElideRight
        }
        Text {
            anchors.right: parent.right; anchors.rightMargin: 16
            anchors.verticalCenter: parent.verticalCenter
            visible: lr.current
            text: "\ue182"
            color: Theme.bg
            font.family: Theme.icons; font.pixelSize: 16
        }
        MouseArea {
            id: lrma
            anchors.fill: parent
            hoverEnabled: true
            cursorShape: Qt.PointingHandCursor
            onClicked: { Theme.play("tick"); lr.clicked(); }
        }
    }

    component PageHeader: Item {
        id: ph
        property string title
        width: parent.width; height: 40
        Item {
            id: back
            width: 36; height: 36
            anchors.verticalCenter: parent.verticalCenter
            scale: bkma.pressed ? 0.86 : 1
            Behavior on scale { SpringAnimation { spring: 6; damping: 0.4; epsilon: 0.002 } }
            Rectangle { anchors.fill: parent; radius: 18; color: Theme.alpha(Theme.text, bkma.containsMouse ? 0.16 : 0.08) }
            Text { anchors.centerIn: parent; text: "\ue138"; color: Theme.text; font.family: Theme.icons; font.pixelSize: 16 }
            MouseArea {
                id: bkma
                anchors.fill: parent
                hoverEnabled: true
                cursorShape: Qt.PointingHandCursor
                onClicked: ph.back()
            }
        }
        signal back()
        Text {
            anchors.centerIn: parent
            text: ph.title
            color: Theme.text
            font.family: Theme.display; font.pixelSize: 17; font.weight: Font.DemiBold
        }
    }

    // iOS-style looping number wheel (timer picker): drag, flick or scroll
    component Wheel: Item {
        id: wh
        property int count: 60
        property string unit
        readonly property int value: pv.currentIndex
        function setValue(v) { pv.currentIndex = Math.max(0, Math.min(count - 1, v)); }
        readonly property int rowH: 36
        height: 160
        PathView {
            id: pv
            anchors.fill: parent
            model: wh.count
            pathItemCount: 5
            preferredHighlightBegin: 0.5
            preferredHighlightEnd: 0.5
            highlightRangeMode: PathView.StrictlyEnforceRange
            snapMode: PathView.SnapToItem
            highlightMoveDuration: 220
            clip: true
            onCurrentIndexChanged: if (moving || dragging || wma.stepping) Theme.play("tick", 0.08)
            path: Path {
                startX: wh.width / 2 - 14; startY: wh.height / 2 - 2.5 * wh.rowH
                PathAttribute { name: "fade"; value: 0.15 }
                PathLine { x: wh.width / 2 - 14; y: wh.height / 2 }
                PathAttribute { name: "fade"; value: 1 }
                PathLine { x: wh.width / 2 - 14; y: wh.height / 2 + 2.5 * wh.rowH }
                PathAttribute { name: "fade"; value: 0.15 }
            }
            delegate: Text {
                required property int index
                readonly property real fade: PathView.fade ?? 0
                width: 52; height: wh.rowH
                horizontalAlignment: Text.AlignRight
                verticalAlignment: Text.AlignVCenter
                text: String(index).padStart(2, "0")
                color: Theme.text
                opacity: fade * fade
                scale: 0.78 + 0.22 * fade
                font.family: Theme.display; font.pixelSize: 26; font.weight: Font.DemiBold
                font.features: { "tnum": 1 }
            }
        }
        Text {
            x: wh.width / 2 + 18
            anchors.verticalCenter: parent.verticalCenter
            text: wh.unit
            color: Theme.dim
            font.family: Theme.font; font.pixelSize: 14; font.weight: Font.DemiBold
        }
        // mouse wheel / touchpad: one row per notch, no drag stealing
        MouseArea {
            id: wma
            anchors.fill: parent
            acceptedButtons: Qt.NoButton
            property real acc: 0
            property bool stepping: false
            onWheel: (ev) => {
                acc += ev.angleDelta.y;
                stepping = true;
                while (acc >= 120) { pv.decrementCurrentIndex(); acc -= 120; }
                while (acc <= -120) { pv.incrementCurrentIndex(); acc += 120; }
                stepping = false;
            }
        }
    }

    // ------------------------------------------------------------------ the panel
    Item {
        id: panel
        readonly property int u: 72          // one grid cell
        readonly property int g: 14          // gap
        readonly property int pad: 18
        function cell(i) { return pad + i * (u + g); }
        readonly property int span2: 2 * u + g

        property real stage: 1
        NumberAnimation on stage { id: reveal; running: false; from: 0; to: 1; duration: 600; easing.type: Easing.Linear }

        width: 4 * u + 3 * g + 2 * pad
        height: 6 * u + 5 * g + 2 * pad + 26
        x: Math.round((cc.width - width) / 2)
        y: 46

        transformOrigin: Item.Top
        opacity: cc.open ? 1 : 0
        scale: cc.open ? 1 : 0.92
        Behavior on opacity { NumberAnimation { duration: cc.open ? 220 : 150; easing.type: Easing.OutCubic } }
        Behavior on scale { SpringAnimation { spring: 4.2; damping: 0.34; epsilon: 0.001 } }

        focus: true
        Keys.onEscapePressed: cc.page !== "" ? cc.page = "" : cc.close()
        Keys.onReturnPressed: if (cc.page === "timer" && Timers.kind === "" && idle.total > 0) { Store.set("timerPick", idle.total); idle.start(idle.total); }
        Keys.onEnterPressed: if (cc.page === "timer" && Timers.kind === "" && idle.total > 0) { Store.set("timerPick", idle.total); idle.start(idle.total); }

        HoverHandler { id: hh }
        // swallow clicks on the panel itself
        MouseArea { anchors.fill: parent; acceptedButtons: Qt.AllButtons }

        Rectangle {
            anchors.fill: parent
            radius: 36
            color: Theme.alpha(Theme.bg, 0.34)
        }
        Glass { visible: Theme.glass; anchors.fill: parent; radius: 36; rim: 1; glow: 0.16; sheen: 0.06; tracker: hh }

        // ============================================================== main grid
        Item {
            id: grid
            anchors.fill: parent
            opacity: cc.page === "" ? 1 : 0
            scale: cc.page === "" ? 1 : 0.94
            visible: opacity > 0.01
            Behavior on opacity { NumberAnimation { duration: 200; easing.type: Easing.OutCubic } }
            Behavior on scale { SpringAnimation { spring: 4.5; damping: 0.36; epsilon: 0.001 } }

            // ---------- player (2x2)
            Platter {
                id: media
                x: panel.cell(0); y: panel.cell(0)
                width: panel.span2; height: panel.span2
                stage: panel.stage; order: 0; tracker: hh
                readonly property bool has: Music.hasMusic

                ClippingRectangle {
                    id: mcover
                    x: 16; y: 16
                    width: 48; height: 48; radius: 12
                    color: Theme.alpha(Theme.text, 0.1)
                    Image {
                        anchors.fill: parent
                        source: Music.art
                        visible: media.has
                        fillMode: Image.PreserveAspectCrop
                        asynchronous: true
                        sourceSize: Qt.size(144, 144)
                    }
                    Text {
                        anchors.centerIn: parent
                        visible: !media.has
                        text: "\ue340"
                        color: Theme.faint
                        font.family: Theme.icons; font.pixelSize: 22
                    }
                    MouseArea {
                        anchors.fill: parent
                        cursorShape: media.has ? Qt.PointingHandCursor : Qt.ArrowCursor
                        onClicked: if (media.has) { cc.island.pinned = true; cc.close(); }
                    }
                }
                // output picker (AirPlay-style)
                Item {
                    anchors.right: parent.right; anchors.rightMargin: 12
                    y: 14
                    width: 32; height: 32
                    scale: outMa.pressed ? 0.86 : 1
                    Behavior on scale { SpringAnimation { spring: 6; damping: 0.4; epsilon: 0.002 } }
                    Rectangle {
                        anchors.fill: parent; radius: 16
                        color: Theme.alpha(Theme.text, outMa.containsMouse ? 0.16 : 0)
                        Behavior on color { ColorAnimation { duration: 140 } }
                    }
                    Text {
                        anchors.centerIn: parent
                        text: Audio.sinkIcon(Audio.sink)
                        color: Theme.a8
                        font.family: Theme.icons; font.pixelSize: 17
                    }
                    MouseArea {
                        id: outMa
                        anchors.fill: parent
                        hoverEnabled: true
                        cursorShape: Qt.PointingHandCursor
                        onContainsMouseChanged: cc.hint = containsMouse ? I18n.tr("cc.outputHint", { name: Audio.sinkName(Audio.sink) }) : ""
                        onClicked: { cc.tick(); cc.page = "output"; }
                    }
                }
                // lyrics on the desktop (on / off)
                Item {
                    anchors.right: parent.right; anchors.rightMargin: 12
                    y: 50
                    width: 32; height: 32
                    scale: lyMa.pressed ? 0.86 : 1
                    Behavior on scale { SpringAnimation { spring: 6; damping: 0.4; epsilon: 0.002 } }
                    Rectangle {
                        anchors.fill: parent; radius: 16
                        color: Config.v.modules.desktopLyrics ? Theme.alpha(Theme.a8, lyMa.containsMouse ? 0.34 : 0.24)
                                                   : Theme.alpha(Theme.text, lyMa.containsMouse ? 0.16 : 0)
                        Behavior on color { ColorAnimation { duration: 160 } }
                    }
                    Text {
                        anchors.centerIn: parent
                        text: "\ue17a"
                        color: Config.v.modules.desktopLyrics ? Theme.a9 : Theme.faint
                        font.family: Theme.icons; font.pixelSize: 16
                        Behavior on color { ColorAnimation { duration: 160 } }
                    }
                    MouseArea {
                        id: lyMa
                        anchors.fill: parent
                        hoverEnabled: true
                        cursorShape: Qt.PointingHandCursor
                        readonly property string label: I18n.tr("cc.desktopLyrics", { state: cc.onOff(Config.v.modules.desktopLyrics) })
                        onContainsMouseChanged: cc.hint = containsMouse ? label : ""
                        onClicked: { cc.tick(); cc.flip("modules.desktopLyrics"); cc.hint = label; }
                    }
                }
                Column {
                    x: 16; y: 74
                    width: parent.width - 32
                    spacing: 1
                    Text {
                        width: parent.width
                        text: media.has ? Music.title : I18n.tr("music.notPlaying")
                        color: media.has ? Theme.text : Theme.dim
                        font.family: Theme.font; font.pixelSize: 14; font.weight: Font.DemiBold
                        font.letterSpacing: -0.1
                        elide: Text.ElideRight
                    }
                    Text {
                        width: parent.width
                        text: media.has ? (Music.artist || Music.source) : I18n.tr("music.music")
                        color: Theme.dim
                        font.family: Theme.font; font.pixelSize: 13
                        elide: Text.ElideRight
                    }
                }
                Row {
                    anchors.horizontalCenter: parent.horizontalCenter
                    anchors.bottom: parent.bottom; anchors.bottomMargin: 6
                    spacing: 2
                    opacity: media.has ? 1 : 0.35
                    IconButton {
                        anchors.verticalCenter: parent.verticalCenter
                        glyph: "\ue5a4"; size: 18
                        onClicked: Music.previous()
                    }
                    IconButton {
                        anchors.verticalCenter: parent.verticalCenter
                        glyph: Music.playing ? "\ue39e" : "\ue3d0"; size: 24
                        onClicked: Music.toggle()
                    }
                    IconButton {
                        anchors.verticalCenter: parent.verticalCenter
                        glyph: "\ue5a6"; size: 18
                        onClicked: Music.next()
                    }
                }
            }

            // ---------- round toggles (2x2 platter)
            Platter {
                x: panel.cell(2); y: panel.cell(0)
                width: panel.span2; height: panel.span2
                stage: panel.stage; order: 1; tracker: hh

                Grid {
                    anchors.centerIn: parent
                    columns: 2
                    spacing: 18
                    Toggle {
                        round: true; size: 56; icon: "\ue330"; on: Notifs.dnd; tracker: hh
                        opacity: Notifs.dndAvailable ? e : e * 0.35
                        onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.dnd") : ""
                        onClicked: Notifs.toggleDnd()
                    }
                    Toggle {
                        round: true; size: 56; icon: "\ue0ce"; on: Config.v.modules.notifications; tracker: hh
                        onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.notifs") : ""
                        onClicked: cc.flip("modules.notifications")
                    }
                    Toggle {
                        round: true; size: 56; icon: "\ue44a"; on: Config.v.modules.volumeOsd; tracker: hh
                        onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.volumeOsd") : ""
                        onClicked: cc.flip("modules.volumeOsd")
                    }
                    Toggle {
                        round: true; size: 56; icon: "\ue6a2"; on: Config.v.behavior.peekOnTrackChange; tracker: hh
                        onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.peek") : ""
                        onClicked: cc.flip("behavior.peekOnTrackChange")
                    }
                }
            }

            // ---------- sliders (1x2)
            VSlider {
                x: panel.cell(0); y: panel.cell(2)
                width: panel.u; height: panel.span2
                stage: panel.stage; order: 2; tracker: hh
                icon: Audio.glyph
                value: Audio.muted ? 0 : Audio.volume
                onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.volume", { n: Math.round(value * 100) }) : ""
                onValueChanged: if (hovered) cc.hint = I18n.tr("cc.volume", { n: Math.round(value * 100) })
                onMoved: v => Audio.setVolume(v)
            }
            VSlider {
                x: panel.cell(1); y: panel.cell(2)
                width: panel.u; height: panel.span2
                stage: panel.stage; order: 3; tracker: hh
                icon: "\ue472"
                enabled: Display.available
                opacity: Display.available ? e : e * 0.35
                value: (Config.v.screen.brightness - 0.3) / 0.7
                readonly property string label: Display.available ? I18n.tr("cc.brightness", { n: Math.round(Config.v.screen.brightness * 100) }) : I18n.tr("cc.needsHyprsunset")
                onHoveredChanged: cc.hint = hovered ? label : ""
                onValueChanged: if (hovered) cc.hint = label
                onMoved: v => Display.setBrightness(Math.round((0.3 + 0.7 * v) * 100) / 100)
                onReleased: Display.setBrightness(Config.v.screen.brightness, true)
            }

            // ---------- 2x2 tiles next to the sliders
            Toggle {
                x: panel.cell(2); y: panel.cell(2)
                stage: panel.stage; order: 4; tracker: hh
                icon: "\ue492"
                on: Timers.kind !== ""
                onColor: Theme.alpha(Theme.orange, 0.9)
                onHoveredChanged: cc.hint = hovered ? (Timers.kind !== "" ? I18n.tr("timer.running", { t: Timers.text }) : I18n.tr("timer.both")) : ""
                onClicked: cc.page = "timer"
            }
            Toggle {
                x: panel.cell(3); y: panel.cell(2)
                stage: panel.stage; order: 5; tracker: hh
                icon: "\ue5b6"
                on: Config.v.screen.nightLight
                opacity: Display.available ? e : e * 0.35
                onColor: Theme.alpha("#ffb340", 0.9)
                readonly property string label: Display.available ? I18n.tr("cc.nightLight", { k: Config.v.screen.warmth }) : I18n.tr("cc.needsHyprsunset")
                onHoveredChanged: cc.hint = hovered ? label : ""
                onClicked: if (Display.available) Display.toggleNight()
                onWheel: up => { if (Display.available) { Display.warmer(up); cc.hint = label; } }
            }
            Toggle {
                x: panel.cell(2); y: panel.cell(3)
                stage: panel.stage; order: 6; tracker: hh
                icon: "\ue26e"
                on: Hypr.gameToggle
                onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.gameMode") : ""
                onClicked: { Hypr.setGameMode(!Hypr.gameToggle); if (Hypr.gameToggle) cc.close(); }
            }
            Toggle {
                x: panel.cell(3); y: panel.cell(3)
                stage: panel.stage; order: 7; tracker: hh
                icon: "\ue6de"
                on: Config.v.sounds.enabled
                onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.sounds") : ""
                onClicked: cc.flip("sounds.enabled")
            }

            // ---------- row 5: look
            Toggle {
                x: panel.cell(0); y: panel.cell(4)
                stage: panel.stage; order: 8; tracker: hh
                icon: "\ue6a2"
                on: Config.v.effects.musicGlow
                onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.glow", { state: cc.onOff(Config.v.effects.musicGlow) }) : ""
                onClicked: { cc.flip("effects.musicGlow"); cc.hint = I18n.tr("cc.glow", { state: cc.onOff(Config.v.effects.musicGlow) }); }
            }
            Toggle {
                x: panel.cell(1); y: panel.cell(4)
                stage: panel.stage; order: 9; tracker: hh
                icon: "\ue5aa"
                on: Theme.newYear
                readonly property var modes: ["auto", "always", "off"]
                readonly property string label: I18n.tr("cc.seasonal", { mode: I18n.tr("seasonal." + Config.v.effects.seasonal) })
                onHoveredChanged: cc.hint = hovered ? label : ""
                onClicked: {
                    const i = modes.indexOf(Config.v.effects.seasonal);
                    Config.set("effects.seasonal", modes[(i + 1) % modes.length]);
                    cc.hint = label;
                }
            }
            Toggle {
                x: panel.cell(2); y: panel.cell(4)
                stage: panel.stage; order: 10; tracker: hh
                icon: "\ue6c8"
                readonly property string label: I18n.tr("cc.theme", { name: I18n.tr("themes." + Config.v.appearance.theme) })
                onHoveredChanged: cc.hint = hovered ? label : ""
                onClicked: {
                    const names = Theme.themeNames, i = names.indexOf(Config.v.appearance.theme);
                    Config.set("appearance.theme", names[(i + 1) % names.length]);
                    cc.hint = label;
                }
                onWheel: up => {
                    const names = Theme.themeNames, i = names.indexOf(Config.v.appearance.theme);
                    Config.set("appearance.theme", names[(i + (up ? names.length - 1 : 1)) % names.length]);
                    cc.hint = label;
                }
            }
            Toggle {
                x: panel.cell(3); y: panel.cell(4)
                stage: panel.stage; order: 11; tracker: hh
                icon: "\ue270"
                onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.settings") : ""
                onClicked: { cc.close(); App.openSettings(""); }
            }

            // ---------- row 6: island
            Toggle {
                x: panel.cell(0); y: panel.cell(5)
                stage: panel.stage; order: 12; tracker: hh
                icon: "\ue7c8"; on: Config.v.behavior.hoverExpand
                onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.hover") : ""
                onClicked: cc.flip("behavior.hoverExpand")
            }
            Toggle {
                x: panel.cell(1); y: panel.cell(5)
                stage: panel.stage; order: 13; tracker: hh
                icon: "\ue332"; on: Config.v.behavior.scrollVolume
                onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.scrollVolume") : ""
                onClicked: cc.flip("behavior.scrollVolume")
            }
            Toggle {
                x: panel.cell(2); y: panel.cell(5)
                stage: panel.stage; order: 14; tracker: hh
                icon: "\ue566"
                readonly property var steps: [20, 35, 50, 65, 80, 88, 100]
                readonly property string label: I18n.tr("cc.opacity", { n: Math.round(Theme.opacity * 100) })
                onHoveredChanged: cc.hint = hovered ? label : ""
                onClicked: {
                    const cur = Math.round(Theme.opacity * 100);
                    let next = steps[0];
                    for (const s of steps) if (s > cur) { next = s; break; }
                    Config.set("appearance.opacity", next);
                    cc.hint = label;
                }
                onWheel: up => {
                    Config.set("appearance.opacity", Math.max(10, Math.min(100, Math.round(Theme.opacity * 100) + (up ? 5 : -5))));
                    cc.hint = label;
                }
            }
            Toggle {
                x: panel.cell(3); y: panel.cell(5)
                stage: panel.stage; order: 15; tracker: hh
                icon: "\ue036"
                onHoveredChanged: cc.hint = hovered ? I18n.tr("cc.restart") : ""
                onClicked: cc.run([Paths.root + "/bin/ostrov", "restart"])
            }
        }

        // ============================================================== pages
        // ---------- audio output
        Item {
            id: outputPage
            x: panel.pad; y: panel.pad
            width: panel.width - 2 * panel.pad
            height: panel.height - 2 * panel.pad
            opacity: cc.page === "output" ? 1 : 0
            scale: cc.page === "output" ? 1 : 1.04
            visible: opacity > 0.01
            Behavior on opacity { NumberAnimation { duration: 220; easing.type: Easing.OutCubic } }
            Behavior on scale { SpringAnimation { spring: 4.5; damping: 0.36; epsilon: 0.001 } }

            PageHeader { title: I18n.tr("cc.output"); onBack: cc.page = "" }
            Column {
                y: 56
                width: parent.width
                spacing: 10
                Repeater {
                    model: Audio.sinks
                    delegate: ListRow {
                        required property var modelData
                        width: outputPage.width
                        icon: Audio.sinkIcon(modelData)
                        label: Audio.sinkName(modelData)
                        current: Audio.sink === modelData
                        tracker: hh
                        onClicked: Audio.useSink(modelData)
                    }
                }
                Item { width: 1; height: 6 }
                ListRow {
                    visible: Deps.has("pavucontrol")
                    width: outputPage.width
                    icon: "\ue434"
                    label: I18n.tr("cc.soundSettings")
                    tracker: hh
                    onClicked: cc.run(["pavucontrol"])
                }
            }
        }

        // ---------- timer
        Item {
            id: timerPage
            x: panel.pad; y: panel.pad
            width: panel.width - 2 * panel.pad
            height: panel.height - 2 * panel.pad
            opacity: cc.page === "timer" ? 1 : 0
            scale: cc.page === "timer" ? 1 : 1.04
            visible: opacity > 0.01
            Behavior on opacity { NumberAnimation { duration: 220; easing.type: Easing.OutCubic } }
            Behavior on scale { SpringAnimation { spring: 4.5; damping: 0.36; epsilon: 0.001 } }

            PageHeader { title: I18n.tr("timer.timer"); onBack: cc.page = "" }

            // running: big readout + controls
            Column {
                visible: Timers.kind !== ""
                y: 70
                width: parent.width
                spacing: 18
                Ring {
                    anchors.horizontalCenter: parent.horizontalCenter
                    width: 150; height: 150; thickness: 7
                    progress: Timers.frac
                    color: Timers.paused ? Theme.faint : Timers.color
                    Text {
                        anchors.centerIn: parent
                        text: Timers.text
                        color: Theme.text
                        font.family: Theme.display; font.pixelSize: 34; font.weight: Font.DemiBold
                        font.features: { "tnum": 1 }
                    }
                }
                Row {
                    anchors.horizontalCenter: parent.horizontalCenter
                    spacing: 18
                    Toggle {
                        round: true; size: 64; tracker: hh
                        icon: Timers.paused ? "\ue3d0" : "\ue39e"
                        on: true; onColor: Theme.alpha(Theme.orange, 0.9)
                        onClicked: Timers.pause()
                    }
                    Toggle {
                        round: true; size: 64; tracker: hh
                        icon: "\ue4f6"; iconFont: Theme.iconsBold
                        onClicked: Timers.stop()
                    }
                }
            }

            // idle: custom-time wheels, start, quick presets, stopwatch
            Column {
                id: idle
                visible: Timers.kind === ""
                y: 50
                width: parent.width
                spacing: 14
                readonly property int total: wH.value * 3600 + wM.value * 60 + wS.value
                function load() {
                    const t = Store.get("timerPick", 300);
                    wH.setValue(Math.floor(t / 3600)); wM.setValue(Math.floor(t % 3600 / 60)); wS.setValue(t % 60);
                }
                function start(sec) {
                    if (sec <= 0) return;
                    Timers.start(sec);
                    cc.close();
                }
                Connections {
                    target: cc
                    function onPageChanged() { if (cc.page === "timer") idle.load(); }
                }
                Component.onCompleted: load()

                Item {
                    width: parent.width; height: 160
                    // selection band behind the centre row
                    Rectangle {
                        anchors.verticalCenter: parent.verticalCenter
                        width: parent.width; height: 40; radius: 14
                        color: Theme.alpha(Theme.text, 0.08)
                    }
                    Row {
                        anchors.fill: parent
                        Wheel { id: wH; width: parent.width / 3; count: 24; unit: I18n.tr("timer.unitH") }
                        Wheel { id: wM; width: parent.width / 3; count: 60; unit: I18n.tr("timer.unitMin") }
                        Wheel { id: wS; width: parent.width / 3; count: 60; unit: I18n.tr("timer.unitSec") }
                    }
                }

                // start button
                Item {
                    width: parent.width; height: 50
                    readonly property bool ok: idle.total > 0
                    scale: sma.pressed && ok ? 0.96 : 1
                    Behavior on scale { SpringAnimation { spring: 6; damping: 0.4; epsilon: 0.002 } }
                    Rectangle {
                        anchors.fill: parent; radius: 25
                        color: parent.ok ? Theme.alpha(Theme.orange, sma.containsMouse ? 0.95 : 0.85) : Theme.alpha(Theme.text, 0.06)
                        Behavior on color { ColorAnimation { duration: 180 } }
                    }
                    Glass { anchors.fill: parent; radius: 25; rim: 0.8; glow: 0.12; tracker: hh }
                    Text {
                        anchors.centerIn: parent
                        text: parent.ok ? I18n.tr("timer.start", { t: Timers.fmt(idle.total) }) : I18n.tr("timer.pick")
                        color: parent.ok ? "#1c1200" : Theme.faint
                        font.family: Theme.display; font.pixelSize: 16; font.weight: Font.DemiBold
                        font.features: { "tnum": 1 }
                    }
                    MouseArea {
                        id: sma
                        anchors.fill: parent
                        hoverEnabled: true
                        cursorShape: parent.ok ? Qt.PointingHandCursor : Qt.ArrowCursor
                        onClicked: if (parent.ok) { Store.set("timerPick", idle.total); idle.start(idle.total); }
                    }
                }

                // quick presets: one click starts
                Grid {
                    anchors.horizontalCenter: parent.horizontalCenter
                    columns: 4
                    columnSpacing: 10; rowSpacing: 10
                    Repeater {
                        model: [1, 3, 5, 10, 15, 20, 30, 60]
                        delegate: Item {
                            id: pre
                            required property int modelData
                            width: (idle.width - 30) / 4; height: 42
                            scale: pma.pressed ? 0.92 : 1
                            Behavior on scale { SpringAnimation { spring: 6; damping: 0.4; epsilon: 0.002 } }
                            Rectangle { anchors.fill: parent; radius: 21; color: Theme.alpha(Theme.text, pma.containsMouse ? 0.15 : 0.07) }
                            Glass { anchors.fill: parent; radius: 21; rim: 0.8; glow: 0.12; tracker: hh }
                            Text {
                                anchors.centerIn: parent
                                text: pre.modelData >= 60 ? I18n.tr("timer.hours", { n: pre.modelData / 60 }) : I18n.tr("timer.min", { n: pre.modelData })
                                color: Theme.text
                                font.family: Theme.font; font.pixelSize: 14; font.weight: Font.DemiBold
                            }
                            MouseArea {
                                id: pma
                                anchors.fill: parent
                                hoverEnabled: true
                                cursorShape: Qt.PointingHandCursor
                                onClicked: idle.start(pre.modelData * 60)
                            }
                        }
                    }
                }
                ListRow {
                    width: parent.width
                    icon: "\ue492"
                    label: I18n.tr("timer.stopwatch")
                    tracker: hh
                    onClicked: { Timers.startStopwatch(); cc.close(); }
                }
            }
        }

        // ---------- caption: what is under the pointer, else mic use or the date
        Text {
            anchors.horizontalCenter: parent.horizontalCenter
            anchors.bottom: parent.bottom; anchors.bottomMargin: 16
            visible: cc.page === ""
            text: {
                if (cc.hint) return cc.hint;
                if (Audio.micInUse) return I18n.tr("cc.mic", { apps: Audio.micApps.join(", ") });
                const w = Weather.ok ? "  ·  " + Weather.deg(Weather.now.temp) + ", " + Weather.name(Weather.now.code).toLowerCase() : "";
                return I18n.cap(I18n.date(new Date())) + w;
            }
            color: !cc.hint && Audio.micInUse ? Theme.orange : Theme.faint
            font.family: Theme.font; font.pixelSize: 12; font.weight: Font.Medium
            textFormat: Text.PlainText
            opacity: panel.stage
        }
    }
}
