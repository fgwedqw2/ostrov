pragma Singleton
// Shared app state: startup grace (no pop-ups for what was already there at launch),
// the version, and the request to open the settings window (shell.qml opens it).
import QtQuick
import Quickshell

Singleton {
    id: app
    readonly property string version: "0.1.0"
    property bool ready: false
    Timer { interval: 1500; running: true; onTriggered: app.ready = true }

    property string settingsPage: "general"
    signal settingsRequested()
    function openSettings(page) {
        if (page) settingsPage = page;
        settingsRequested();
    }
}
