#!/usr/bin/env bash
# Add Ostrov's autostart and hotkeys to the Hyprland config, or take them out.
#   hypr-setup.sh add LAUNCHER     add a marked block (autostart + SUPER+M + SUPER+SHIFT+M)
#   hypr-setup.sh remove           remove the block
#   hypr-setup.sh status           print "added" or "absent" (exit 0 / 1)
# LAUNCHER is the absolute path of the `ostrov` command to put in the block.
# Config: hyprland.lua if there is one, else userprefs.conf (HyDE) or hyprland.conf.
# A backup is made next to the file before any change: <file>.before-ostrov
# A hotkey already taken by another bind is skipped (and reported), never overridden.
# Output, one fact per line (the first-run window reads it):
#   file PATH | backup PATH | added autostart | added bind KEYS | skipped bind KEYS | exists | removed | absent
set -u

HYPR="${XDG_CONFIG_HOME:-$HOME/.config}/hypr"
BEGIN_MARK=">>> ostrov >>>"
END_MARK="<<< ostrov <<<"

pick_file() {
  if [ -f "$HYPR/hyprland.lua" ]; then echo "$HYPR/hyprland.lua"
  elif [ -f "$HYPR/userprefs.conf" ]; then echo "$HYPR/userprefs.conf"
  else echo "$HYPR/hyprland.conf"
  fi
}
FILE="$(pick_file)"
case "$FILE" in *.lua) LUA=1; C="--" ;; *) LUA=0; C="#" ;; esac

has_block() { [ -f "$FILE" ] && grep -qF "$BEGIN_MARK" "$FILE"; }

backup() {
  [ -f "$FILE" ] || return 0
  cp -p "$FILE" "$FILE.before-ostrov" && echo "backup $FILE.before-ostrov"
}

# is MODMASK+KEY bound by someone else right now? (needs a running Hyprland)
taken() {
  local mask="$1" key="$2"
  [ -n "${HYPRLAND_INSTANCE_SIGNATURE:-}" ] && command -v hyprctl >/dev/null || return 1
  hyprctl binds 2>/dev/null | awk -v m="$mask" -v k="$key" '
    /^bind/ { mm = ""; kk = ""; d = "" }
    /^\tmodmask:/ { mm = $2 }
    /^\tkey:/ { kk = toupper($2) }
    /^\tdescription:/ { sub(/^\tdescription: ?/, ""); d = $0 }
    /^\targ:/ { if (mm == m && kk == toupper(k) && d !~ /^Ostrov:/) found = 1 }
    END { exit found ? 0 : 1 }'
}

reload() {
  [ -n "${HYPRLAND_INSTANCE_SIGNATURE:-}" ] && command -v hyprctl >/dev/null && hyprctl reload >/dev/null 2>&1
  return 0
}

add() {
  local launcher="${1:-}"
  [ -n "$launcher" ] || { echo "hypr-setup: no launcher given" >&2; exit 2; }
  echo "file $FILE"
  if has_block; then echo "exists"; exit 0; fi
  mkdir -p "$HYPR"
  backup
  local q="'$launcher'" lines=()
  lines+=("$C $BEGIN_MARK added by Ostrov; \`ostrov hypr remove\` takes it out")
  if [ "$LUA" = 1 ]; then
    lines+=("hl.on(\"hyprland.start\", function()" "    hl.exec_cmd(\"$q start\")" "end)")
  else
    lines+=("exec-once = $q start")
  fi
  echo "added autostart"
  # SUPER = 64, SHIFT = 1
  if taken 64 M; then echo "skipped bind SUPER+M"
  else
    if [ "$LUA" = 1 ]; then lines+=("hl.bind(\"SUPER + M\", hl.dsp.exec_cmd(\"$q toggle\"), { description = \"Ostrov: player\" })")
    else lines+=("bind = SUPER, M, exec, $q toggle"); fi
    echo "added bind SUPER+M"
  fi
  if taken 65 M; then echo "skipped bind SUPER+SHIFT+M"
  else
    if [ "$LUA" = 1 ]; then lines+=("hl.bind(\"SUPER + SHIFT + M\", hl.dsp.exec_cmd(\"$q call controlCenter\"), { description = \"Ostrov: Control Center\" })")
    else lines+=("bind = SUPER SHIFT, M, exec, $q call controlCenter"); fi
    echo "added bind SUPER+SHIFT+M"
  fi
  lines+=("$C $END_MARK")
  # a blank line before the block, unless the file is new or empty
  { if [ -s "$FILE" ]; then [ -n "$(tail -c1 "$FILE")" ] && echo; echo; fi; printf '%s\n' "${lines[@]}"; } >>"$FILE"
  reload
}

remove() {
  echo "file $FILE"
  if ! has_block; then echo "absent"; exit 0; fi
  backup
  local tmp; tmp="$(mktemp "$FILE.XXXXXX")" || exit 1
  # blank lines right before the block go with it (add put them there)
  awk -v b="$BEGIN_MARK" -v e="$END_MARK" '
    index($0, b) { skip = 1; blanks = 0; next }
    skip { if (index($0, e)) skip = 0; next }
    /^[ \t]*$/ { blanks++; next }
    { while (blanks > 0) { print ""; blanks-- } print }' "$FILE" >"$tmp" && cat "$tmp" >"$FILE"
  rm -f "$tmp"
  echo "removed"
  reload
}

case "${1:-status}" in
  add) add "${2:-}" ;;
  remove) remove ;;
  status) echo "file $FILE"; if has_block; then echo "added"; else echo "absent"; exit 1; fi ;;
  *) sed -n '2,12p' "$0" | sed 's/^# \{0,1\}//' >&2; exit 2 ;;
esac
