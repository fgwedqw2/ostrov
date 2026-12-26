#!/usr/bin/env python3
"""Game State Integration (Dota 2, Counter-Strike 2) -> Ostrov.

Both games post their state to http://127.0.0.1:PORT/ (gamestate_integration_ostrov.cfg, written by
gsi-setup.sh); provider.appid tells them apart (570 Dota 2, 730 CS2).
This prints one JSON line per change on stdout; the island reads them.
  Dota 2: {"t":"live", ...}     a match is on (hero, K/D/A, clock, respawn...)
          {"t":"idle"}          menu / no match
          {"t":"end", ...}      match finished (once per match), with today's record
          {"t":"today", ...}    today's record (on start)
  CS2:    {"t":"cs.live", ...}  map, score, K/D/A, round phase, bomb...
          {"t":"cs.idle"} {"t":"cs.end", ...} {"t":"cs.today", ...}  as above
Finished matches are kept in $OSTROV_STATE/dota.json and cs2.json.
Settings come from the environment: OSTROV_GSI_PORT, OSTROV_GSI_TOKEN, OSTROV_STATE, OSTROV_CACHE.
Only listens on localhost and only accepts posts with our token.
"""
import json
import os
import sys
import threading
import time
import urllib.request
from datetime import datetime, timedelta
from http.server import BaseHTTPRequestHandler, HTTPServer

HOME = os.path.expanduser("~")
PORT = int(os.environ.get("OSTROV_GSI_PORT") or 53742)
TOKEN = os.environ.get("OSTROV_GSI_TOKEN", "")
STATE_DIR = os.environ.get("OSTROV_STATE") or os.path.join(HOME, ".local/state/ostrov")
CACHE_DIR = os.environ.get("OSTROV_CACHE") or os.path.join(HOME, ".cache/ostrov")
DEBUG = bool(os.environ.get("OSTROV_GSI_DEBUG"))  # keep the last post in $OSTROV_CACHE/gsi-last.json
STATE = os.path.join(STATE_DIR, "dota.json")
HEROES = os.path.join(CACHE_DIR, "heroes")
CDN = "https://cdn.cloudflare.steamstatic.com/apps/dota2/images/dota_react/heroes/{}.png"

NAMES = {
    "antimage": "Anti-Mage", "abyssal_underlord": "Underlord", "centaur": "Centaur Warrunner",
    "doom_bringer": "Doom", "furion": "Nature's Prophet", "life_stealer": "Lifestealer",
    "magnataur": "Magnus", "necrolyte": "Necrophos", "nevermore": "Shadow Fiend",
    "obsidian_destroyer": "Outworld Destroyer", "queenofpain": "Queen of Pain",
    "rattletrap": "Clockwerk", "shredder": "Timbersaw", "skeleton_king": "Wraith King",
    "treant": "Treant Protector", "wisp": "Io", "windrunner": "Windranger", "zuus": "Zeus",
    "vengefulspirit": "Vengeful Spirit", "keeper_of_the_light": "Keeper of the Light",
}

lock = threading.Lock()
last_line = {}      # game -> the last line printed
match = {}          # current Dota match: id, max clock, last player/hero data
cs = {}             # current CS2 match
fetching = set()


def emit(obj):
    line = json.dumps(obj, ensure_ascii=False, separators=(",", ":"))
    game = "cs" if obj.get("t", "").startswith("cs.") else "dota"
    with lock:
        if line == last_line.get(game):
            return
        last_line[game] = line
        try:
            sys.stdout.write(line + "\n")
            sys.stdout.flush()
        except (BrokenPipeError, ValueError):
            os._exit(0)                     # Ostrov is gone: free the port


def hero_name(short):
    if short in NAMES:
        return NAMES[short]
    words = short.split("_")
    return " ".join(w if w in ("of", "the") else w.capitalize() for w in words)


def hero_img(short, on_ready):
    """Local path of the hero picture (downloaded once from Valve's CDN), or ''."""
    if not short or "/" in short or ".." in short:
        return ""
    path = os.path.join(HEROES, short + ".png")
    if os.path.exists(path):
        return path
    if short not in fetching:
        fetching.add(short)

        def get():
            try:
                os.makedirs(HEROES, exist_ok=True)
                req = urllib.request.Request(CDN.format(short), headers={"User-Agent": "ostrov"})
                with urllib.request.urlopen(req, timeout=10) as r:
                    data = r.read(2_000_000)
                if data[:8] == b"\x89PNG\r\n\x1a\n":
                    tmp = path + ".part"
                    with open(tmp, "wb") as f:
                        f.write(data)
                    os.replace(tmp, path)
                    on_ready()
            except Exception:
                pass

        threading.Thread(target=get, daemon=True).start()
    return ""


