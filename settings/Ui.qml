pragma Singleton
// Look of the settings window, from the island's theme.
import QtQuick
import Quickshell
import qs.core

Singleton {
    function lum(c) { c = Qt.color(c); return 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b; }
    readonly property bool light: lum(Theme.bg) > 0.5
    readonly property color bg: Theme.mix(Theme.bg, light ? "#ffffff" : "#000000", 0.18)
    readonly property color side: Theme.mix(bg, Theme.text, 0.035)
    readonly property color card: Theme.mix(bg, Theme.text, 0.06)
    readonly property color field: Theme.mix(bg, Theme.text, 0.1)
    readonly property color line: Theme.alpha(Theme.text, 0.08)
    readonly property color hover: Theme.alpha(Theme.text, 0.06)
    readonly property color accent: Theme.a7
    readonly property color accentText: lum(accent) > 0.6 ? "#16161a" : "#ffffff"
    readonly property color link: Theme.a9
    readonly property color danger: Theme.red
    readonly property int radius: 14
    readonly property int pad: 16
}
