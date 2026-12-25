#!/usr/bin/env bash
# Dota 2 Game State Integration file for Ostrov.
#   dota-setup.sh PORT TOKEN    write (or update) gamestate_integration_ostrov.cfg in every Dota 2 found
#   dota-setup.sh --remove      delete it again
# Looks in the usual Steam places (native, ~/.steam, Flatpak, Snap) and every
# library listed in their libraryfolders.vdf. Prints one line per file touched.
# Dota reads the file when it starts, so restart Dota after the first setup.
set -u
roots=("$HOME/.local/share/Steam" "$HOME/.steam/steam"
       "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam" "$HOME/snap/steam/common/.local/share/Steam")
libs=()
for r in "${roots[@]}"; do
  [ -d "$r/steamapps" ] && libs+=("$r")
  vdf="$r/steamapps/libraryfolders.vdf"
  if [ -f "$vdf" ]; then
    while IFS= read -r p; do libs+=("$p"); done < <(sed -n 's/^[[:space:]]*"path"[[:space:]]*"\(.*\)"[[:space:]]*$/\1/p' "$vdf")
  fi
done

declare -A seen=()
dirs=()
for l in "${libs[@]}"; do
  d="$l/steamapps/common/dota 2 beta/game/dota/cfg"
  [ -d "$d" ] || continue
  real="$(readlink -f "$d")"
  [ -n "${seen[$real]:-}" ] && continue
  seen[$real]=1
  dirs+=("$d/gamestate_integration")
done
[ "${#dirs[@]}" -eq 0 ] && { echo "none"; exit 0; }

if [ "${1:-}" = "--remove" ]; then
  for d in "${dirs[@]}"; do
    [ -f "$d/gamestate_integration_ostrov.cfg" ] && rm -f "$d/gamestate_integration_ostrov.cfg" && echo "removed $d"
  done
  exit 0
fi

port="${1:?port}"; token="${2:?token}"
case "$port$token" in *[!A-Za-z0-9-]*) echo "bad port or token" >&2; exit 1 ;; esac
cfg="\"ostrov\"
{
  \"uri\" \"http://127.0.0.1:$port/\"
  \"timeout\" \"5.0\"
  \"buffer\" \"0.1\"
  \"throttle\" \"0.5\"
  \"heartbeat\" \"30.0\"
  \"auth\"
  {
    \"token\" \"$token\"
  }
  \"data\"
  {
    \"provider\" \"1\"
    \"map\" \"1\"
    \"player\" \"1\"
    \"hero\" \"1\"
    \"events\" \"1\"
    \"roshan\" \"1\"
  }
}"
for d in "${dirs[@]}"; do
  f="$d/gamestate_integration_ostrov.cfg"
  if [ -f "$f" ] && [ "$(cat "$f")" = "$cfg" ]; then echo "same $f"; continue; fi
  mkdir -p "$d" && printf '%s\n' "$cfg" > "$f" && echo "written $f"
done
