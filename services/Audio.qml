pragma Singleton
// Output volume (PipeWire default sink) and which apps use the microphone.
import QtQuick
import qs.core
import Quickshell
import Quickshell.Services.Pipewire

Singleton {
    id: a

    PwObjectTracker { objects: [Pipewire.defaultAudioSink] }
    readonly property var sink: Pipewire.defaultAudioSink
    readonly property real volume: sink?.audio?.volume ?? 0
    readonly property bool muted: sink?.audio?.muted ?? false
    signal changed()                    // volume or mute changed (for the OSD)
    onVolumeChanged: if (App.ready) changed()
    onMutedChanged: if (App.ready) changed()

    function setVolume(v) {
        if (!sink?.audio) return;
        sink.audio.muted = false;
        sink.audio.volume = Math.max(0, Math.min(1, v));
    }
    function nudge(up) { setVolume(Math.round((volume + (up ? 0.05 : -0.05)) * 20) / 20); }
    readonly property string glyph: muted || volume <= 0.001 ? "\ue45c" : volume < 0.34 ? "\ue44e" : volume < 0.67 ? "\ue44c" : "\ue44a"

    // audio outputs (for the picker)
    readonly property var sinks: Pipewire.nodes.values.filter(n => !n.isStream && n.isSink && n.audio)
    PwObjectTracker { objects: a.sinks }
    function sinkName(n) {
        const id = ((n?.name ?? "") + " " + (n?.description ?? "")).toLowerCase();
        if (/hdmi|displayport/.test(id)) return I18n.tr("cc.hdmi");
        if (/built-in|analog-stereo|pci-0000_00_1b/.test(id) && !/usb|bluez/.test(id)) return I18n.tr("cc.builtin");
        const d = n?.description || n?.nickname || n?.name || "";
        return d.replace(/\s*\((IEC958|HDMI|Analog)[^)]*\)/i, "").replace(/ (Digital|Analog) Stereo.*$/i, "").trim();
    }
    function sinkIcon(n) {
        const s = ((n?.name ?? "") + " " + (n?.description ?? "")).toLowerCase();
        if (/headset|headphone|bluez|airpods|buds/.test(s)) return "\ue2a6";
        if (/hdmi|displayport|monitor/.test(s)) return "\ue32e";
        return "\ue44a";
    }
    function useSink(n) { Pipewire.preferredDefaultAudioSink = n; }

    // microphone: capture streams (Discord, browser...), minus visualisers and meters
    readonly property bool micEnabled: Config.v.modules.mic
    readonly property var inStreams: micEnabled ? Pipewire.nodes.values.filter(n => n.isStream) : []
    PwObjectTracker { objects: a.inStreams }
    readonly property var micApps: {
        const out = [];
        for (const n of inStreams) {
            const p = n.properties ?? {};
            if (p["media.class"] !== "Stream/Input/Audio") continue;
            const app = p["application.name"] || n.nickname || n.name || "";
            const all = app + " " + (p["application.process.binary"] ?? "") + " " + (p["media.name"] ?? "") + " " + (n.name ?? "");
            if (/cava|quickshell|pavucontrol|peak detect|easyeffects/i.test(all)) continue;
            if (!out.includes(app)) out.push(app);
        }
        return out;
    }
    readonly property bool micInUse: micApps.length > 0
}
