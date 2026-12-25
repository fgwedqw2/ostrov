pragma Singleton
// Translations: i18n/<lang>.json. tr("weather.feels", { t: "−3°" }) fills {t}.
// A list in the file is a plural: [one, few, many] in Russian, [one, other] in English,
// picked by args.n. A key missing in the current language falls back to English.
import QtQuick
import Quickshell
import Quickshell.Io

Singleton {
    id: i

    readonly property var languages: ["ru", "en"]
    readonly property string lang: {
        const l = Config.v.language;
        if (languages.includes(l)) return l;
        const sys = Quickshell.env("LC_ALL") || Quickshell.env("LC_MESSAGES") || Quickshell.env("LANG") || Qt.locale().name;
        return /^ru/i.test(sys) ? "ru" : "en";
    }
    readonly property var locale: Qt.locale(lang === "ru" ? "ru_RU" : "en_US")

    property var ru: ({})
    property var en: ({})
    readonly property var dict: lang === "ru" ? ru : en

    function lookup(d, key) { return key.split(".").reduce((o, k) => o == null ? undefined : o[k], d); }
    function pluralIndex(n) {
        n = Math.abs(n);
        if (lang === "ru") {
            const a = n % 10, b = n % 100;
            return a === 1 && b !== 11 ? 0 : a >= 2 && a <= 4 && (b < 12 || b > 14) ? 1 : 2;
        }
        return n === 1 ? 0 : 1;
    }
    function tr(key, args) {
        let s = lookup(dict, key);
        if (s === undefined) s = lookup(en, key);
        if (s === undefined) return key;
        if (Array.isArray(s)) s = s[Math.min(s.length - 1, pluralIndex(args?.n ?? 0))];
        if (typeof s !== "string") return key;
        return args ? s.replace(/\{(\w+)\}/g, (m, k) => args[k] !== undefined ? args[k] : m) : s;
    }
    // "Thursday, 24 December" / "четверг, 24 декабря"
    function date(d, fmt) { return d.toLocaleDateString(locale, fmt ?? "dddd, d MMMM"); }
    function cap(s) { return s ? s.charAt(0).toUpperCase() + s.slice(1) : s; }

    FileView {
        path: Paths.root + "/i18n/ru.json"
        blockLoading: true
        onLoaded: { try { i.ru = JSON.parse(text()); } catch (e) { console.warn("ostrov: i18n/ru.json:", e); } }
    }
    FileView {
        path: Paths.root + "/i18n/en.json"
        blockLoading: true
        onLoaded: { try { i.en = JSON.parse(text()); } catch (e) { console.warn("ostrov: i18n/en.json:", e); } }
    }
}
