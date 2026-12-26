// First-run setup: language, theme, city, autostart and hotkeys, then a few tips. Opens by itself
// on the first start (no config yet), again from Settings -> About or Ostrov.exe --call welcome.
// Every step can be skipped; whatever is chosen is applied at once.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Ostrov.Core;
using Ostrov.Services;

namespace Ostrov.Settings;

public sealed class Wizard : Window
{
    static Wizard? inst;
    const int Steps = 5;
    int step;
    readonly Painters painters = new();
    readonly StackPanel body = new() { Margin = new Thickness(40, 34, 40, 0) };
    readonly StackPanel dots = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    readonly StackPanel buttons = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
    readonly Border bar = new() { Padding = new Thickness(40, 14, 40, 16) };

    public static void Open()
    {
        inst ??= new Wizard();
        inst.Closed += (_, _) => inst = null;
        inst.Show();
        inst.Activate();
    }

    public static Wizard? Current => inst;

    public Wizard()
    {
        Width = 720; Height = 580; ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = Theme.Font;
        UseLayoutRounding = true;
        Icon = SettingsWindow.AppIcon();
        var root = new DockPanel();
        var barGrid = new Grid();
        barGrid.Children.Add(dots); barGrid.Children.Add(buttons);
        bar.Child = barGrid;
        DockPanel.SetDock(bar, Dock.Bottom);
        root.Children.Add(bar);
        root.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        Content = root;
        SourceInitialized += (_, _) => SettingsWindow.DarkTitleBar(new WindowInteropHelper(this).Handle);
        Theme.Changed += painters.Run;
        Config.Changed += OnConfig;
        I18n.Changed += Build;
        Closed += (_, _) =>
        {
            Theme.Changed -= painters.Run; Config.Changed -= OnConfig; I18n.Changed -= Build;
            if (restartAfter) App.Restart("--ask-notifications");
        };
        Build();
    }

    void OnConfig(string key)
    {
        painters.Run();
        if (key is "weather.city" or "modules.weather" or "appearance.theme") Dispatcher.BeginInvoke(Build);
    }

    public void GoTo(int s) { step = Math.Clamp(s, 0, Steps - 1); Build(); }

