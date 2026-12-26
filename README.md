<p align="center">
  <img src="docs/images/banner.webp" alt="Ostrov" width="100%">
</p>

<p align="center">
  <b>Русский</b> · <a href="README.en.md">English</a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Hyprland-only-58E1FF?style=flat-square&logo=hyprland&logoColor=white" alt="Hyprland">
  <img src="https://img.shields.io/badge/Quickshell-0.3%2B-8f6bff?style=flat-square" alt="Quickshell 0.3+">
  <img src="https://img.shields.io/badge/license-GPL--3.0-blue?style=flat-square" alt="GPL-3.0">
  <img src="https://img.shields.io/badge/%D1%81%D1%82%D0%B0%D1%82%D1%83%D1%81-%D0%B2_%D1%80%D0%B0%D0%B7%D1%80%D0%B0%D0%B1%D0%BE%D1%82%D0%BA%D0%B5-orange?style=flat-square" alt="в разработке">
</p>

<p align="center">
  <img src="docs/images/island.gif" alt="Остров раскрывается в плеер" width="600">
</p>

**Ostrov** — это «остров» в верхней панели Hyprland, как Dynamic Island на iPhone. В спокойном состоянии это маленькая капсула с текущим треком. Когда происходит что-то важное, она раскрывается и показывает то, что нужно прямо сейчас: уведомление, таймер, погоду, громкость или матч в Dota 2. Наведи курсор, и капсула превратится в плеер; нажми правой кнопкой, и откроется центр управления.

Всё настраивается в отдельном окне: тема, что показывать, откуда брать уведомления, эффекты. Изменения применяются сразу, без перезапуска.

> [!NOTE]
> Проект в разработке. Установщика и пакета в AUR пока нет, их добавлю перед релизом.

## Как выглядит

<table>
  <tr>
    <td align="center"><b>Плеер</b><br><sub>обложка, перемотка, эквалайзер в такт музыке</sub></td>
    <td align="center"><b>Погода</b><br><sub>сейчас и по часам, данные Open-Meteo</sub></td>
  </tr>
  <tr>
    <td><img src="docs/images/player.webp" alt="Плеер"></td>
    <td><img src="docs/images/weather.webp" alt="Погода"></td>
  </tr>
  <tr>
    <td align="center"><b>Уведомление</b><br><sub>приложение, заголовок и текст прямо в капсуле</sub></td>
    <td align="center"><b>Таймер</b><br><sub>пауза и сброс в один клик, звонок в конце</sub></td>
  </tr>
  <tr>
    <td><img src="docs/images/notification.webp" alt="Уведомление"></td>
    <td><img src="docs/images/timer.webp" alt="Таймер"></td>
  </tr>
  <tr>
    <td align="center"><b>Свёрнутый вид</b><br><sub>текущий трек и новогодняя гирлянда</sub></td>
    <td align="center"><b>Таймер в фоне</b><br><sub>кольцо рядом с капсулой, пока идёт отсчёт</sub></td>
  </tr>
  <tr>
    <td><img src="docs/images/compact.webp" alt="Свёрнутый вид"></td>
    <td><img src="docs/images/compact-timer.webp" alt="Таймер в фоне"></td>
  </tr>
</table>

## Центр управления и настройки

<table>
  <tr>
    <td width="36%" valign="top"><img src="docs/images/control-center.webp" alt="Центр управления"></td>
    <td valign="top"><img src="docs/images/settings-appearance.webp" alt="Настройки: внешний вид"></td>
  </tr>
</table>

**Центр управления** открывается правым кликом по острову или горячей клавишей. В нём плеер, ползунки громкости и яркости и плитки: «Не беспокоить», уведомления, вывод звука, ночной свет, таймер, игровой режим, текст на рабочем столе, сезонные эффекты, тема и другие. Шестерёнка открывает настройки.

**Настройки** — 11 страниц: общие, внешний вид, остров, музыка, уведомления, погода, таймер и звуки, экран, эффекты, игры, о программе. Каждая опция подписана простыми словами.

<details>
<summary><b>Ещё страницы настроек</b></summary>
<br>
<table>
  <tr>
    <td><img src="docs/images/settings-island.webp" alt="Остров"></td>
    <td><img src="docs/images/settings-music.webp" alt="Музыка"></td>
  </tr>
  <tr>
    <td><img src="docs/images/settings-notifications.webp" alt="Уведомления"></td>
    <td><img src="docs/images/settings-effects.webp" alt="Эффекты"></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><img src="docs/images/settings-games.webp" alt="Игры" width="50%"></td>
  </tr>
</table>
</details>

## Возможности

