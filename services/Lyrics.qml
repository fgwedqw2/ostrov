pragma Singleton
// Synced lyrics from lrclib.net (only the cleaned-up title and artist are sent).
// The title is cleaned of "slowed / remix / by uploader" tags before the search.
// A result has to match the track length within a few seconds; only slowed /
// sped-up uploads get line times stretched (and only when the length ratio
// points the right way). shift() moves lines earlier / later, next() tries the
// next match, reset() goes back. Choices are kept per track (state/lyrics.json).
import QtQuick
import qs.core
import Quickshell
import Quickshell.Io

Singleton {
    id: l

    readonly property bool enabled: Config.v.modules.lyrics && Config.v.modules.music
    readonly property string title: Music.title
    readonly property string artist: Music.artist

    property var lines: []
    property real scale: 1
    property real offset: 0             // seconds; > 0 shows lines earlier
    property var cands: []              // [{ id, lines, ratio, score }], best first
    property var pool: []
    property int idx: 0
    property string hint: ""
    readonly property bool hasLyrics: lines.length > 0
    readonly property string key: (artist + " | " + title).toLowerCase()
    function lineAt(pos) {
        const ls = lines;
        if (!ls.length) return "";
        const p = pos / scale + 0.2 + offset;
        let cur = "";
        for (let i = 0; i < ls.length; i++) {
            if (ls[i].t <= p) cur = ls[i].s; else break;
        }
        return cur;
    }
    readonly property string current: hint !== "" ? hint : lineAt(Music.position)
    Timer { id: hintTimer; interval: 1500; onTriggered: l.hint = "" }
    function showHint(s) { hint = s; hintTimer.restart(); }

    property int attempt: 0             // 0: artist + title, 1: title only, 2: also split "a-b"
    function cleanQuery(t, a) {
        let s = (t ?? "").replace(/[\uD800-\uDFFF]/g, " ").replace(/[\u2600-\u27BF\uFE0F]/g, " ");
        s = s.replace(/[\(\[\{][^\)\]\}]*(slow|sped|speed|reverb|remix|bass|prod|edit|ultra|nightcore|8d|version|lyric|official|audio|video|mix|tiktok)[^\)\]\}]*[\)\]\}]/gi, " ");
        s = s.replace(/\b(ultra |super )?(slowed|sped up|speed up|reverb|nightcore)\b.*$/i, " ");
        s = s.replace(/\bby\s+\S+\s*$/i, " ");
        s = s.replace(/\s[|｜]\s.*$/, " ");
        if (attempt >= 2) s = s.replace(/(\S)[-–—](\S)/g, "$1 $2");
        s = s.replace(/\b(feat|ft)\.?\s/gi, " ").replace(/[\(\)\[\]\{\}|_*"«»]/g, " ");
        if (!/ [-–—] /.test(t ?? "") && a && attempt === 0) {
            const ca = a.replace(/[\uD800-\uDFFF]/g, " ").replace(/\b(official|music|records|topic)\b/gi, " ");
            s = ca + " " + s;
        }
        return s.replace(/ [-–—] /g, " ").replace(/\s+/g, " ").trim();
    }
    function speedKind(t) {
        t = (t ?? "").toLowerCase();
        if (/sped|speed ?up|nightcore/.test(t)) return "fast";
        if (/slow|daycore/.test(t)) return "slow";
        if (/reverb/.test(t)) return "reverb";
        return "";
    }
    function normName(x) {
        return (x ?? "").toLowerCase().replace(/ё/g, "е")
            .replace(/[\(\[\{][^\)\]\}]*[\)\]\}]/g, " ")
            .replace(/\b(feat|ft)\.?\s.*$/i, " ")
            .replace(/[^\p{L}\p{N}]+/gu, " ").replace(/\s+/g, " ").trim();
    }
    // is this lrclib result really our song? (not just a song with the same word)
    function sameSong(r) {
        const keep = attempt; attempt = 2;
        const q = normName(cleanQuery(title, artist));
        attempt = keep;
        const t = normName(r.trackName), a = normName(r.artistName);
        if (!q || !t) return false;
        if (!q.includes(" ")) {
            const ours = normName(artist).split(" ").filter(w => w.length >= 3);
            return t === q && ours.some(w => a.split(" ").includes(w));
        }
        if (t === q || (a + " " + t) === q || (t + " " + a) === q) return true;
        const tq = normName(t.replace(/^.*? [-–—] /, ""));
        if (tq === q) return true;
        if (q.endsWith(" " + t)) {
            const rest = q.slice(0, q.length - t.length - 1).split(" ");
            if (rest.every(w => a.split(" ").includes(w))) return true;
        }
        return t.length >= 8 && q.startsWith(t + " ");
    }
    // score lrclib results (lower is better), keep only plausible ones
    function rank(arr) {
        const L = Music.length, kind = speedKind(title), out = [];
        const remix = /\b(remix|rmx|bootleg|flip|mashup|edit|cover|live)\b/i.test(title);
        arr.forEach((r, i) => {
            if (!r || !r.syncedLyrics || !sameSong(r)) return;
            const d = r.duration || 0;
            const base = { id: r.id ?? i, lines: r.syncedLyrics, ratio: 1 };
            if (L <= 0 || d <= 0) { out.push(Object.assign(base, { score: 200 + i })); return; }
            const diff = Math.abs(L - d), ratio = L / d;
            if (diff <= Math.max(3, L * 0.02)) { out.push(Object.assign(base, { score: diff + i * 0.3 })); return; }
            if (kind !== "") {
                const ok = kind === "fast" ? ratio >= 0.6 && ratio <= 0.97
                         : kind === "slow" ? ratio >= 1.03 && ratio <= 1.7
                         : ratio >= 0.97 && ratio <= 1.7;
                if (ok) {
                    out.push(Object.assign(base, { ratio: ratio, score: 50 + i + (speedKind(r.trackName) !== "" ? 20 : 0) }));
                    return;
                }
            }
            if (diff <= 12) { out.push(Object.assign(base, { score: 100 + diff + i * 0.3 })); return; }
            if (!remix && ratio >= 0.75 && ratio <= 1.35)
                out.push(Object.assign(base, { ratio: ratio, score: 150 + Math.abs(Math.log(ratio)) * 100 + i * 0.3 }));
        });
        return out;
    }

    Timer { id: delay; interval: 1200; onTriggered: l.fetch() }
    onTitleChanged: {
        lines = []; scale = 1; attempt = 0; offset = 0;
        cands = []; pool = []; idx = 0; hint = "";
        if (title !== "" && enabled) delay.restart();
    }
    property bool busy: false
    function fetch() {
        if (title === "" || busy || !enabled) return;
        // not a song: video files, voice messages ("today at 10:33 PM", artist "/")
        if (/\.(mp4|mkv|webm|mov|avi|ogg|oga|opus|m4a|wav)$/i.test(title)) return;
        if (/^[\s\/\-]*$/.test(artist) && /\d{1,2}:\d{2}/.test(title)) return;
        const forTitle = title;
        const x = new XMLHttpRequest();
        x.onreadystatechange = () => {
            if (x.readyState !== XMLHttpRequest.DONE) return;
            l.busy = false;
            if (l.title !== forTitle) return;
            l.got(x.status === 200 ? x.responseText : "[]");
        };
        x.open("GET", "https://lrclib.net/api/search?q=" + encodeURIComponent(cleanQuery(title, artist)));
        x.setRequestHeader("Lrclib-Client", "Ostrov " + App.version + " (Quickshell)");
        busy = true;
        x.send();
    }
    function got(txt) {
        let arr = null;
        try { arr = JSON.parse(txt); } catch (e) { }
        if (!Array.isArray(arr)) arr = [];
        const all = pool.concat(rank(arr).map(c => Object.assign(c, { score: c.score + attempt * 0.5 })));
        all.sort((a, b) => a.score - b.score);
        const seen = {}, merged = [];
        for (const c of all) { if (seen[c.id]) continue; seen[c.id] = true; merged.push(c); }
        // nothing that matches the length well: also search by the title alone
        if (!merged.length || merged[0].score >= 100) {
            const before = cleanQuery(title, artist);
            for (let t = attempt + 1; t <= 2; t++) {
                attempt = t;
                if (cleanQuery(title, artist) !== before) { pool = merged; fetch(); return; }
            }
        }
        pool = [];
        if (!merged.length) return;
        cands = merged.slice(0, 8);
        const saved = store[key];
        let i = 0;
        if (saved) {
            const j = cands.findIndex(c => c.id === saved.id);
            if (j >= 0) i = j;
        }
        offset = saved ? (saved.off ?? 0) : 0;
        apply(i);
    }
    function apply(i) {
        const c = cands[i];
        if (!c) return;
        const out = [];
        for (const line of c.lines.split("\n")) {
            const mt = line.match(/^\[(\d+):(\d+(?:\.\d+)?)\]\s*(.*)$/);
            if (mt) out.push({ t: parseInt(mt[1]) * 60 + parseFloat(mt[2]), s: mt[3].trim() });
        }
        out.sort((a, b) => a.t - b.t);
        idx = i;
        scale = c.ratio;
        lines = out;
    }
    function fmtOffset() {
        const o = offset;
        if (Math.abs(o) < 0.01) return I18n.tr("lyrics.noShift");
        const n = Math.abs(o).toFixed(2).replace(/0$/, "");
        return I18n.tr(o > 0 ? "lyrics.earlier" : "lyrics.later", { n: I18n.lang === "ru" ? n.replace(".", ",") : n });
    }
    function shift(d) {
        if (!hasLyrics) return;
        offset = Math.max(-30, Math.min(30, Math.round((offset + d) * 100) / 100));
        showHint(fmtOffset());
        save();
    }
    function next() {
        if (!hasLyrics) return;
        if (cands.length < 2) { showHint(I18n.tr("lyrics.noOther")); return; }
        apply((idx + 1) % cands.length);
        showHint(I18n.tr("lyrics.variant", { i: idx + 1, n: cands.length }));
        save();
    }
    function reset() {
        if (!hasLyrics) return;
        offset = 0;
        apply(0);
        showHint(I18n.tr("lyrics.reset"));
        save();
    }

    // per-track choice and shift
    property var store: ({})
    FileView {
        id: storeFile
        path: Paths.state + "/lyrics.json"
        preload: true
        printErrors: false
        onLoaded: { try { l.store = JSON.parse(text()) || {}; } catch (e) { l.store = {}; } }
    }
    function save() {
        const s = Object.assign({}, store);
        const c = cands[idx];
        if (Math.abs(offset) < 0.01 && idx === 0) delete s[key];
        else s[key] = { off: offset, id: c ? c.id : 0, at: Date.now() };
        const keys = Object.keys(s);
        if (keys.length > 400) {
            keys.sort((a, b) => (s[a].at ?? 0) - (s[b].at ?? 0));
            for (const k of keys.slice(0, keys.length - 400)) delete s[k];
        }
        store = s;
        storeFile.setText(JSON.stringify(s, null, 1) + "\n");
    }
}
