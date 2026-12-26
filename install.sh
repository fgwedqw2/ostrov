#!/usr/bin/env bash
# Ostrov installer: puts Ostrov in your home folder, no root needed (only to install packages).
#   ./install.sh                      install or update: copies this folder to ~/.local/share/ostrov
#   ./install.sh --link               run from this folder instead (for development: git pull updates it)
#   ./install.sh --uninstall          remove Ostrov; your settings stay
#   ./install.sh --uninstall --purge  also remove settings, state and cache
# Options: --yes (no questions, take the defaults)  --no-hypr (leave the Hyprland config alone)
#          --no-deps (do not offer packages)  --no-start (do not start Ostrov)
set -u

SRC="$(cd "$(dirname "$(readlink -f "$0")")" && pwd)"
DATA="${XDG_DATA_HOME:-$HOME/.local/share}"
DEST="$DATA/ostrov"
BIN="$HOME/.local/bin"
LAUNCHER="$BIN/ostrov"
APPS="$DATA/applications"
ICONS="$DATA/icons/hicolor/scalable/apps"
PARTS="assets bin core effects i18n island panels services settings tools welcome widgets shell.qml install.sh packaging LICENSE README.md README.en.md"

MODE=install LINK=0 YES=0 HYPR=1 DEPS=1 START=1 PURGE=0
for a in "$@"; do
  case "$a" in
    --uninstall) MODE=uninstall ;;
    --purge) PURGE=1 ;;
    --link) LINK=1 ;;
    --yes|-y) YES=1 ;;
    --no-hypr) HYPR=0 ;;
    --no-deps) DEPS=0 ;;
    --no-start) START=0 ;;
    -h|--help) sed -n '2,9p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "install.sh: unknown option $a (see --help)" >&2; exit 2 ;;
  esac
done

case "${LC_ALL:-${LC_MESSAGES:-${LANG:-}}}" in ru*) RU=1 ;; *) RU=0 ;; esac
if [ -t 1 ]; then B=$'\e[1m' G=$'\e[32m' Y=$'\e[33m' R=$'\e[31m' N=$'\e[0m'; else B= G= Y= R= N=; fi
say()  { if [ "$RU" = 1 ]; then printf '%s\n' "$1"; else printf '%s\n' "$2"; fi; }
ok()   { printf '%s✓%s ' "$G" "$N"; say "$@"; }
warn() { printf '%s!%s ' "$Y" "$N"; say "$@"; }
die()  { printf '%s✗%s ' "$R" "$N"; say "$@"; exit 1; }
step() { printf '\n%s' "$B"; say "$@"; printf '%s' "$N"; }
# ask DEFAULT(y|n) RU EN -> 0 for yes. With --yes or without a terminal the default wins.
ask() {
  local def="$1" hint reply; shift
  [ "$def" = y ] && hint="[Y/n]" || hint="[y/N]"
  if [ "$YES" = 1 ] || ! { : </dev/tty; } 2>/dev/null; then reply="$def"
  else
    printf '%s? %s' "$Y" "$N"; if [ "$RU" = 1 ]; then printf '%s %s ' "$1" "$hint"; else printf '%s %s ' "$2" "$hint"; fi
    read -r reply </dev/tty || reply="$def"
    reply="${reply:-$def}"
  fi
  case "$reply" in [YyДд]*) return 0 ;; *) return 1 ;; esac
}
have() { command -v "$1" >/dev/null 2>&1; }
running() { pgrep -u "$(id -u)" -f "quickshell -p $1" >/dev/null 2>&1; }
# the folder the `ostrov` command points to now, if any
current_root() { [ -L "$LAUNCHER" ] && dirname "$(dirname "$(readlink -f "$LAUNCHER")")"; }
is_ostrov() { [ -f "$1/shell.qml" ] && [ -f "$1/core/App.qml" ]; }

[ "$(id -u)" != 0 ] || die "Не запускай установщик через sudo: Ostrov ставится в твою домашнюю папку." \
                           "Do not run the installer as root: Ostrov installs into your home folder."