def game_day(ts):
    # a gaming "day" runs 06:00 -> 06:00, so late-night matches count for that evening
    return (datetime.fromtimestamp(ts) - timedelta(hours=6)).date()


class Record:
    """Finished matches of one game, for today's wins and losses."""

    def __init__(self, name):
        self.path = os.path.join(STATE_DIR, name)

    def load(self):
        try:
            with open(self.path) as f:
                d = json.load(f)
            return d if isinstance(d.get("matches"), list) else {"matches": []}
        except Exception:
            return {"matches": []}

    def today(self, d=None):
        d = d or self.load()
        day = game_day(time.time())
        ms = [m for m in d["matches"] if game_day(m.get("ts", 0)) == day and m.get("win") is not None]
        wins = sum(1 for m in ms if m.get("win"))
        losses = sum(1 for m in ms if not m.get("win") and not m.get("draw"))
        return {"games": len(ms), "wins": wins, "losses": losses}

    def add(self, m):
        d = self.load()
        if any(x.get("id") == m["id"] for x in d["matches"]):
            return None
        d["matches"].append(m)
        d["matches"] = d["matches"][-300:]
        os.makedirs(os.path.dirname(self.path), exist_ok=True)
        tmp = self.path + ".part"
        with open(tmp, "w") as f:
            json.dump(d, f, ensure_ascii=False, indent=1)
        os.replace(tmp, self.path)
        return self.today(d)


DOTA = Record("dota.json")
CS = Record("cs2.json")


LIVE_STATES = {"DOTA_GAMERULES_STATE_PRE_GAME", "DOTA_GAMERULES_STATE_GAME_IN_PROGRESS"}


def handle(d):
    m = d.get("map") or {}
    p = d.get("player") or {}
    h = d.get("hero") or {}
    state = m.get("game_state", "")
    # spectating / menu / no hero: nothing to show
    if not m or "kills" not in p or p.get("activity") == "menu":
        emit({"t": "idle"})
        return
    mid = str(m.get("matchid", ""))
    if match.get("id") != mid or (match.get("done") and state in LIVE_STATES):
        match.clear()
        match["id"] = mid
    clock = int(m.get("clock_time", 0) or 0)
    match["clock"] = max(match.get("clock", 0), clock)
    short = (h.get("name") or "").removeprefix("npc_dota_hero_")
    if short:
        match["hero"] = short
    short = match.get("hero", "")
    img = hero_img(short, lambda: handle(d))
    team = p.get("team_name", "")
    stats = {
        "hero": short, "name": hero_name(short) if short else "", "img": img,
        "k": p.get("kills", 0), "d": p.get("deaths", 0), "a": p.get("assists", 0),
        "lh": p.get("last_hits", 0), "dn": p.get("denies", 0),
        "gpm": p.get("gpm", 0), "xpm": p.get("xpm", 0), "lvl": h.get("level", 0),
    }

    win_team = m.get("win_team", "none")
    if state == "DOTA_GAMERULES_STATE_POST_GAME" and win_team in ("radiant", "dire") and team:
        if not match.get("done"):
            match["done"] = True
            res = {"id": mid, "ts": int(time.time()), "win": win_team == team,
                   "dur": match["clock"], **{k: v for k, v in stats.items() if k != "img"}}
            t = DOTA.add(res) if mid and mid != "0" else DOTA.today()
            emit({"t": "end", **res, "img": img, "today": t or DOTA.today()})
        return
    if state not in LIVE_STATES:
        emit({"t": "idle"})
        return
    roshan(d, m, clock)
    emit({
        "t": "live", **stats, "clock": clock, "team": team,
        "rk": match.get("rk"), "rt": match.get("rt", ""), "ak": match.get("ak"),
        "alive": bool(h.get("alive", True)), "resp": int(h.get("respawn_seconds", 0) or 0),
        "paused": bool(m.get("paused", False)),
        "rs": m.get("radiant_score", 0), "ds": m.get("dire_score", 0),
    })


