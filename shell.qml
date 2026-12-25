// Ostrov: a Dynamic Island for Hyprland.
// Pages: clock and weather · track · player with lyrics · volume · notifications
//        · timer · Dota 2 live match, pops and result.
// Run with bin/ostrov (or: quickshell -p <this folder>). Settings: ~/.config/ostrov/config.json
//@ pragma UseQApplication
import QtQuick
import Quickshell
import qs.core
import qs.services
import qs.island
import qs.panels
import qs.effects
import qs.settings

ShellRoot {
    // ids differ from the property names on purpose: in "cc: cc" the right side would be the property itself
    Island { id: islandWin; cc: ccWin }
    ControlCenter { id: ccWin; island: islandWin }
    DesktopLyrics { island: islandWin }
    Halo { island: islandWin }
    Snow { island: islandWin }

    // settings window: created when asked for, gone when closed
    LazyLoader {
        id: settingsLoader
        Settings { onClosed: settingsLoader.active = false }
    }
    Connections {
        target: App
        function onSettingsRequested() {
            if (settingsLoader.active) Hypr.focusTitle(Hypr.settingsTitle);
            else settingsLoader.active = true;
        }
    }

    // services that nothing on screen reads at start still have to run
    readonly property var keep: [Deps, Display, Notifs, Dota, Weather, Timers]
    Connections {
        target: App
        function onReadyChanged() { console.info("ostrov", App.version, "on", Hypr.screen?.name ?? "?", "lang", I18n.lang, "theme", Theme.source); }
    }
}
