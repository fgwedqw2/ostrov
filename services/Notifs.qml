pragma Singleton
// Notifications in the island. Two ways to get them (notifications.backend):
//   server   Ostrov is the notification daemon itself (no dunst / mako needed)
//   monitor  another daemon stays in charge; the island shows a copy (needs busctl)
//   auto     monitor if a daemon is already running at start, else server
// Do Not Disturb: Ostrov's own in server mode; dunst's or swaync's when that is
// the daemon. During a Dota 2 or CS2 match (notifications.gameDnd) pop-ups wait, and when
// you are back the island says how many came in.
import QtQuick
import qs.core
import Quickshell
import Quickshell.Io
import Quickshell.Services.Notifications

Singleton {
    id: n

    readonly property var cfg: Config.v.notifications
    readonly property bool enabled: Config.v.modules.notifications
    property string backend: ""             // "server" | "monitor" | "" (deciding / none)
    property string daemon: ""              // the other daemon in monitor mode: dunst, mako, swaync...
    property var current: null              // { id, app, summary, body, image, icon, urgency, ref }
    signal arrived()

    // ------------------------------------------------------------------ which backend
    Process {
        id: ownerProbe
        running: true
        command: ["sh", "-c", "command -v busctl >/dev/null || { echo none; exit; }; busctl --user status org.freedesktop.Notifications 2>/dev/null | sed -n 's/^Comm=//p' | head -1"]
        stdout: StdioCollector {
            onStreamFinished: {
                const owner = text.trim();
                const want = n.cfg.backend;
                const canMonitor = owner !== "none";
                if (want === "server" || (want === "auto" && (owner === "" || owner === "none")) || (want === "monitor" && !canMonitor))
                    n.backend = "server";
                else
                    n.backend = "monitor";
                n.daemon = n.backend === "monitor" ? owner : "";
                console.info("ostrov: notifications:", n.backend, n.daemon ? "(" + n.daemon + ")" : "");
                n.restoreDaemonPause();
            }
        }
    }

    // ------------------------------------------------------------------ server
    Loader {
        active: n.backend === "server"
        sourceComponent: NotificationServer {
            keepOnReload: false
            bodySupported: true
            bodyMarkupSupported: false
            actionsSupported: true
            imageSupported: true
            persistenceSupported: true
            onNotification: notif => {
                notif.tracked = true;
                n.incoming({
                    id: Date.now(), app: notif.appName, summary: n.clean(notif.summary), body: n.clean(notif.body),
                    image: notif.image || "", icon: n.iconFor("", notif.appIcon, notif.desktopEntry || notif.appName),
                    urgency: notif.urgency === NotificationUrgency.Critical ? 2 : notif.urgency === NotificationUrgency.Low ? 0 : 1,
                    ref: notif
                });
            }
        }
    }

    // ------------------------------------------------------------------ monitor (copy of what another daemon gets)
    Process {
        id: watch
        running: n.backend === "monitor" && !n.watchCooling
        command: ["busctl", "--user", "monitor", "--json=short", "--match",
                  "type=method_call,interface=org.freedesktop.Notifications,member=Notify"]
        stdout: SplitParser { onRead: data => n.onBus(data) }
        onExited: if (n.backend === "monitor") { n.watchCooling = true; watchRestart.restart(); }
    }
    property bool watchCooling: false
    Timer { id: watchRestart; interval: 3000; onTriggered: n.watchCooling = false }
    function onBus(line) {
        let d;
        try { d = JSON.parse(line).payload.data; } catch (e) { return; }
        const hints = d[6] ?? {};
        const urgency = hints.urgency?.data ?? 1;
        if (urgency >= 2) return;                   // critical ones stay with the daemon
        const img = hints["image-path"]?.data ?? hints["image_path"]?.data ?? "";
        const raw = hints["image-data"]?.data ?? hints["image_data"]?.data ?? hints["icon_data"]?.data ?? null;
        const pic = img.startsWith("file://") ? img : img.startsWith("/") ? "file://" + img : "";
        const x = { id: Date.now(), app: d[0] ?? "", summary: clean(d[3]), body: clean(d[4]), urgency: urgency,
                    image: pic, icon: iconFor("", d[2], d[0]) || (pic ? "" : iconFor(img, "", "")) };
        if (!pic && Array.isArray(raw) && raw.length === 7 && cfg.avatars && Deps.has("python3")) {
            imgIn.setText(JSON.stringify(raw));
            imgProc.out = Paths.cache + "/notif-" + x.id + ".png";
            imgProc.forId = x.id;
            imgProc.running = true;
        }
        incoming(x);
    }
    // raw image-data -> PNG (tools/notif-img.py), swapped in when ready
    FileView { id: imgIn; path: Paths.cache + "/notif-in.json"; blockWrites: true; printErrors: false }
    Process {
        id: imgProc
        property string out: ""
        property real forId: 0
        command: ["python3", "-I", Paths.tool("notif-img.py"), Paths.cache + "/notif-in.json", out]
        onExited: code => {
            if (code !== 0) return;
            const add = x => x && x.id === forId ? Object.assign({}, x, { image: "file://" + out }) : x;
            n.pending = add(n.pending);
            n.current = add(n.current);
        }
    }

    // ------------------------------------------------------------------ incoming -> shown
    property var pending: null
    function incoming(x) {
        remember(x.app);
        if (!enabled || !x.summary) { done(x); return; }
        if ((cfg.blocklist ?? []).some(b => b && (x.app ?? "").toLowerCase() === String(b).toLowerCase())) { done(x); return; }
        if (!cfg.avatars) x.image = "";
        if (x.urgency < 2 && (dnd || gameHold)) {
            if (gameHold || backend === "server") held++;
            done(x);
            return;
        }
        if (backend === "monitor" && daemon === "dunst") {
            // dunst paused by you (its own DND): stay quiet too
            pending = x;
            dunstPaused.running = true;
            return;
        }
        show(x);
    }
    Process {
        id: dunstPaused
        command: ["dunstctl", "is-paused"]
        stdout: StdioCollector {
            onStreamFinished: {
                if (text.trim() !== "true" && n.pending) n.show(n.pending);
                n.pending = null;
            }
        }
    }
    // apps seen lately, for the block list in settings (newest first, 12 kept)
    property var recentApps: Store.get("recentApps", [])
    function remember(app) {
        if (!app || recentApps[0] === app) return;
        recentApps = [app].concat(recentApps.filter(a => a !== app)).slice(0, 12);
        Store.set("recentApps", recentApps);
    }
    function show(x) {
        if (current && current.ref && current.ref !== x.ref) done(current);
        current = x;
        arrived();
    }
    // the island is done with it
    function done(x) {
        if (x?.ref && backend === "server") { try { x.ref.expire(); } catch (e) {} }
    }
    function close() { done(current); current = null; }
    // settings: show a sample without going through any daemon
    function sample(title, body) { show({ id: Date.now(), app: "Ostrov", summary: title, body: body, image: "", icon: "", urgency: 1 }); }
    // click: run the notification's default action if it has one, else bring its app up
    function activate() {
        const x = current;
        if (!x) return;
        const act = x.ref?.actions?.find(a => a.identifier === "default");
        if (act) act.invoke();
        else if (cfg.clickToFocus) Hypr.focusApp(x.app);
        close();
    }
    readonly property int timeoutMs: (current?.urgency ?? 1) >= 2 ? 15000 : Math.max(2, cfg.timeout) * 1000

    // ------------------------------------------------------------------ helpers
    function iconFor(img, icon, app) {
        for (const s of [img, icon]) {
            if (!s) continue;
            if (s.startsWith("file://") || s.startsWith("image://")) return s;
            if (s.startsWith("/")) return "file://" + s;
            const p = Quickshell.iconPath(s, true);
            if (p) return p;
        }
        if (!app) return "";
        const p = Quickshell.iconPath(app.toLowerCase(), true);
        if (p) return p;
        // "AyuGram Desktop" -> its .desktop entry -> com.ayugram.desktop
        const lower = app.toLowerCase();
        const e = DesktopEntries.applications.values.find(x => (x.name ?? "").toLowerCase() === lower)
               ?? DesktopEntries.heuristicLookup(app);
        return e?.icon ? Quickshell.iconPath(e.icon, true) : "";
    }
    function clean(s) { return (s ?? "").replace(/<[^>]*>/g, "").replace(/\s+/g, " ").trim(); }

    // ------------------------------------------------------------------ Do Not Disturb
    property bool ownDnd: Store.get("dnd", false)
    property bool daemonDnd: false
    readonly property bool dnd: backend === "server" ? ownDnd : daemonDnd
    readonly property bool dndAvailable: backend === "server" || daemon === "dunst" || daemon === "swaync"
    function refreshDnd() {
        if (daemon === "dunst") dndProbe.command = ["dunstctl", "is-paused"];
        else if (daemon === "swaync") dndProbe.command = ["swaync-client", "-D"];
        else return;
        dndProbe.running = true;
    }
    Process {
        id: dndProbe
        stdout: StdioCollector { onStreamFinished: n.daemonDnd = text.trim() === "true" }
    }
    function toggleDnd() {
        if (backend === "server") {
            ownDnd = !ownDnd;
            Store.set("dnd", ownDnd);
            if (!ownDnd) releaseHeld();
        } else if (daemon === "dunst") {
            Quickshell.execDetached(["dunstctl", "set-paused", "toggle"]);
            daemonDnd = !daemonDnd;
        } else if (daemon === "swaync") {
            Quickshell.execDetached(["swaync-client", "-d"]);
            daemonDnd = !daemonDnd;
        }
    }

    // ------------------------------------------------------------------ hold during a match
    property int held: 0
    readonly property bool gameHold: cfg.gameDnd && (Dota.live || Cs2.live)
    property bool dunstPausedByUs: false
    readonly property string pauseFlag: Paths.cache + "/dnd-by-ostrov"
    onGameHoldChanged: {
        if (gameHold && daemon === "dunst") pauseDunst.running = true;
    }
    Process {
        id: pauseDunst
        command: ["sh", "-c", "[ \"$(dunstctl is-paused)\" = false ] && dunstctl set-paused true && touch \"$1\" && echo paused", "sh", n.pauseFlag]
        stdout: StdioCollector { onStreamFinished: if (text.trim() === "paused") n.dunstPausedByUs = true }
    }
    // called by the island once it is in view again after the match
    function releaseHeld() {
        if (gameHold) return;
        if (dunstPausedByUs) {
            dunstPausedByUs = false;
            unpauseDunst.running = true;
            return;
        }
        if (held > 0 && !dnd) {
            const k = held;
            held = 0;
            Pops.show({ icon: "\ue0ce", color: Theme.a8, title: I18n.tr("notif.whileAway"), sub: I18n.tr("notif.count", { n: k }) });
        }
    }
    Process {
        id: unpauseDunst
        command: ["sh", "-c", "n=$(dunstctl count waiting); dunstctl set-paused false; rm -f \"$1\"; echo $n", "sh", n.pauseFlag]
        stdout: StdioCollector {
            onStreamFinished: {
                n.held = Math.max(n.held, parseInt(text.trim()) || 0);   // dunst kept the same ones
                n.releaseHeld();
            }
        }
    }
    // Ostrov went away mid-match last time (crash, logout): give dunst its pop-ups back
    function restoreDaemonPause() {
        if (daemon === "dunst") Quickshell.execDetached(["sh", "-c", "[ -f \"$1\" ] && dunstctl set-paused false; rm -f \"$1\"", "sh", pauseFlag]);
        refreshDnd();
    }
}
