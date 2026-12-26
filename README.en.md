<p align="center">
  <img src="docs/images/banner.webp" alt="Ostrov" width="100%">
</p>

<p align="center">
  <a href="README.md">Русский</a> · <b>English</b>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Hyprland-only-58E1FF?style=flat-square&logo=hyprland&logoColor=white" alt="Hyprland">
  <img src="https://img.shields.io/badge/Quickshell-0.3%2B-8f6bff?style=flat-square" alt="Quickshell 0.3+">
  <img src="https://img.shields.io/badge/Windows-beta-0078D4?style=flat-square" alt="Windows: beta">
  <img src="https://img.shields.io/badge/license-GPL--3.0-blue?style=flat-square" alt="GPL-3.0">
  <img src="https://img.shields.io/badge/status-work_in_progress-orange?style=flat-square" alt="work in progress">
</p>

<p align="center">
  <img src="docs/images/island.gif" alt="The island expanding into the player" width="600">
</p>

**Ostrov** (Russian for "island") is a status pill for the top bar of Hyprland, in the spirit of the iPhone's Dynamic Island. Most of the time it is a small capsule with the current track. When something happens, it expands to show what matters right now: a notification, a timer, the weather, the volume or a Dota 2 match. Hover it to get the player; right-click it for the Control Center.

Everything is set up in a settings window: theme, what to show, where notifications come from, effects. Changes apply instantly, no restart needed.

> [!NOTE]
> Work in progress. There is no installer or AUR package yet; they will come before the release.
> The screenshots show the Russian interface; English is built in and follows your system language.

## Screenshots

<table>
  <tr>
    <td align="center"><b>Player</b><br><sub>cover art, seeking, a visualizer in time with the music</sub></td>
    <td align="center"><b>Weather</b><br><sub>now and by the hour, from Open-Meteo</sub></td>
  </tr>
  <tr>
    <td><img src="docs/images/player.webp" alt="Player"></td>
    <td><img src="docs/images/weather.webp" alt="Weather"></td>
  </tr>
  <tr>
    <td align="center"><b>Notification</b><br><sub>app, title and body right in the capsule</sub></td>
    <td align="center"><b>Timer</b><br><sub>pause or reset in one click, a chime at the end</sub></td>
  </tr>
  <tr>
    <td><img src="docs/images/notification.webp" alt="Notification"></td>
    <td><img src="docs/images/timer.webp" alt="Timer"></td>
  </tr>
  <tr>
    <td align="center"><b>Collapsed</b><br><sub>the current track and a holiday garland</sub></td>
    <td align="center"><b>Timer in the background</b><br><sub>a ring next to the capsule while it counts down</sub></td>
  </tr>
  <tr>
    <td><img src="docs/images/compact.webp" alt="Collapsed"></td>
    <td><img src="docs/images/compact-timer.webp" alt="Timer in the background"></td>
  </tr>
</table>

## Control Center and settings

<table>
  <tr>
    <td width="36%" valign="top"><img src="docs/images/control-center.webp" alt="Control Center"></td>
    <td valign="top"><img src="docs/images/settings-appearance.webp" alt="Settings: appearance"></td>
  </tr>
</table>

**The Control Center** opens with a right-click on the island or a hotkey. It has the player, volume and brightness sliders, and tiles: do not disturb, notifications, audio output, night light, timer, game mode, desktop lyrics, seasonal effects, theme and more. The gear opens the settings.

**Settings** has 11 pages: general, appearance, island, music, notifications, weather, timer and sounds, screen, effects, games, about. Every option is explained in plain words.

<details>
<summary><b>More settings pages</b></summary>
<br>
<table>
  <tr>
    <td><img src="docs/images/settings-island.webp" alt="Island"></td>
    <td><img src="docs/images/settings-music.webp" alt="Music"></td>
  </tr>
  <tr>
    <td><img src="docs/images/settings-notifications.webp" alt="Notifications"></td>
    <td><img src="docs/images/settings-effects.webp" alt="Effects"></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><img src="docs/images/settings-games.webp" alt="Games" width="50%"></td>
  </tr>
