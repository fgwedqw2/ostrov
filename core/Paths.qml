pragma Singleton
// Where Ostrov keeps its files (XDG):
//   config  ~/.config/ostrov        config.json (settings), themes/*.json
//   state   ~/.local/state/ostrov   state.json, lyrics.json, dota.json
//   cache   ~/.cache/ostrov         hero pictures, notification images
import QtQuick
import Quickshell

Singleton {
    readonly property string home: Quickshell.env("HOME")
    readonly property string config: (Quickshell.env("XDG_CONFIG_HOME") || home + "/.config") + "/ostrov"
    readonly property string state: (Quickshell.env("XDG_STATE_HOME") || home + "/.local/state") + "/ostrov"
    readonly property string cache: (Quickshell.env("XDG_CACHE_HOME") || home + "/.cache") + "/ostrov"
    readonly property string root: Quickshell.shellDir
    function asset(p) { return root + "/assets/" + p; }
    function tool(p) { return root + "/tools/" + p; }

    Component.onCompleted: Quickshell.execDetached(["mkdir", "-p", config, state, cache])
}
