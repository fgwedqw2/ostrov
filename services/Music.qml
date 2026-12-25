pragma Singleton
// Now playing (MPRIS), the cover colour, and audio levels for the bars (cava,
// or a calm stand-in when cava is not installed).
import QtQuick
import qs.core
import Quickshell
import Quickshell.Io
import Quickshell.Services.Mpris

Singleton {
    id: m

    readonly property bool enabled: Config.v.modules.music
    readonly property MprisPlayer player: {
        if (!enabled) return null;
        const ps = Mpris.players.values;
        let fallback = null;
        for (let i = 0; i < ps.length; i++) {
            if (ps[i].isPlaying && ps[i].trackTitle) return ps[i];
            if (!fallback && ps[i].trackTitle) fallback = ps[i];
        }
        return fallback;
    }
    readonly property bool live: player !== null && (player.trackTitle ?? "") !== ""

    // What is shown. Kept for a moment when the player vanishes (browsers drop off
    // MPRIS for a second between tracks), so nothing flickers.
    property string title: ""
    property string artist: ""
    property string art: ""
    property string source: ""
    property bool playing: false
    readonly property bool hasMusic: title !== "" && (live || grace.running)
    signal trackChanged()
    signal gone()

    function snapshot() {
        if (!live) {
            if (title !== "" && !grace.running) grace.restart();
            playing = false;
            return;
        }
        grace.stop();
        const t = player.trackTitle;
        if (t !== title) {
            const hadTrack = title !== "";
            title = t;
            if (hadTrack || App.ready) trackChanged();
        }
        artist = player.trackArtist ?? "";
        art = player.trackArtUrl ?? "";
        playing = player.isPlaying;
        const id = player.identity ?? "";
        source = /soundcloud/i.test(id + " " + (player.trackArtUrl ?? "")) ? "SoundCloud" : id;
    }
    onLiveChanged: snapshot()
    onPlayerChanged: snapshot()
    Connections {
        target: m.player
        function onTrackTitleChanged() { m.snapshot(); }
        function onTrackArtistChanged() { m.snapshot(); }
        function onTrackArtUrlChanged() { m.snapshot(); }
        function onIsPlayingChanged() { m.snapshot(); }
    }
    Timer {
        id: grace
        interval: 3000
        onTriggered: if (!m.live) { m.title = ""; m.artist = ""; m.art = ""; m.gone(); }
    }
    Component.onCompleted: snapshot()

    function toggle() { player?.togglePlaying(); }
    function next() { player?.next(); }
    function previous() { player?.previous(); }
    function seek(sec) { if (player && length > 0) player.position = sec; }

    // ------------------------------------------------------------------ position
    // MPRIS position is polled only while someone shows it (the player page, lyrics)
    readonly property real length: player?.length ?? 0
    readonly property real position: player?.position ?? 0
    property bool positionWanted: false
    Timer {
        interval: Lyrics.hasLyrics ? 100 : 500; repeat: true
        running: m.playing && !Hypr.gameMode
            && (m.positionWanted || (Config.v.modules.desktopLyrics && Lyrics.hasLyrics))
        onTriggered: m.player?.positionChanged()
    }
    function fmt(s) {
        s = Math.max(0, Math.floor(s));
        return Math.floor(s / 60) + ":" + String(s % 60).padStart(2, "0");
    }

    // ------------------------------------------------------------------ cover colour
    ColorQuantizer { id: quant; source: m.art; depth: 3; rescaleSize: 48 }
    readonly property color coverColor: {
        const cols = quant.colors;
        let best = null, score = -1;
        for (let i = 0; i < cols.length; i++) {
            const c = cols[i];
            const sc = c.hsvSaturation * 0.75 + c.hsvValue * 0.25 - (c.hsvValue < 0.22 ? 1 : 0);
            if (sc > score) { score = sc; best = c; }
        }
        if (!best) return Theme.a7;
        const c = Qt.hsva(best.hsvHue, Math.min(0.7, Math.max(0.35, best.hsvSaturation)), Math.max(0.82, best.hsvValue), 1);
        return Theme.mix(c, Theme.a7, 0.25);
    }
    property color accent: Config.v.appearance.accentFromCover ? coverColor : Theme.a7
    Behavior on accent { ColorAnimation { duration: 600 } }

    // ------------------------------------------------------------------ audio levels
    property bool barsWanted: false          // set by the island while bars are on screen
    property var levels: []
    readonly property bool levelsOn: playing && hasMusic && barsWanted && !Hypr.gameMode
    Process {
        id: cava
        command: ["cava", "-p", Paths.tool("cava.conf")]
        running: m.levelsOn && Deps.has("cava")
        onRunningChanged: if (!running) m.levels = []
        stdout: SplitParser {
            onRead: data => {
                const parts = data.split(";");
                const out = [];
                for (let i = 0; i < parts.length; i++) if (parts[i] !== "") out.push(parseInt(parts[i]) / 100);
                m.levels = out;
            }
        }
    }
    // no cava: a slow, soft wobble so the bars still look alive
    Timer {
        interval: 140; repeat: true
        running: m.levelsOn && Deps.ready && !Deps.has("cava")
        onRunningChanged: if (!running) m.levels = []
        property real ph: 0
        onTriggered: {
            ph += 0.55;
            const out = [];
            for (let i = 0; i < 8; i++)
                out.push(0.28 + 0.22 * Math.sin(ph + i * 1.3) + 0.14 * Math.sin(ph * 1.9 + i * 0.7) + Math.random() * 0.12);
            m.levels = out;
        }
    }
}
