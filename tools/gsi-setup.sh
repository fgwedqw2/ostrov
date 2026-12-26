#!/usr/bin/env bash
# Game State Integration files for Ostrov (Dota 2 and Counter-Strike 2).
#   gsi-setup.sh PORT TOKEN [GAMES]   write (or update) gamestate_integration_ostrov.cfg in every install found
#   gsi-setup.sh --remove [GAMES]     delete it again
# GAMES is a comma list of dota and cs2 (default: both).
# Looks in the usual Steam places (native, ~/.steam, Flatpak, Snap) and every library listed in
# their libraryfolders.vdf. Prints "written|same|removed GAME FILE" per file and "found GAME N" per game.
# A game reads the file when it starts, so restart it after the first setup.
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

# where each game keeps its GSI files (Dota in a subfolder, CS2 right in cfg)
cfgdir() {
  case "$1" in
    dota) echo "steamapps/common/dota 2 beta/game/dota/cfg|gamestate_integration" ;;
    cs2)  echo "steamapps/common/Counter-Strike Global Offensive/game/csgo/cfg|" ;;
  esac
}
dirs_of() {
  local spec base sub l d real
  spec="$(cfgdir "$1")"; base="${spec%%|*}"; sub="${spec#*|}"
  declare -A seen=()
  for l in "${libs[@]}"; do
    d="$l/$base"
    [ -d "$d" ] || continue
    real="$(readlink -f "$d")"
    [ -n "${seen[$real]:-}" ] && continue
    seen[$real]=1
    echo "$d${sub:+/$sub}"
  done
}

data_of() {
  case "$1" in
    dota) printf '    "%s" "1"\n' provider map player hero events roshan ;;
    cs2)  printf '    "%s" "1"\n' provider map round player_id player_state player_match_stats phase_countdowns ;;
  esac
}

remove=0
if [ "${1:-}" = "--remove" ]; then remove=1; games="${2:-dota,cs2}"
else
  port="${1:?port}"; token="${2:?token}"; games="${3:-dota,cs2}"
  case "$port$token" in *[!A-Za-z0-9-]*) echo "bad port or token" >&2; exit 1 ;; esac
fi

IFS=',' read -r -a list <<< "$games"
for g in "${list[@]}"; do
  case "$g" in dota|cs2) ;; *) echo "unknown game $g" >&2; continue ;; esac
  n=0
  while IFS= read -r d; do
    [ -n "$d" ] || continue
    f="$d/gamestate_integration_ostrov.cfg"
    if [ "$remove" = 1 ]; then
      [ -f "$f" ] && rm -f "$f" && echo "removed $g $f"
      continue
    fi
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
$(data_of "$g")
  }
}"
    n=$((n + 1))
    if [ -f "$f" ] && [ "$(cat "$f")" = "$cfg" ]; then echo "same $g $f"; continue; fi
    mkdir -p "$d" && printf '%s\n' "$cfg" > "$f" && echo "written $g $f"
  done < <(dirs_of "$g")
  [ "$remove" = 1 ] || echo "found $g $n"
done