### 🎵 Музыка
- Работает с любым MPRIS-плеером: Spotify, браузер, mpv и другие.
- При смене трека остров на пару секунд показывает обложку и название.
- Синхронный текст песен с [lrclib.net](https://lrclib.net): в плеере или крупными строками на рабочем столе, как в Apple Music. Колесо над строкой сдвигает текст, если он отстаёт.
- Эквалайзер через `cava` и мягкая подсветка под островом в цвет обложки.
- Колесо мыши над островом меняет громкость, средняя кнопка ставит на паузу.

### 🔔 Уведомления
- Аватар, приложение, заголовок и текст прямо в капсуле. Клик открывает приложение или выполняет действие уведомления.
- Два режима: Ostrov сам принимает уведомления или показывает копию от уже запущенного dunst, mako или swaync. По умолчанию выбирает сам.
- «Не беспокоить», чёрный список приложений и тишина во время игры: пока идёт матч, уведомления копятся, а потом остров скажет, сколько пришло.

### 🔊 Индикаторы
- Полоска громкости вместо системного окошка.
- Пузырёк EN / RU при смене раскладки.
- Оранжевая точка, пока какое-то приложение слушает микрофон.

### ⛅ Погода и таймер
- Погода с Open-Meteo без регистрации и ключей: поиск города, прогноз по часам, карточка по утрам, предупреждение о дожде и снеге, живой фон в карточке.
- Таймер и секундомер с короткими звуками. Запуск из центра управления или командой `ostrov call timer 5`.

### 🎮 Игры
- Dota 2 через Game State Integration: герой, K/D/A, время, таймеры Рошана и Аегиса, итог матча и счёт за день. Файл интеграции Ostrov пишет сам.
- Конфетти после победы.
- Остров прячется в полноэкранных окнах и в игровом режиме.

### ✨ Эффекты и темы
- Гирлянда под островом и снег на пустом рабочем столе. Режим «авто» включает их с 15 декабря по 10 января.
- Темы: авто (цвета HyDE или pywal), тёмная, графит, океан, роза, лес или свои цвета.
- Эко-режим отключает подсветку, гирлянду и снег. Полезно на слабых машинах и NVIDIA.

## Установка

Нужен **Hyprland**. **Quickshell 0.3** или новее установщик предложит поставить сам (на Arch через pacman).

```sh
git clone https://github.com/fgwedqw2/ostrov
cd ostrov
./install.sh
```

Установщик работает без root, sudo нужен только для пакетов. Что он делает:

- проверяет Quickshell и предлагает поставить необязательные программы из таблицы ниже;
- копирует Ostrov в `~/.local/share/ostrov` и создаёт команду `~/.local/bin/ostrov`;
- добавляет ярлык «Ostrov» в меню приложений, он открывает настройки;
- спрашивает, дописать ли в конфиг Hyprland автозапуск и клавиши `SUPER+M` и `SUPER+SHIFT+M`. Рядом сохраняется бэкап `*.before-ostrov`, а занятые клавиши установщик не трогает;
- запускает остров. При первом запуске открывается короткая настройка: язык, тема, город, уведомления и автозапуск.

| | |
|---|---|
| Обновить | `git pull` и снова `./install.sh` |
| Удалить | `ostrov uninstall`. Настройки остаются, `ostrov uninstall --purge` удалит и их |
| Разработка | `./install.sh --link`: Ostrov работает прямо из папки репозитория |

Необязательные программы. Без них Ostrov работает, просто без соответствующей функции:

| Программа | Для чего |
|---|---|
| `cava` | эквалайзер в такт музыке |
| `python3` | Dota 2 и картинки в уведомлениях |
| `pw-play` или `paplay` | звуки острова |
| `hyprsunset` | яркость и ночной свет |
| `busctl` | копия уведомлений, если хочешь оставить свой dunst, mako или swaync |

### Автозапуск и горячие клавиши

Установщик добавляет их сам, а потом это делают команды `ostrov hypr add` и `ostrov hypr remove`. Если хочешь прописать вручную, вот Lua-конфиг (`hyprland.lua`):

```lua
hl.on("hyprland.start", function()
    hl.exec_cmd("ostrov start")
end)

hl.bind("SUPER + M", hl.dsp.exec_cmd("ostrov toggle"))                         -- плеер
hl.bind("SUPER + SHIFT + M", hl.dsp.exec_cmd("ostrov call controlCenter"))     -- центр управления
```

Классический `hyprland.conf`:

```ini
exec-once = ostrov start
bind = SUPER, M, exec, ostrov toggle
bind = SUPER SHIFT, M, exec, ostrov call controlCenter
```

Правила размытия для острова добавлять не нужно: Ostrov сам выставляет их через `hyprctl` и возвращает после `hyprctl reload`.

## Команды

| Команда | Что делает |
|---|---|
| `ostrov start` / `stop` / `restart` | запуск в фоне, после падения перезапускается сам |
| `ostrov toggle` | открыть или закрыть плеер |
| `ostrov call controlCenter` | открыть центр управления |
| `ostrov settings [страница]` | открыть настройки, например `ostrov settings music` |
| `ostrov call timer 5` | таймер на 5 минут |
| `ostrov call weather` | показать погоду |
| `ostrov call dnd` | включить или выключить «Не беспокоить» |
| `ostrov welcome` | снова открыть настройку первого запуска |
| `ostrov hypr add` / `remove` | добавить или убрать автозапуск и клавиши в конфиге Hyprland |
| `ostrov uninstall` | удалить Ostrov |
| `ostrov run` | запуск в терминале, лог пишется туда же |
| `ostrov log` | смотреть лог |

Настройки хранятся в `~/.config/ostrov/config.json`. Файл можно править руками, Ostrov подхватит изменения на лету.

## Приватность

Ostrov ходит в сеть только в двух случаях:
- **Погода:** в Open-Meteo уходят координаты, а при поиске ещё и название города.
- **Текст песен:** в lrclib уходят название трека и исполнитель, очищенные от лишнего.

Больше ничего с компьютера не отправляется. Аналитики и телеметрии нет.

## Лицензия

[GPL-3.0-or-later](LICENSE). Шрифты в комплекте: Inter ([SIL OFL 1.1](assets/fonts/LICENSE-Inter.txt)) и Phosphor Icons ([MIT](assets/fonts/LICENSE-Phosphor.txt)).
