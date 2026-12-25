# Ostrov

[Русский](README.md) · **English**

A Dynamic-Island-style status pill for **Hyprland**, built with [Quickshell](https://quickshell.org).

> Work in progress. No installer or AUR package yet.

## Features

- **Music**: the current track, cover art, controls, a cava visualizer, and synced lyrics from lrclib (in the island or on the desktop)
- **Notifications and OSD**: notifications show up in the island, plus a volume OSD and do-not-disturb
- **Weather and timer**: current weather from Open-Meteo, timers and a stopwatch
- **Control Center**: player, toggles and sliders (volume, brightness, night light)
- **Games**: Dota 2 (via Game State Integration) and a game mode
- **Seasonal effects**: garland, snow and confetti (auto / always / off)
- **Settings app**: 11 pages, live edits, Russian and English

## Requirements

- Hyprland
- Quickshell 0.3 or newer
- Optional: `cava`, `python3`, `wpctl`, `pw-play` or `paplay`, `hyprsunset`, `busctl`; for notification monitor mode, `dunstctl`, `makoctl` or `swaync-client`

## Run

```sh
git clone https://github.com/fgwedqw2/ostrov ~/projects/ostrov
~/projects/ostrov/bin/ostrov start
```

| Command | What it does |
|---|---|
| `ostrov start` / `stop` / `restart` | run in the background, restarted if it crashes |
| `ostrov toggle` | open or close the player |
| `ostrov call controlCenter` | open the Control Center |
| `ostrov settings [page]` | open the settings window |
| `ostrov run` | run in the foreground, log to the terminal |
| `ostrov log` | follow the log |

Settings are stored in `~/.config/ostrov/config.json`.

## Privacy

Weather sends coordinates (and the city name, when you search for one) to Open-Meteo. Lyrics send the cleaned track title and artist to lrclib. Nothing else leaves your machine.

## License

GPL-3.0-or-later, see [LICENSE](LICENSE).
Bundled fonts: Inter (SIL OFL 1.1, [assets/fonts/LICENSE-Inter.txt](assets/fonts/LICENSE-Inter.txt)) and Phosphor Icons (MIT, [assets/fonts/LICENSE-Phosphor.txt](assets/fonts/LICENSE-Phosphor.txt)).
