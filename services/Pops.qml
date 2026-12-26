pragma Singleton
// Short pop-ups in the island: { icon (glyph, "" = picture), image, color, title, sub }.
// Game pops (respawn, Roshan, bomb, rounds...) win while a match is on; others (weather,
// "while you were playing") wait their turn.
import QtQuick
import qs.core
import Quickshell

Singleton {
    id: p
    property var game: null
    property var other: null
    readonly property var active: game && (Dota.live || Cs2.live) ? game : other
    Timer { id: gameTimer; interval: 4200; onTriggered: p.game = null }
    Timer { id: otherTimer; interval: 6000; onTriggered: p.other = null }
    function showGame(x) { game = x; gameTimer.restart(); }
    function show(x) { other = x; otherTimer.restart(); }
    function dismiss() { if (active === game) game = null; else other = null; }
}