# chat-message events (event_type "generic_event") -> the names older builds sent
GENERIC = {"CHAT_MESSAGE_ROSHAN_KILL": "roshan_killed", "CHAT_MESSAGE_AEGIS": "aegis_picked_up",
           "CHAT_MESSAGE_AEGIS_STOLEN": "aegis_picked_up", "CHAT_MESSAGE_DENIED_AEGIS": "aegis_denied"}
ROSH_MAX = 660    # Roshan comes back 8..11 min after he dies
AEGIS = 300       # the Aegis lasts 5 min


def roshan(d, m, clock):
    """Roshan / Aegis from Dota's event feed; times kept on the match clock."""
    offset = int(m.get("game_time", clock) or clock) - clock
    events = d.get("events") or []
    seen = match.setdefault("seen", set())
    for ev in events if isinstance(events, list) else []:
        kind = ev.get("event_type", "")
        extra = {}
        if kind == "generic_event":
            # current builds wrap chat messages: {"type": "CHAT_MESSAGE_ROSHAN_KILL", "playerid1": 2, ...}
            try:
                extra = json.loads(ev.get("data") or "{}")
            except ValueError:
                extra = {}
            kind = GENERIC.get(extra.get("type", ""), "")
        key = (kind, ev.get("game_time"))
        if key in seen:
            continue
        seen.add(key)
        at = int(ev.get("game_time", 0) or 0) - offset
        if kind == "roshan_killed":
            match["rk"] = at
            match["rt"] = ev.get("killed_by_team", "") or ev.get("team", "") \
                or {2: "radiant", 3: "dire"}.get(extra.get("playerid1"), "")
        elif kind == "aegis_picked_up":
            match["ak"] = at
        elif kind == "aegis_denied":
            match["ak"] = None
    # if Dota tells us Roshan's state directly (newer builds / spectators), trust it
    rs = m.get("roshan_state") or (d.get("roshan") or {}).get("state")
    if rs == "alive" or (d.get("roshan") or {}).get("alive") is True:
        match["rk"] = None
    if match.get("rk") is not None and clock > match["rk"] + ROSH_MAX:
        match["rk"] = None
    if match.get("ak") is not None and clock > match["ak"] + AEGIS:
        match["ak"] = None
    # keep what Dota sends about Roshan, to check the format after a real match
    info = {"events": events, "roshan": d.get("roshan"),
            "map": {k: v for k, v in m.items() if "rosh" in k}}
    if events or d.get("roshan") or info["map"]:
        line = json.dumps(info, ensure_ascii=False)
        if line != match.get("roshlog"):
            match["roshlog"] = line
            try:
                with open(os.path.join(CACHE_DIR, "gsi-roshan.json"), "w") as f:
                    f.write(line + "\n")
            except OSError:
                pass


# ---------------------------------------------------------------------------------------- CS2
BOMB = 40.0                                  # seconds from plant to explosion (mp_c4timer)
NO_TEAMS = {"deathmatch", "gungameprogressive", "gungametrbomb", "training", "custom", "survival"}
MAPS = {"dust2": "Dust II", "de_dust2": "Dust II"}


def map_name(raw):
    """de_mirage -> Mirage, workshop/123/aim_map -> Aim Map."""
    raw = raw.rsplit("/", 1)[-1]
    if raw in MAPS:
        return MAPS[raw]
    for pre in ("de_", "cs_", "ar_", "dm_", "gd_", "dz_"):
        if raw.startswith(pre):
            raw = raw[len(pre):]
            break
    return MAPS.get(raw) or " ".join(w.capitalize() for w in raw.split("_") if w)