# ------------------------------------------------------------------ uninstall
if [ "$MODE" = uninstall ]; then
  ROOT="$(current_root)"; is_ostrov "${ROOT:-/nonexistent}" || ROOT="$DEST"
  step "Удаляю Ostrov" "Removing Ostrov"
  if is_ostrov "$ROOT"; then
    "$ROOT/bin/ostrov" stop >/dev/null 2>&1
    "$ROOT/tools/gsi-setup.sh" --remove 2>/dev/null | grep -q '^removed' && ok "Файлы интеграции Dota 2 и CS2 удалены" "Dota 2 and CS2 integration files removed"
    if "$ROOT/tools/hypr-setup.sh" status >/dev/null 2>&1; then
      "$ROOT/tools/hypr-setup.sh" remove >/dev/null && ok "Блок Ostrov убран из конфига Hyprland (бэкап: *.before-ostrov)" \
                                                         "Ostrov's block removed from the Hyprland config (backup: *.before-ostrov)"
    fi
  fi
  [ -L "$LAUNCHER" ] && case "$(readlink -f "$LAUNCHER")" in */bin/ostrov) rm -f "$LAUNCHER"; ok "Команда ostrov удалена" "The ostrov command removed" ;; esac
  rm -f "$APPS/ostrov.desktop" "$ICONS/ostrov.svg"
  if [ -d "$DEST" ] && is_ostrov "$DEST"; then rm -rf "$DEST"; ok "Удалена папка $DEST" "Removed $DEST"; fi
  [ "$ROOT" != "$DEST" ] && is_ostrov "$ROOT" && say "Папку $ROOT не трогаю: это твоя копия репозитория." "Leaving $ROOT alone: it is your clone of the repository."
  CFG="${XDG_CONFIG_HOME:-$HOME/.config}/ostrov" ST="${XDG_STATE_HOME:-$HOME/.local/state}/ostrov" CA="${XDG_CACHE_HOME:-$HOME/.cache}/ostrov"
  if [ "$PURGE" = 1 ] && ask y "Удалить и настройки ($CFG), состояние и кэш" "Also delete settings ($CFG), state and cache"; then
    rm -rf "$CFG" "$ST" "$CA"; ok "Настройки удалены" "Settings deleted"
  else
    rmdir "$ST" "$CA" 2>/dev/null   # only if empty: the launcher creates them on any call
    say "Настройки остались в $CFG" "Settings are kept in $CFG"
  fi
  step "Готово. Ostrov удалён." "Done. Ostrov is removed."; echo
  exit 0
fi

# ------------------------------------------------------------------ install
is_ostrov "$SRC" || die "Запусти install.sh из папки Ostrov." "Run install.sh from the Ostrov folder."
if [ -x /usr/share/ostrov/bin/ostrov ]; then
  die "Ostrov уже стоит из пакета (pacman). Пользуйся им или удали пакет: sudo pacman -R ostrov-git" \
      "Ostrov is already installed as a package. Use it, or remove it first: sudo pacman -R ostrov-git"
fi
VER="$(sed -n 's/.*version: "\(.*\)".*/\1/p' "$SRC/core/App.qml")"
step "Ostrov $VER: установка" "Ostrov $VER: install"

# Hyprland
if have Hyprland || have hyprctl; then ok "Hyprland найден" "Hyprland found"
else
  warn "Hyprland не найден. Ostrov работает только в Hyprland." "Hyprland not found. Ostrov works on Hyprland only."
  ask n "Всё равно продолжить" "Continue anyway" || exit 1
fi

# Quickshell
PAC=0; have pacman && PAC=1
if ! have quickshell; then
  if [ "$PAC" = 1 ] && [ "$DEPS" = 1 ] && ask y "Нужен Quickshell. Поставить его через pacman (спросит пароль sudo)" \
                                               "Quickshell is required. Install it with pacman (asks for your sudo password)"; then
    sudo pacman -S --needed quickshell || die "Не вышло поставить quickshell." "Could not install quickshell."
  else
    die "Нужен Quickshell 0.3 или новее: https://quickshell.org/docs/guide/install-setup/" \
        "Quickshell 0.3 or newer is required: https://quickshell.org/docs/guide/install-setup/"
  fi
