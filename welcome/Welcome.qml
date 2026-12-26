// First-run window: language, theme, city, notifications, Hyprland autostart + hotkeys.
// Opens by itself when there was no config.json at start; again with `ostrov welcome`.
// Every choice is saved at once, so closing the window midway keeps what was picked.
import QtQuick
import Quickshell
import Quickshell.Io
import qs.core
import qs.services
import qs.settings

FloatingWindow {
    id: win
    title: "Ostrov — " + I18n.tr("welcome.title")
    implicitWidth: 720
    implicitHeight: 560
    minimumSize: Qt.size(640, 500)
    color: Ui.bg

    signal finished()
    readonly property var steps: [hello, look, weather, notifs, hypr, done]
    property int step: 0
    readonly property bool last: step === steps.length - 1

    // a notification source picked here starts after a restart (as on the settings page)
    readonly property bool restartNeeded: {
        const want = Config.v.notifications.backend;
        if (Notifs.backend === "") return false;
        if (want === "server") return Notifs.backend !== "server";
        if (want === "monitor") return Notifs.backend !== "monitor" && Deps.has("busctl");
        return false;
    }
    function finish(openSettings) {
        if (openSettings) App.openSettings("general");
        if (restartNeeded) Quickshell.execDetached([Paths.root + "/bin/ostrov", "restart"]);
        finished();
    }

    // everything on screen sits in one item (the window's own content item cannot be grabbed for screenshots)
    Rectangle {
        id: body
        anchors.fill: parent
        color: Ui.bg

        // ------------------------------------------------------------------ progress dots
        Row {
            anchors.horizontalCenter: parent.horizontalCenter
            y: 20
            spacing: 6
            Repeater {
                model: win.steps.length
                Rectangle {
                    required property int index
                    width: index === win.step ? 22 : 8; height: 8; radius: 4
                    color: index <= win.step ? Ui.accent : Theme.alpha(Theme.text, 0.14)
                    Behavior on width { NumberAnimation { duration: 180; easing.type: Easing.OutCubic } }
                }
            }
        }

        // ------------------------------------------------------------------ the step
        Loader {
            id: page
            x: 8; y: 30                         // SPage adds its own 28 px margin
            width: parent.width - 16
            height: parent.height - y - bar.height
            sourceComponent: win.steps[win.step]
            onSourceComponentChanged: fade.restart()
            NumberAnimation { id: fade; target: page; property: "opacity"; from: 0; to: 1; duration: 160; easing.type: Easing.OutCubic }
        }

        // ------------------------------------------------------------------ buttons
        Item {
            id: bar
            anchors.bottom: parent.bottom
            width: parent.width; height: 72
            Rectangle { width: parent.width; height: 1; color: Ui.line }
            Text {
                visible: !win.last
                x: 36; anchors.verticalCenter: parent.verticalCenter
                text: I18n.tr("welcome.skip")
                color: skipMa.containsMouse ? Theme.text : Theme.faint
                font.family: Theme.font; font.pixelSize: 13
                MouseArea {
                    id: skipMa
                    anchors.fill: parent; anchors.margins: -6
                    hoverEnabled: true
                    cursorShape: Qt.PointingHandCursor
                    onClicked: win.step = win.steps.length - 1
                }
            }
            Row {
                anchors.right: parent.right; anchors.rightMargin: 36
                anchors.verticalCenter: parent.verticalCenter
                spacing: 10
                SButton { visible: win.step > 0 && !win.last; label: I18n.tr("welcome.back"); onClicked: win.step-- }
                SButton { visible: win.last; label: I18n.tr("welcome.openSettings"); icon: "\ue270"; onClicked: win.finish(true) }
                SButton {
                    kind: "primary"
                    label: win.last ? I18n.tr("welcome.finish") : I18n.tr("welcome.next")
                    icon: win.last ? "\ue182" : "\ue13a"
                    onClicked: win.last ? win.finish(false) : win.step++
                }
            }
        }
    }

    // a line of text under a step's title
    component Lead: Text {
        width: parent ? parent.width : 400
        color: Theme.dim
        font.family: Theme.font; font.pixelSize: 14
        lineHeight: 1.25
        wrapMode: Text.Wrap
    }
    // an icon on the right of a row
    component RowIcon: Text {
        property bool good: true
        color: good ? Theme.a8 : Theme.orange
        font.family: Theme.icons; font.pixelSize: 18
    }

    // ------------------------------------------------------------------ 1. hello + language
    Component {
        id: hello
        SPage {
            title: I18n.tr("welcome.hello.title")
            Lead { text: I18n.tr("welcome.hello.text") }
            // a little island to show what it is
            Item {
                width: parent.width; height: 84
                Rectangle {
                    anchors.centerIn: parent
                    width: 300; height: 52; radius: 26
                    color: "#000000"
                    border.width: 1; border.color: Theme.alpha(Theme.text, 0.16)
                    Rectangle {
                        x: 9; anchors.verticalCenter: parent.verticalCenter
                        width: 34; height: 34; radius: 10
                        gradient: Gradient {
                            orientation: Gradient.Horizontal
                            GradientStop { position: 0; color: Theme.a6 }
                            GradientStop { position: 1; color: Theme.a9 }
                        }
                    }
                    Column {
                        x: 54; anchors.verticalCenter: parent.verticalCenter
                        Text { text: "Ostrov"; color: "#ffffff"; font.family: Theme.display; font.pixelSize: 15; font.weight: Font.DemiBold }
                        Text { text: I18n.tr("welcome.hello.pill"); color: Qt.rgba(1, 1, 1, 0.55); font.family: Theme.font; font.pixelSize: 12 }
                    }
                    Row {
                        anchors.right: parent.right; anchors.rightMargin: 18
                        anchors.verticalCenter: parent.verticalCenter
                        spacing: 3
                        Repeater {
                            model: [10, 18, 8, 15, 11]
                            Rectangle { required property int modelData; anchors.verticalCenter: parent.verticalCenter; width: 3; height: modelData; radius: 1.5; color: Theme.a8 }
                        }
                    }
                }
            }
            SSection {
                SSegRow {
                    key: "language"
                    label: I18n.tr("settings.general.languageLabel")
                    options: [
                        { value: "auto", label: I18n.tr("settings.general.langAuto") },
                        { value: "ru", label: "Русский" },
                        { value: "en", label: "English" }
                    ]
                }
            }
        }
    }

    // ------------------------------------------------------------------ 2. theme
    Component {
        id: look
        SPage {
            title: I18n.tr("welcome.look.title")
            Lead { text: I18n.tr("welcome.look.text") }
            SSection {
                footer: Config.v.appearance.theme === "auto" ? I18n.tr("settings.appearance.autoNow", { name: I18n.tr("themes." + Theme.source) }) : ""
                ThemeGrid {}
            }
            SSection {
                SSliderRow {
                    key: "appearance.opacity"
                    label: I18n.tr("settings.appearance.opacity")
                    desc: I18n.tr("settings.appearance.opacityDesc")
                    from: 20; to: 100; suffix: "%"
                }
            }
        }
    }

    // ------------------------------------------------------------------ 3. weather
    Component {
        id: weather
        SPage {
            id: wp
            readonly property var cfg: Config.v.weather
            title: I18n.tr("welcome.weather.title")
            Lead { text: I18n.tr("welcome.weather.text") }
            SSection {
                SSwitchRow { key: "modules.weather"; label: I18n.tr("settings.weather.on"); desc: I18n.tr("settings.weather.onDesc") }
                SRow {
                    enabled: Config.v.modules.weather
                    opacity: enabled ? 1 : 0.45
                    label: wp.cfg.city || I18n.tr("settings.weather.noCity")
                    desc: wp.cfg.lat !== null
                          ? (Weather.ok ? Weather.deg(Weather.now.temp) + ", " + Weather.name(Weather.now.code).toLowerCase() : wp.cfg.lat.toFixed(2) + ", " + wp.cfg.lon.toFixed(2))
                          : I18n.tr("settings.weather.noCityDesc")
                    RowIcon { text: "\ue316"; good: wp.cfg.lat !== null; color: good ? Theme.a8 : Theme.faint }
                }
                SRow {
                    enabled: Config.v.modules.weather
                    opacity: enabled ? 1 : 0.45
                    stacked: true
                    label: I18n.tr("settings.weather.search")
                    CitySearch { fieldWidth: 280 }
                }
            }
        }
    }

    // ------------------------------------------------------------------ 4. notifications
    Component {
        id: notifs
        SPage {
            title: I18n.tr("welcome.notif.title")
            Lead { text: I18n.tr("welcome.notif.text") }
            SSection {
                footer: (Notifs.backend === "server" ? I18n.tr("settings.notif.nowServer")
                         : Notifs.backend === "monitor" ? I18n.tr("settings.notif.nowMonitor", { app: Notifs.daemon || "?" }) : "")
                        + (win.restartNeeded ? "  " + I18n.tr("welcome.notif.later") : "")
                SSwitchRow { key: "modules.notifications"; label: I18n.tr("settings.notif.on"); desc: I18n.tr("settings.notif.onDesc") }
                SSegRow {
                    key: "notifications.backend"
                    label: I18n.tr("settings.notif.backend")
                    desc: I18n.tr("settings.notif.backendDesc")
                    options: [
                        { value: "auto", label: I18n.tr("settings.notif.auto") },
                        { value: "server", label: I18n.tr("settings.notif.server") },
                        { value: "monitor", label: I18n.tr("settings.notif.monitor") }
                    ]
                }
            }
            SSection {
                SRow {
                    label: I18n.tr("settings.notif.sample")
                    SButton { label: I18n.tr("settings.notif.sampleBtn"); onClicked: Notifs.sample() }
                }
            }
        }
    }

    // ------------------------------------------------------------------ 5. Hyprland
    Component {
        id: hypr
        SPage {
            id: hp
            title: I18n.tr("welcome.hypr.title")
            property string file: ""
            property string phase: "checking"       // checking | absent | added | adding | failed
            property var results: []                // [{ kind: "autostart" | "bind" | "skipped" | "backup", keys, file }]

            function parse(text) {
                const out = [];
                for (const line of text.split("\n")) {
                    const m = line.match(/^(\S+)\s*(.*)$/);
                    if (!m) continue;
                    const k = m[1], rest = m[2];
                    if (k === "file") hp.file = rest;
                    else if (k === "added" && rest === "autostart") out.push({ kind: "autostart" });
                    else if (k === "added" && rest.startsWith("bind ")) out.push({ kind: "bind", keys: rest.slice(5) });
                    else if (k === "skipped") out.push({ kind: "skipped", keys: rest.replace(/^bind /, "") });
                    else if (k === "backup") out.push({ kind: "backup", file: rest });
                    else if (k === "added" || k === "exists") hp.phase = "added";
                    else if (k === "absent") hp.phase = "absent";
                }
                return out;
            }
            Process {
                running: true
                command: ["sh", "-c", '"$1/tools/hypr-setup.sh" status', "sh", Paths.root]
                stdout: StdioCollector { onStreamFinished: hp.parse(text) }
            }
            // the `ostrov` on PATH if it is this install (nicer in the config), else this folder's launcher
            Process {
                id: addProc
                command: ["sh", "-c",
                    'r="$1"; c="$(command -v ostrov)"; '
                    + 'if [ -n "$c" ] && [ "$(readlink -f "$c")" = "$(readlink -f "$r/bin/ostrov")" ]; then l="$c"; else l="$r/bin/ostrov"; fi; '
                    + 'exec "$r/tools/hypr-setup.sh" add "$l"', "sh", Paths.root]
                stdout: StdioCollector {
                    onStreamFinished: {
                        hp.results = hp.parse(text);
                        hp.phase = hp.results.some(r => r.kind === "autostart") || text.indexOf("exists") >= 0 ? "added" : "failed";
                    }
                }
            }

            Lead { text: I18n.tr("welcome.hypr.text") }
            SSection {
                SRow {
                    label: I18n.tr("welcome.hypr." + (hp.phase === "failed" ? "absent" : hp.phase))
                    desc: hp.phase === "failed" ? I18n.tr("welcome.hypr.failed") : hp.file.replace(Paths.home, "~")
                    // a Row, not the bare slot: hidden items still count in the slot's size
                    Row {
                        RowIcon { visible: hp.phase === "added"; text: "\ue184" }
                        SButton {
                            visible: hp.phase === "absent" || hp.phase === "adding"
                            kind: "primary"
                            label: I18n.tr(hp.phase === "adding" ? "welcome.hypr.adding" : "welcome.hypr.addBtn")
                            busy: hp.phase === "adding"
                            onClicked: { hp.phase = "adding"; addProc.running = true; }
                        }
                    }
                }
                Repeater {
                    model: hp.results
                    SRow {
                        required property var modelData
                        label: modelData.kind === "autostart" ? I18n.tr("welcome.hypr.autostart")
                             : modelData.kind === "bind" ? I18n.tr(modelData.keys.indexOf("SHIFT") >= 0 ? "welcome.hypr.bindCc" : "welcome.hypr.bindPlayer", { keys: modelData.keys.replace(/\+/g, " + ") })
                             : modelData.kind === "skipped" ? modelData.keys.replace(/\+/g, " + ")
                             : I18n.tr("welcome.hypr.backup", { file: (modelData.file ?? "").replace(Paths.home, "~") })
                        desc: modelData.kind === "skipped" ? I18n.tr("welcome.hypr.skipped", { keys: modelData.keys.replace(/\+/g, " + ") }) : ""
                        RowIcon {
                            visible: modelData.kind !== "backup"
                            good: modelData.kind !== "skipped"
                            text: good ? "\ue184" : "\ue4e0"
                        }
                    }
                }
            }
            SSection {
                SRow { label: I18n.tr("welcome.hypr.mouse"); desc: I18n.tr("welcome.hypr.mouseText"); RowIcon { text: "\ue7c8" } }
            }
        }
    }

    // ------------------------------------------------------------------ 6. done
    Component {
        id: done
        SPage {
            title: I18n.tr("welcome.done.title")
            Lead { text: I18n.tr("welcome.done.text") }
            SSection {
                footer: I18n.tr("welcome.done.again")
                SRow { label: I18n.tr("welcome.done.hover"); desc: I18n.tr("welcome.done.hoverDesc"); RowIcon { text: "\ue340" } }
                SRow { label: I18n.tr("welcome.done.right"); desc: I18n.tr("welcome.done.rightDesc"); RowIcon { text: "\ue7c8" } }
                SRow { label: I18n.tr("welcome.done.gear"); desc: I18n.tr("welcome.done.gearDesc"); RowIcon { text: "\ue270" } }
            }
        }
    }
}