</table>
</details>

## Features

### 🎵 Music
- Works with any MPRIS player: Spotify, a browser, mpv and others.
- On a track change the island shows the cover and title for a couple of seconds.
- Synced lyrics from [lrclib.net](https://lrclib.net): in the player, or in large lines on the desktop like Apple Music. Scroll over a line to shift the lyrics if they lag.
- A `cava` visualizer and a soft glow under the island in the cover's colour.
- Scroll over the island to change the volume; middle-click to pause.

### 🔔 Notifications
- Avatar, app, title and body right in the capsule. A click opens the app or runs the notification's action.
- Two modes: Ostrov receives notifications itself, or shows a copy from dunst, mako or swaync if one is already running. It picks the right one by default.
- Do not disturb, an app blocklist, and quiet during games: while a match is on, notifications pile up and the island tells you how many came in afterwards.

### 🔊 Indicators
- A volume bar instead of the system popup.
- An EN / RU bubble when you switch the keyboard layout.
- An orange dot while an app is using the microphone.

### ⛅ Weather and timer
- Weather from Open-Meteo, no sign-up or API key: city search, hourly forecast, a morning card, rain and snow warnings, a live background in the card.
- A timer and a stopwatch with short sounds. Start them from the Control Center or with `ostrov call timer 5`.

### 🎮 Games
- Dota 2 via Game State Integration: hero, K/D/A, game time, Roshan and Aegis timers, the match result and your score for the day.
- Counter-Strike 2 the same way: side, score, K/D/A, money during buy time, health, the bomb timer, round and match results, your score for the day.
- Ostrov writes the integration files for both games itself, into every Steam library it finds.
- Confetti after a win.
- The island hides behind fullscreen windows and in game mode.

### ✨ Effects and themes
- A garland under the island and snow on an empty desktop. The "auto" mode turns them on from 15 December to 10 January.
- Themes: auto (HyDE or pywal colours), dark, graphite, ocean, rose, forest, or your own colours.
- Eco mode turns off the glow, garland and snow. Useful on slow machines and NVIDIA.

## Install

You need **Hyprland**. The installer offers to install **Quickshell 0.3** or newer for you (with pacman on Arch).

```sh
git clone https://github.com/fgwedqw2/ostrov
cd ostrov
./install.sh
```

The installer runs without root; sudo is only needed for packages. What it does:

- checks for Quickshell and offers the optional programs from the table below;
- copies Ostrov to `~/.local/share/ostrov` and creates the `~/.local/bin/ostrov` command;
- adds "Ostrov" to the app menu, which opens the settings;
- asks whether to add autostart and the `SUPER+M` and `SUPER+SHIFT+M` hotkeys to your Hyprland config. A `*.before-ostrov` backup goes next to it, and keys that are already taken are left alone;
- starts the island. The first start opens a short setup: language, theme, city, notifications and autostart.

| | |
|---|---|
| Update | `git pull`, then `./install.sh` again |
| Remove | `ostrov uninstall`. Your settings stay; `ostrov uninstall --purge` deletes them too |
| Development | `./install.sh --link`: Ostrov runs right from the repository folder |

Optional programs. Ostrov runs without them, only that feature is missing:

| Program | For |
|---|---|
| `cava` | a visualizer in time with the music |
| `python3` | Dota 2 and images in notifications |
| `pw-play` or `paplay` | the island's sounds |
| `hyprsunset` | brightness and night light |
| `busctl` | a copy of notifications, if you keep your own dunst, mako or swaync |

### Autostart and hotkeys

The installer adds them, and later `ostrov hypr add` and `ostrov hypr remove` do it. To set them up by hand, the Lua config (`hyprland.lua`):

```lua
hl.on("hyprland.start", function()
    hl.exec_cmd("ostrov start")
end)

hl.bind("SUPER + M", hl.dsp.exec_cmd("ostrov toggle"))                         -- player
hl.bind("SUPER + SHIFT + M", hl.dsp.exec_cmd("ostrov call controlCenter"))     -- Control Center
```

Classic `hyprland.conf`:

```ini
exec-once = ostrov start
bind = SUPER, M, exec, ostrov toggle
bind = SUPER SHIFT, M, exec, ostrov call controlCenter
```

No blur rules needed: Ostrov sets them through `hyprctl` and puts them back after `hyprctl reload`.

## Commands

| Command | What it does |
|---|---|
| `ostrov start` / `stop` / `restart` | run in the background, restarted if it crashes |
| `ostrov toggle` | open or close the player |
| `ostrov call controlCenter` | open the Control Center |
| `ostrov settings [page]` | open the settings, e.g. `ostrov settings music` |
| `ostrov call timer 5` | a 5-minute timer |
| `ostrov call weather` | show the weather |
| `ostrov call dnd` | toggle do not disturb |
| `ostrov welcome` | open the first-run setup again |
| `ostrov hypr add` / `remove` | add or remove autostart and hotkeys in the Hyprland config |
| `ostrov uninstall` | remove Ostrov |
| `ostrov run` | run in the foreground, log to the terminal |
| `ostrov log` | follow the log |

Settings live in `~/.config/ostrov/config.json`. You can edit the file by hand; Ostrov picks up the changes live.

## Windows

There is a separate version for Windows 10 (2004+) and Windows 11, in beta. It is a single `Ostrov.exe` with no installer: download it from the [releases page](https://github.com/fgwedqw2/ostrov/releases) and run it. A short setup opens on the first start.

What it does: music from any player with the cover and lyrics, a volume bar, weather, a timer, the Control Center, notifications, Dota 2 and CS2. Right-click the island for the Control Center; the tray icon opens the settings. Default hotkeys: `Ctrl+Alt+M` (player) and `Ctrl+Alt+Shift+M` (Control Center).

> [!NOTE]
> The exe isn't signed, so on the first start Windows SmartScreen warns about an unknown publisher. Click "More info" → "Run anyway". Every build is made by GitHub Actions from this repository, and the release lists its SHA-256.

**Notifications** need Windows 11. Windows lets only apps with a package identity read notifications, so Ostrov registers a tiny package for itself once: just a name and an icon, no admin rights needed. Turn it on in the settings ("Notifications") or in the first-run setup. So a notification doesn't show up twice, turn off Windows banners for those apps: the island shows them.

| | |
|---|---|
| Settings | `%APPDATA%\Ostrov\config.json`, the same format as on Linux |
| Log | `%LOCALAPPDATA%\Ostrov\ostrov.log` |
| Commands | `Ostrov.exe --call toggle`, `--call timer 5`, `--call settings music`, `--call quit` |
| Uninstall | turn autostart off in the settings and delete the exe. If you turned notifications on, press "Turn off" on their page or remove "Ostrov" from Windows' list of apps |
| Build it yourself | .NET 10 SDK: `dotnet publish windows/src/Ostrov -c Release -o out` |

## Privacy

Ostrov goes online only in these cases:
- **Weather:** coordinates go to Open-Meteo, plus the city name when you search for one.
- **Lyrics:** the cleaned track title and artist go to lrclib.
- **Dota 2:** the hero picture comes from Valve's CDN; the request carries only the hero's name.

Nothing else leaves your machine. No analytics, no telemetry.

## License

[GPL-3.0-or-later](LICENSE). Bundled fonts: Inter ([SIL OFL 1.1](assets/fonts/LICENSE-Inter.txt)) and Phosphor Icons ([MIT](assets/fonts/LICENSE-Phosphor.txt)).
