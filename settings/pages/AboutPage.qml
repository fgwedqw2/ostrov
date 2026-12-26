import QtQuick
import Quickshell
import qs.core
import qs.services
import qs.settings

SPage {
    id: pg
    title: I18n.tr("settings.pages.about")
    property bool confirmReset: false
    Timer { id: unconfirm; interval: 4000; onTriggered: pg.confirmReset = false }

    Row {
        spacing: 18
        Rectangle {
            anchors.verticalCenter: parent.verticalCenter
            width: 96; height: 36; radius: 18
            color: "#000000"
            border.width: 1; border.color: Theme.alpha(Theme.text, 0.18)
            Rectangle { x: 70; anchors.verticalCenter: parent.verticalCenter; width: 12; height: 12; radius: 6; color: Theme.a8 }
        }
        Column {
            anchors.verticalCenter: parent.verticalCenter
            Text {
                text: "Ostrov " + App.version
                color: Theme.text
                font.family: Theme.display; font.pixelSize: 20; font.weight: Font.DemiBold
            }
            Text {
                text: I18n.tr("settings.about.tagline")
                color: Theme.dim
                font.family: Theme.font; font.pixelSize: 13
            }
        }
    }

    SSection {
        title: I18n.tr("settings.about.files")
        SRow {
            label: I18n.tr("settings.about.config")
            desc: Paths.config + "/config.json"
            Row {
                spacing: 8
                SButton { label: I18n.tr("settings.about.open"); onClicked: Quickshell.execDetached(["xdg-open", Paths.config + "/config.json"]) }
                SButton { label: I18n.tr("settings.about.folder"); icon: "\ue256"; onClicked: Quickshell.execDetached(["xdg-open", Paths.config]) }
            }
        }
        SRow {
            label: I18n.tr("settings.about.log")
            desc: Paths.cache + "/ostrov.log"
            SButton { label: I18n.tr("settings.about.open"); onClicked: Quickshell.execDetached(["xdg-open", Paths.cache + "/ostrov.log"]) }
        }
    }

    SSection {
        title: "Hyprland"
        SSwitchRow { key: "appearance.hyprRules"; label: I18n.tr("settings.about.rules"); desc: I18n.tr("settings.about.rulesDesc") }
    }

    SSection {
        title: I18n.tr("settings.about.deps")
        footer: I18n.tr("settings.about.depsFooter")
        Item {
            width: parent.width
            height: depFlow.height + 2 * Ui.pad
            Flow {
                id: depFlow
                x: Ui.pad; y: Ui.pad
                width: parent.width - 2 * Ui.pad
                spacing: 8
                Repeater {
                    model: ["cava", "hyprsunset", "pw-play", "paplay", "python3", "busctl", "wpctl", "pavucontrol", "dunstctl", "makoctl", "swaync-client"]
                    delegate: Rectangle {
                        required property string modelData
                        readonly property bool has: Deps.has(modelData)
                        width: dr.width + 20; height: 28; radius: 14
                        color: Ui.field
                        Row {
                            id: dr
                            anchors.centerIn: parent
                            spacing: 6
                            Text {
                                anchors.verticalCenter: parent.verticalCenter
                                text: parent.parent.has ? "\ue182" : "\ue4f6"
                                color: parent.parent.has ? Theme.green : Theme.faint
                                font.family: Theme.iconsBold; font.pixelSize: 11
                            }
                            Text {
                                anchors.verticalCenter: parent.verticalCenter
                                text: modelData
                                color: parent.parent.has ? Theme.text : Theme.faint
                                font.family: "monospace"; font.pixelSize: 12
                            }
                        }
                    }
                }
            }
        }
    }

    SSection {
        title: I18n.tr("settings.about.service")
        SRow {
            label: I18n.tr("settings.about.welcome")
            desc: I18n.tr("settings.about.welcomeDesc")
            SButton { label: I18n.tr("settings.about.welcomeBtn"); icon: "\ue3d0"; onClicked: App.openWelcome() }
        }
        SRow {
            label: I18n.tr("settings.about.restart")
            desc: I18n.tr("settings.about.restartDesc")
            SButton { label: I18n.tr("settings.about.restartBtn"); icon: "\ue094"; onClicked: Quickshell.execDetached([Paths.root + "/bin/ostrov", "restart"]) }
        }
        SRow {
            label: I18n.tr("settings.about.reset")
            desc: I18n.tr("settings.about.resetDesc")
            SButton {
                kind: "danger"
                label: pg.confirmReset ? I18n.tr("settings.about.resetSure") : I18n.tr("settings.about.resetBtn")
                onClicked: {
                    if (!pg.confirmReset) { pg.confirmReset = true; unconfirm.restart(); return; }
                    pg.confirmReset = false;
                    // keep the Dota token: the GSI file in Dota's folder still uses it
                    const token = Config.v.games.token;
                    Config.reset();
                    if (token) Config.set("games.token", token);
                }
            }
        }
    }
}
