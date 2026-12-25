import QtQuick
import Quickshell
import qs.core
import qs.services
import qs.settings

SPage {
    id: pg
    title: I18n.tr("settings.pages.notifications")
    readonly property var cfg: Config.v.notifications
    readonly property bool on: Config.v.modules.notifications

    SSection {
        SSwitchRow { key: "modules.notifications"; label: I18n.tr("settings.notif.on"); desc: I18n.tr("settings.notif.onDesc") }
        SRow {
            enabled: Notifs.dndAvailable
            label: I18n.tr("settings.notif.dnd")
            desc: Notifs.dndAvailable ? I18n.tr("settings.notif.dndDesc") : I18n.tr("settings.notif.dndNo", { app: Notifs.daemon || "?" })
            SSwitch { checked: Notifs.dnd; enabled: Notifs.dndAvailable; onToggled: Notifs.toggleDnd() }
        }
    }

    SSection {
        title: I18n.tr("settings.notif.source")
        footer: (Notifs.backend === "server" ? I18n.tr("settings.notif.nowServer")
                 : Notifs.backend === "monitor" ? I18n.tr("settings.notif.nowMonitor", { app: Notifs.daemon || "?" }) : "")
                + (pg.pending ? "  " + I18n.tr("settings.notif.restartNeeded") : "")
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
        SRow {
            visible: pg.pending
            label: I18n.tr("settings.notif.applyNow")
            SButton { label: I18n.tr("settings.about.restart"); kind: "primary"; onClicked: Quickshell.execDetached([Paths.root + "/bin/ostrov", "restart"]) }
        }
    }
    // the backend is picked at start; a different choice waits for a restart
    readonly property bool pending: {
        const want = cfg.backend;
        if (Notifs.backend === "") return false;
        if (want === "server") return Notifs.backend !== "server";
        if (want === "monitor") return Notifs.backend !== "monitor" && Deps.has("busctl");
        return false;
    }

    SSection {
        title: I18n.tr("settings.notif.look")
        enabled: pg.on
        opacity: enabled ? 1 : 0.45
        SSwitchRow { key: "notifications.avatars"; label: I18n.tr("settings.notif.avatars") }
        SSwitchRow { key: "notifications.clickToFocus"; label: I18n.tr("settings.notif.click"); desc: I18n.tr("settings.notif.clickDesc") }
        SSwitchRow { key: "notifications.gameDnd"; label: I18n.tr("settings.notif.game"); desc: I18n.tr("settings.notif.gameDesc") }
        SSliderRow { key: "notifications.timeout"; label: I18n.tr("settings.notif.timeout"); from: 2; to: 15; format: v => I18n.tr("settings.notif.seconds", { n: Math.round(v) }) }
        SRow {
            label: I18n.tr("settings.notif.sample")
            SButton { label: I18n.tr("settings.notif.sampleBtn"); icon: "\ue0ce"; onClicked: Notifs.sample(I18n.tr("settings.notif.sampleTitle"), I18n.tr("settings.notif.sampleBody")) }
        }
    }

    SSection {
        title: I18n.tr("settings.notif.block")
        enabled: pg.on
        opacity: enabled ? 1 : 0.45
        footer: I18n.tr("settings.notif.blockFooter")
        Item {
            width: parent.width
            height: blockCol.height + 2 * Ui.pad
            Column {
                id: blockCol
                x: Ui.pad; y: Ui.pad
                width: parent.width - 2 * Ui.pad
                spacing: 12
                Text {
                    visible: pg.cfg.blocklist.length === 0
                    text: I18n.tr("settings.notif.blockEmpty")
                    color: Theme.faint
                    font.family: Theme.font; font.pixelSize: 13
                }
                Flow {
                    width: parent.width
                    spacing: 8
                    visible: pg.cfg.blocklist.length > 0
                    Repeater {
                        model: pg.cfg.blocklist
                        SChip {
                            required property string modelData
                            label: modelData; mark: "x"
                            onClicked: Config.set("notifications.blocklist", pg.cfg.blocklist.filter(a => a !== modelData))
                        }
                    }
                }
                Row {
                    spacing: 8
                    STextField {
                        id: addField
                        width: 240
                        placeholder: I18n.tr("settings.notif.blockAdd")
                        onAccepted: t => pg.block(t)
                    }
                    SButton { label: I18n.tr("settings.notif.blockBtn"); enabled: addField.text.trim() !== ""; onClicked: pg.block(addField.text) }
                }
                Column {
                    width: parent.width
                    spacing: 8
                    visible: pg.recent.length > 0
                    Text {
                        text: I18n.tr("settings.notif.recent")
                        color: Theme.dim
                        font.family: Theme.font; font.pixelSize: 12
                    }
                    Flow {
                        width: parent.width
                        spacing: 8
                        Repeater {
                            model: pg.recent
                            SChip { required property string modelData; label: modelData; mark: "+"; onClicked: pg.block(modelData) }
                        }
                    }
                }
            }
        }
    }
    readonly property var recent: Notifs.recentApps.filter(a => !cfg.blocklist.some(b => b.toLowerCase() === a.toLowerCase()))
    function block(name) {
        name = name.trim();
        if (!name || cfg.blocklist.some(b => b.toLowerCase() === name.toLowerCase())) return;
        Config.set("notifications.blocklist", cfg.blocklist.concat([name]));
        addField.text = "";
    }
}
