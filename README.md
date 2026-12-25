# Ostrov

**Русский** · [English](README.en.md)

Остров в стиле Dynamic Island для **Hyprland**, сделан на [Quickshell](https://quickshell.org).

> Проект в разработке. Установщика и пакета в AUR пока нет.

## Что умеет

- **Музыка:** трек, обложка, кнопки, визуализатор cava и текст песни с lrclib в такт музыке (в острове или на рабочем столе)
- **Уведомления и OSD:** уведомления показываются в острове, есть индикатор громкости и режим «Не беспокоить»
- **Погода и таймер:** текущая погода с Open-Meteo, таймеры и секундомер
- **Центр управления:** плеер, переключатели и ползунки (громкость, яркость, ночной свет)
- **Игры:** Dota 2 (через Game State Integration) и игровой режим
- **Сезонные эффекты:** гирлянда, снег и конфетти (авто / всегда / выкл)
- **Настройки:** 11 страниц, изменения применяются сразу, русский и английский

## Что нужно

- Hyprland
- Quickshell 0.3 или новее
- По желанию: `cava`, `python3`, `wpctl`, `pw-play` или `paplay`, `hyprsunset`, `busctl`; чтобы показывать уведомления от уже запущенного демона, нужен `dunstctl`, `makoctl` или `swaync-client`

## Запуск

```sh
git clone https://github.com/fgwedqw2/ostrov ~/projects/ostrov
~/projects/ostrov/bin/ostrov start
```

| Команда | Что делает |
|---|---|
| `ostrov start` / `stop` / `restart` | запуск в фоне, после падения перезапускается сам |
| `ostrov toggle` | открыть или закрыть плеер |
| `ostrov call controlCenter` | открыть центр управления |
| `ostrov settings [страница]` | открыть окно настроек |
| `ostrov run` | запуск в терминале, лог пишется туда же |
| `ostrov log` | смотреть лог |

Настройки хранятся в `~/.config/ostrov/config.json`.

## Приватность

Для погоды в Open-Meteo уходят координаты, а при поиске ещё и название города. Для текста песен в lrclib уходят название трека и исполнитель, очищенные от лишнего. Больше ничего с компьютера не отправляется.

## Лицензия

GPL-3.0-or-later, текст в [LICENSE](LICENSE).
Шрифты в комплекте: Inter (SIL OFL 1.1, [assets/fonts/LICENSE-Inter.txt](assets/fonts/LICENSE-Inter.txt)) и Phosphor Icons (MIT, [assets/fonts/LICENSE-Phosphor.txt](assets/fonts/LICENSE-Phosphor.txt)).
