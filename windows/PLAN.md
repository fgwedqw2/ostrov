# Ostrov for Windows: plan

A native Windows app that looks and behaves like the Linux island. Quickshell does not
run on Windows, so this is a separate app: **C# + WPF on .NET 10 (LTS)**. It lives in
`windows/` and shares the translations (`i18n/`), fonts, sounds and icon with the Linux
version, so both stay one product.

## Build and test

- Built on Linux with the official .NET SDK (`EnableWindowsTargeting`); the result is one
  self-contained `Ostrov.exe` for win-x64, no .NET install needed on the PC.
- GitHub Actions on `windows-latest` builds it, runs `Ostrov.exe --selftest <dir>` (renders
  every island page with sample data to PNG and exits), and uploads the screenshots and
  the exe as artifacts.
- Real use is tested on the maintainer's Windows PC.

## Phases

| | What | Done when |
|---|---|---|
| W1 | Skeleton: island window (top centre, always on top, never takes focus, clicks pass through outside the capsule), idle clock, hover morph, tray menu, config in `%APPDATA%\Ostrov`, shared i18n, log, single instance, autostart, self-test, CI | CI builds the exe and the screenshots look right |
| W2 | Media: player via Windows media sessions (SMTC: title, artist, cover, progress, controls), compact / peek / player pages, lyrics from lrclib, volume OSD (Core Audio), hide over fullscreen apps | music from Spotify and a browser shows up |
| W3 | Weather (Open-Meteo), timer and stopwatch, Control Center on right click, settings window, first-run setup, hotkeys | everything from the Linux settings that makes sense on Windows |
| W4 | Games: Dota 2 and CS2 through Game State Integration (round, bomb timer, kills, score, result). CS2 goes to the Linux version too | a match shows live in the island |
| W5 | Notifications (copy of Windows toasts via `UserNotificationListener`; needs package identity, likely a sparse MSIX package), polish, release on GitHub Releases | a release exe anyone can run |

## Linux → Windows

| Linux (Quickshell / Hyprland) | Windows |
|---|---|
| layer-shell `PanelWindow` at the top | borderless transparent topmost window, `WS_EX_TOOLWINDOW` + `WS_EX_NOACTIVATE` |
| input mask | transparent pixels of a layered window let clicks through |
| MPRIS | `GlobalSystemMediaTransportControlsSessionManager` (SMTC) |
| PipeWire volume | Core Audio `IAudioEndpointVolume` |
| hyprsunset brightness | WMI (laptops), DDC/CI via `dxva2` (monitors) |
| D-Bus notifications | `UserNotificationListener` |
| `hyprctl` fullscreen check | foreground window covers its monitor |
| `quickshell ipc` | named pipe `ostrov` (`Ostrov.exe --call toggle`) |
| `~/.config/ostrov/config.json` | `%APPDATA%\Ostrov\config.json` (same keys where they apply) |
| `hl.bind` hotkeys | `RegisterHotKey` (Win+M is taken by Windows, default Ctrl+Alt+M) |
| autostart in the Hyprland config | `HKCU\...\Run` |