    void Build()
    {
        painters.Clear();
        Title = "Ostrov — " + I18n.Tr("welcome.title");
        body.Children.Clear();
        painters.Add(() =>
        {
            Background = Theme.Brush(Theme.Bg);
            bar.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.035));
        });
        switch (step)
        {
            case 0: Hello(); break;
            case 1: Look(); break;
            case 2: WeatherStep(); break;
            case 3: Start(); break;
            default: Done(); break;
        }
        // dots and buttons
        dots.Children.Clear();
        for (var i = 0; i < Steps; i++)
        {
            var d = new Border { Width = i == step ? 18 : 7, Height = 7, CornerRadius = new CornerRadius(3.5), Margin = new Thickness(0, 0, 6, 0) };
            var sel = i == step;
            painters.Add(() => d.Background = Theme.Brush(sel ? Theme.A8 : Theme.Alpha(Theme.Text, 0.2)));
            dots.Children.Add(d);
        }
        buttons.Children.Clear();
        if (step == 0)
        {
            var skip = new SButton(painters, I18n.Tr("welcome.skip")) { Margin = new Thickness(0, 0, 8, 0), Clicked = Close };
            buttons.Children.Add(skip);
        }
        else buttons.Children.Add(new SButton(painters, I18n.Tr("welcome.back")) { Margin = new Thickness(0, 0, 8, 0), Clicked = () => GoTo(step - 1) });
        buttons.Children.Add(step < Steps - 1
            ? new SButton(painters, I18n.Tr("welcome.next"), primary: true) { Clicked = () => GoTo(step + 1) }
            : new SButton(painters, I18n.Tr("welcome.finish"), primary: true, glyph: "\ue184") { Clicked = Close });
    }

    void Head(string title, string text)
    {
        var t = S.Text(title, 26, FontWeights.SemiBold);
        t.FontFamily = Theme.Display;
        var x = S.Text(text, 14, wrap: true);
        x.Margin = new Thickness(0, 10, 0, 22);
        x.LineHeight = 21;
        painters.Add(() => { t.Foreground = Theme.Brush(Theme.Text); x.Foreground = Theme.Brush(Theme.Dim); });
        body.Children.Add(t); body.Children.Add(x);
    }

    Pb Group() => new(body, painters);

    void Hello()
    {
        Head(I18n.Tr("welcome.hello.title"), I18n.Tr("win.welcome.helloText"));
        var b = Group();
        b.Section(I18n.Tr("settings.general.language"));
        b.Row(I18n.Tr("settings.general.languageLabel"), null, new SSegment(painters,
            new[] { ("auto", I18n.Tr("settings.general.langAuto")), ("ru", "Русский"), ("en", "English") },
            () => Config.Str("language", "auto"), v => Config.Set("language", v)));
    }

    void Look()
    {
        Head(I18n.Tr("welcome.look.title"), I18n.Tr("win.welcome.lookText"));
        body.Children.Add(new ThemeGrid(painters));
        var b = Group();
        b.Section(I18n.Tr("settings.appearance.capsule"));
        b.Row(I18n.Tr("settings.appearance.opacity"), I18n.Tr("settings.appearance.opacityDesc"),
            new SSlider(painters, 5, 100, 1, () => Config.Num("appearance.opacity", 88), v => Config.Set("appearance.opacity", v), v => Math.Round(v) + "%"));
    }

    void WeatherStep()
    {
        Head(I18n.Tr("welcome.weather.title"), I18n.Tr("welcome.weather.text"));
        var b = Group();
        b.Section("");
        b.Row(I18n.Tr("settings.weather.on"), I18n.Tr("settings.weather.onDesc"), new SSwitch(painters, () => Config.Bool("modules.weather", true), v => Config.Set("modules.weather", v)));
        if (!Weather.Enabled) return;
        var city = Config.Str("weather.city");
        b.Row(city != "" ? city : I18n.Tr("settings.weather.noCity"), city == "" ? I18n.Tr("settings.weather.noCityDesc") : null, null);
        b.Block(new CitySearch(painters));
    }

    void Start()
    {
        Head(I18n.Tr("win.welcome.startTitle"), I18n.Tr("win.welcome.startText"));
        var b = Group();
        b.Section("");
        b.Row(I18n.Tr("win.tray.autostart"), I18n.Tr("win.settings.autostartDesc"), new SSwitch(painters, () => Autostart.Enabled, v => Autostart.Enabled = v));
        b.Section(I18n.Tr("win.settings.hotkeys"));
        b.Row(I18n.Tr("win.settings.hkPlayer"), null, new HotkeyBox(painters, "hotkeys.player"));
        b.Row(I18n.Tr("win.settings.hkCc"), null, new HotkeyBox(painters, "hotkeys.controlCenter"));
        b.Footer(I18n.Tr("win.settings.hkFooter"));
        // notifications need the identity package once; Ostrov restarts with it when the setup closes
        var state = Identity.State();
        if (state is "off" or "stale" || restartAfter)
        {
            b.Section(I18n.Tr("settings.pages.notifications"));
            var btn = new SButton(painters, I18n.Tr(restartAfter ? "win.welcome.notifReady" : "win.notif.enable"), primary: !restartAfter);
            var error = "";
            btn.Clicked = async () =>
            {
                if (restartAfter) return;
                btn.Text = I18n.Tr("win.notif.working");
                error = await Identity.Register() ?? "";
                restartAfter = error == "";
                btn.Text = I18n.Tr(restartAfter ? "win.welcome.notifReady" : "win.notif.enable");
                painters.Run();
            };
            b.StatusRow(I18n.Tr("settings.notif.on"), () => error != "" ? I18n.Tr("win.notif.s_error", ("e", error))
                : I18n.Tr(restartAfter ? "win.welcome.notifAfter" : "win.welcome.notifDesc"), btn);
        }
    }
    bool restartAfter;

    void Done()
    {
        Head(I18n.Tr("welcome.done.title"), I18n.Tr("welcome.done.text"));
        var tips = new[]
        {
            ("\ue7c8", I18n.Tr("welcome.done.hover"), I18n.Tr("welcome.done.hoverDesc")),
            ("\ue332", I18n.Tr("welcome.done.right"), I18n.Tr("win.welcome.rightDesc")),
            ("\ue270", I18n.Tr("welcome.done.gear"), I18n.Tr("win.welcome.gearDesc")),
        };
        foreach (var (icon, title, desc) in tips)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            var badge = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), VerticalAlignment = VerticalAlignment.Top };
            var ic = new TextBlock { Text = icon, FontFamily = Theme.Icons, FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            badge.Child = ic;
            var col = new StackPanel();
            var t = S.Text(title, 15, FontWeights.SemiBold);
            var d = S.Text(desc, 13, wrap: true);
            d.Margin = new Thickness(0, 2, 0, 0);
            col.Children.Add(t); col.Children.Add(d);
            Grid.SetColumn(col, 1);
            row.Children.Add(badge); row.Children.Add(col);
            painters.Add(() =>
            {
                badge.Background = Theme.Brush(Theme.Alpha(Theme.A8, 0.2));
                ic.Foreground = Theme.Brush(Theme.A8);
                t.Foreground = Theme.Brush(Theme.Text);
                d.Foreground = Theme.Brush(Theme.Dim);
            });
            body.Children.Add(row);
        }
        var again = S.Text(I18n.Tr("win.welcome.again"), 12.5, wrap: true);
        again.Margin = new Thickness(0, 6, 0, 0);
        painters.Add(() => again.Foreground = Theme.Brush(Theme.Faint));
        body.Children.Add(again);
    }

    public FrameworkElement Shot => (FrameworkElement)Content;
}
