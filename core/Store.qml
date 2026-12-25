pragma Singleton
// Small things remembered between runs (not settings): ~/.local/state/ostrov/state.json
import QtQuick
import Quickshell
import Quickshell.Io

Singleton {
    id: s
    property var v: ({})
    function get(key, fallback) { return v[key] ?? fallback; }
    function set(key, value) {
        const n = Object.assign({}, v);
        n[key] = value;
        v = n;
        saveTimer.restart();
    }
    Timer { id: saveTimer; interval: 200; onTriggered: file.setText(JSON.stringify(s.v, null, 1) + "\n") }
    FileView {
        id: file
        path: Paths.state + "/state.json"
        blockLoading: true
        printErrors: false
        onLoaded: { try { s.v = JSON.parse(text()) || {}; } catch (e) { s.v = {}; } }
    }
}