def cs_handle(d):
    m = d.get("map") or {}
    p = d.get("player") or {}
    me = str((d.get("provider") or {}).get("steamid", ""))
    if not m:                                # main menu
        emit({"t": "cs.idle"})
        return
    name = str(m.get("name", ""))
    mode = str(m.get("mode", ""))
    phase = m.get("phase", "")
    ct = int((m.get("team_ct") or {}).get("score", 0) or 0)
    t = int((m.get("team_t") or {}).get("score", 0) or 0)
    rnd = int(m.get("round", 0) or 0)
    now = time.time()
    # a new match: another map, or a fresh start on the same one after the last ended
    fresh = phase == "warmup" or (rnd == 0 and ct == 0 and t == 0)
    if cs.get("map") != name or (cs.get("done") and phase != "gameover" and fresh):
        cs.clear()
        cs.update(map=name, start=now, id=f"{name}-{int(now)}")
    if phase in ("warmup", "live", "intermission"):
        cs["seen"] = True                    # never record a match we only saw the end of
    # "player" is whoever the camera follows: our own numbers only when it is us
    if p and str(p.get("steamid", "")) == me:
        st = p.get("state") or {}
        ms = p.get("match_stats") or {}
        if p.get("team") in ("CT", "T"):
            cs["team"] = p["team"]
        cs.update(k=ms.get("kills", 0), d=ms.get("deaths", 0), a=ms.get("assists", 0),
                  mvps=ms.get("mvps", 0), score=ms.get("score", 0),
                  hp=int(st.get("health", 0) or 0), money=int(st.get("money", 0) or 0))
        cs["alive"] = cs["hp"] > 0
    elif p:
        cs["alive"] = False                  # watching someone else: we are dead
    team = cs.get("team", "")
    if not team:                             # spectating a match we don't play in
        emit({"t": "cs.idle"})
        return
    us, them = (ct, t) if team == "CT" else (t, ct)
    stats = {"map": name, "name": map_name(name), "mode": mode, "team": team, "us": us, "them": them,
             "k": cs.get("k", 0), "d": cs.get("d", 0), "a": cs.get("a", 0),
             "mvps": cs.get("mvps", 0), "score": cs.get("score", 0)}

    if phase == "gameover":
        if not cs.get("done") and cs.get("seen"):
            cs["done"] = True
            teams = mode not in NO_TEAMS
            res = {"id": cs["id"], "ts": int(now), "dur": int(now - cs["start"]), **stats,
                   "win": (us > them) if teams else None, "draw": teams and us == them}
            emit({"t": "cs.end", **res, "today": CS.add(res) or CS.today()})
        return

    r = d.get("round") or {}
    bomb = r.get("bomb", "")
    if bomb == "planted":
        if not cs.get("boom"):
            left = BOMB
            pc = d.get("phase_countdowns") or {}
            if pc.get("phase") == "bomb":
                try:
                    left = max(0.0, min(BOMB, float(pc.get("phase_ends_in"))))
                except (TypeError, ValueError):
                    pass
            cs["boom"] = round(now + left, 1)
    else:
        cs["boom"] = None
    emit({"t": "cs.live", **stats, "phase": phase, "rphase": r.get("phase", ""), "rw": r.get("win_team", ""),
          "bomb": bomb, "boom": cs.get("boom"), "alive": cs.get("alive", True),
          "hp": cs.get("hp", 0), "money": cs.get("money", 0)})


def route(d):
    appid = (d.get("provider") or {}).get("appid")
    if appid == 730:
        cs_handle(d)
    else:
        handle(d)


class Handler(BaseHTTPRequestHandler):
    def do_POST(self):
        try:
            n = min(int(self.headers.get("Content-Length", 0)), 4_000_000)
            d = json.loads(self.rfile.read(n) or b"{}")
            if (d.get("auth") or {}).get("token") == TOKEN:
                d.pop("auth", None)
                if DEBUG:
                    appid = (d.get("provider") or {}).get("appid")
                    with open(os.path.join(CACHE_DIR, f"gsi-last-{appid}.json"), "w") as f:
                        json.dump(d, f, ensure_ascii=False, indent=1)
                route(d)
        except Exception as e:
            print("gsi:", e, file=sys.stderr)
        self.send_response(200)
        self.send_header("Content-Length", "0")
        self.end_headers()

    def log_message(self, *a):
        pass


def watch_parent():
    """Exit when Ostrov exits, even if it was killed: never keep the port."""
    parent = os.getppid()
    while os.getppid() == parent:
        time.sleep(2)
    os._exit(0)


if __name__ == "__main__":
    threading.Thread(target=watch_parent, daemon=True).start()
    emit({"t": "today", **DOTA.today()})
    emit({"t": "cs.today", **CS.today()})
    if not TOKEN:
        sys.exit("gsi: OSTROV_GSI_TOKEN is not set")
    HTTPServer(("127.0.0.1", PORT), Handler).serve_forever()