fi
QV="$(quickshell --version 2>/dev/null | grep -oE '[0-9]+\.[0-9]+(\.[0-9]+)?' | head -1)"
case "$QV" in 0.[0-2]|0.[0-2].*) warn "Quickshell $QV старый, нужен 0.3 или новее." "Quickshell $QV is too old, 0.3 or newer is needed." ;;
              *) ok "Quickshell ${QV:-?}" "Quickshell ${QV:-?}" ;; esac

# optional programs
missing=() pkgs=()
have cava || { missing+=("cava"); pkgs+=("cava"); }
have python3 || { missing+=("python3"); pkgs+=("python"); }
have hyprsunset || { missing+=("hyprsunset"); pkgs+=("hyprsunset"); }
have pw-play || have paplay || { missing+=("pw-play"); pkgs+=("pipewire"); }
if [ "${#missing[@]}" -gt 0 ]; then
  say "Необязательные программы, которых нет (без них Ostrov работает, просто без этой функции):" \
      "Optional programs that are missing (Ostrov runs without them, only that feature is off):"
  for m in "${missing[@]}"; do
    case "$m" in
      cava) say "  cava        эквалайзер в такт музыке" "  cava        a visualizer in time with the music" ;;
      python3) say "  python3     Dota 2 и картинки в уведомлениях" "  python3     Dota 2 and images in notifications" ;;
      hyprsunset) say "  hyprsunset  яркость и ночной свет" "  hyprsunset  brightness and night light" ;;
      pw-play) say "  pw-play     звуки острова" "  pw-play     the island's sounds" ;;
    esac
  done
  if [ "$PAC" = 1 ] && [ "$DEPS" = 1 ] && ask n "Поставить их через pacman (${pkgs[*]})" "Install them with pacman (${pkgs[*]})"; then
    sudo pacman -S --needed "${pkgs[@]}" || warn "Часть пакетов не поставилась, это не страшно." "Some packages did not install; that is fine."
  fi
else
  ok "Все необязательные программы на месте" "All optional programs are there"
fi

# files
step "Файлы" "Files"
OLD="$(current_root)"
# stop whatever copy runs now (an older install, a linked clone): the new one starts at the end
WAS=0
for r in "$OLD" "$DEST" "$SRC"; do
  if [ -n "$r" ] && is_ostrov "$r" && running "$r"; then WAS=1; "$r/bin/ostrov" stop >/dev/null 2>&1; fi
done
[ "$WAS" = 1 ] && sleep 0.6
if [ "$LINK" = 1 ]; then
  ROOT="$SRC"
  ok "Ostrov будет работать прямо из $SRC" "Ostrov will run right from $SRC"
else
  ROOT="$DEST"
  if [ "$SRC" = "$DEST" ]; then ok "Уже в $DEST" "Already in $DEST"
  else
    mkdir -p "$DATA"
    NEW="$(mktemp -d "$DATA/.ostrov-new.XXXXXX")" || die "Не могу создать папку в $DATA" "Cannot create a folder in $DATA"
    chmod 755 "$NEW"
    for p in $PARTS; do [ -e "$SRC/$p" ] && cp -r "$SRC/$p" "$NEW/"; done
    find "$NEW" -name '__pycache__' -prune -exec rm -rf {} + 2>/dev/null
    [ -d "$DEST" ] && { is_ostrov "$DEST" || die "$DEST существует, но это не Ostrov. Убери его и запусти снова." \
                                                 "$DEST exists but is not Ostrov. Move it away and run again."; rm -rf "$DEST"; }
    mv "$NEW" "$DEST"
    ok "Скопировано в $DEST" "Copied to $DEST"
  fi
fi

# the `ostrov` command
mkdir -p "$BIN"
if [ -e "$LAUNCHER" ] && [ ! -L "$LAUNCHER" ]; then
  ask n "$LAUNCHER уже есть и это не Ostrov. Заменить" "$LAUNCHER exists and is not Ostrov. Replace it" || die "Оставил как есть." "Left it alone."
fi
ln -sfn "$ROOT/bin/ostrov" "$LAUNCHER"
ok "Команда: $LAUNCHER" "Command: $LAUNCHER"
case ":$PATH:" in *":$BIN:"*) ;; *)
  warn "Папки ~/.local/bin нет в PATH. Добавь её: fish_add_path ~/.local/bin (fish) или export PATH=\"\$HOME/.local/bin:\$PATH\" в ~/.bashrc" \
       "~/.local/bin is not in PATH. Add it: fish_add_path ~/.local/bin (fish) or export PATH=\"\$HOME/.local/bin:\$PATH\" in ~/.bashrc" ;;
esac

# menu entry
mkdir -p "$APPS" "$ICONS"
sed "s|^Exec=ostrov|Exec=$LAUNCHER|" "$SRC/packaging/ostrov.desktop" >"$APPS/ostrov.desktop"
cp "$SRC/packaging/ostrov.svg" "$ICONS/ostrov.svg"
have update-desktop-database && update-desktop-database -q "$APPS" 2>/dev/null
ok "Ярлык «Ostrov» в меню приложений (открывает настройки)" "\"Ostrov\" in the app menu (opens the settings)"

# Hyprland: autostart + hotkeys
if [ "$HYPR" = 1 ]; then
  step "Hyprland" "Hyprland"
  if "$ROOT/tools/hypr-setup.sh" status >/dev/null 2>&1; then
    ok "Автозапуск и клавиши уже в конфиге" "Autostart and hotkeys are already in the config"
  else
    F="$("$ROOT/tools/hypr-setup.sh" status | sed -n 's/^file //p')"
    if ask y "Добавить в $F автозапуск и клавиши SUPER+M (плеер) и SUPER+SHIFT+M (центр управления)? Бэкап сделаю рядом" \
             "Add autostart and the hotkeys SUPER+M (player) and SUPER+SHIFT+M (Control Center) to $F? A backup goes next to it"; then
      while read -r k rest; do
        case "$k" in
          added) case "$rest" in autostart) ok "Автозапуск" "Autostart" ;; bind*) ok "Клавиша ${rest#bind }" "Hotkey ${rest#bind }" ;; esac ;;
          skipped) warn "${rest#bind } уже занята, не трогаю. Назначь Ostrov другую клавишу сам (команды в README)." \
                        "${rest#bind } is taken, leaving it alone. Bind Ostrov to another key yourself (commands in the README)." ;;
          backup) say "  бэкап: $rest" "  backup: $rest" ;;
        esac
      done < <("$ROOT/tools/hypr-setup.sh" add "$LAUNCHER")
    else
      say "Пропустил. Потом можно так: ostrov hypr add" "Skipped. Later: ostrov hypr add"
    fi
  fi
fi

# start
if [ "$START" = 1 ] && [ -n "${HYPRLAND_INSTANCE_SIGNATURE:-}" ]; then
  step "Запуск" "Starting"
  "$LAUNCHER" start
  if [ "$WAS" = 1 ]; then ok "Ostrov перезапущен" "Ostrov restarted"
  else ok "Ostrov запущен. При первом запуске откроется короткая настройка." "Ostrov is running. The first start opens a short setup window."; fi
fi

step "Готово!" "Done!"
say "  ostrov settings         настройки" "  ostrov settings         settings"
say "  ostrov hypr remove      убрать автозапуск и клавиши из конфига Hyprland" "  ostrov hypr remove      take autostart and hotkeys out of the Hyprland config"
say "  ostrov uninstall        удалить Ostrov" "  ostrov uninstall        remove Ostrov"
echo
