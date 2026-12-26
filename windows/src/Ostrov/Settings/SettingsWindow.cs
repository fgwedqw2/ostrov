// The settings window: pages on the left, rows on the right, every change applied at once
// (the config is saved shortly after). Opened from the tray, the Control Center's gear, or
// Ostrov.exe --call settings.
using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ostrov.Core;
using Ostrov.Services;

namespace Ostrov.Settings;

public sealed class SettingsWindow : Window
{
    static SettingsWindow? inst;
    public static readonly (string id, string icon)[] PageList =
    {
        ("general", "\ue270"), ("appearance", "\ue6c8"), ("island", "\ue7c8"), ("music", "\ue340"),
        ("notifications", "\ue0ce"), ("weather", "\ue540"), ("timer", "\ue492"), ("games", "\ue26e"), ("about", "\ue2ce"),
    };

    readonly Painters painters = new();
    readonly StackPanel nav = new() { Margin = new Thickness(12, 16, 12, 12) };
    readonly Border sidebar = new() { Width = 230 };
    readonly StackPanel content = new() { Margin = new Thickness(36, 28, 36, 36), MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Left };
    readonly ScrollViewer scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    string current = "general";

    public static void Open(string page)
    {
        if (inst == null) { inst = new SettingsWindow(); inst.Closed += (_, _) => inst = null; }
        inst.Go(page == "" ? inst.current : page);
        inst.Show();
        if (inst.WindowState == WindowState.Minimized) inst.WindowState = WindowState.Normal;
        inst.Activate();
    }

    public static SettingsWindow? Current => inst;

    public SettingsWindow()
    {
        Width = 920; Height = 660; MinWidth = 760; MinHeight = 500;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = Theme.Font;
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        Icon = AppIcon();
        var root = new DockPanel();
        sidebar.Child = new ScrollViewer { Content = nav, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        DockPanel.SetDock(sidebar, Dock.Left);
        root.Children.Add(sidebar);
        scroll.Content = content;
        root.Children.Add(scroll);
        Content = root;
        SourceInitialized += (_, _) => DarkTitleBar(new WindowInteropHelper(this).Handle);
        Config.Changed += OnConfig;
        Theme.Changed += painters.Run;
        I18n.Changed += Rebuild;
        Hotkeys.Changed += Rebuild;
        // game status lines follow the listener and the matches without rebuilding the page
        Gsi.Changed += painters.Run;
        Notifs.Changed += painters.Run;
        Dota.Changed += LiveStatus;
        Cs2.Changed += LiveStatus;
        Closed += (_, _) =>
        {
            Config.Changed -= OnConfig; Theme.Changed -= painters.Run; I18n.Changed -= Rebuild; Hotkeys.Changed -= Rebuild;
            Gsi.Changed -= painters.Run; Notifs.Changed -= painters.Run; Dota.Changed -= LiveStatus; Cs2.Changed -= LiveStatus;
        };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && Keyboard.FocusedElement is not HotkeyBox) Close(); };
    }

    void OnConfig(string key)
    {
        painters.Run();
        // pages whose rows depend on a choice (custom colours appear with the custom theme...)
        if (key is "appearance.theme" or "weather.city" or "modules.weather") Dispatcher.BeginInvoke(Rebuild);
    }

    void Rebuild() => Go(current, keepScroll: true);

    bool wasLive;
    void LiveStatus()
    {
        var live = Dota.Live || Cs2.Live;
        if (live != wasLive && current == "games") painters.Run();
        wasLive = live;
    }

    public void Go(string page, bool keepScroll = false)
    {
        if (Array.FindIndex(PageList, p => p.id == page) < 0) page = "general";
        var offset = scroll.VerticalOffset;
        current = page;
        painters.Clear();
        Title = "Ostrov — " + I18n.Tr("settings.title");
        painters.Add(() =>
        {
            Background = Theme.Brush(Theme.Bg);
            sidebar.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.035));
            Foreground = Theme.Brush(Theme.Text);
        });
        BuildNav();
        content.Children.Clear();
        var title = S.Text(I18n.Tr("settings.pages." + page), 26, FontWeights.SemiBold);
        title.FontFamily = Theme.Display;
        title.Margin = new Thickness(0, 0, 0, 6);
        content.Children.Add(title);
        painters.Add(() => title.Foreground = Theme.Brush(Theme.Text));
        Pages.Build(page, new Pb(content, painters), painters, this);
        if (keepScroll) scroll.ScrollToVerticalOffset(offset); else scroll.ScrollToTop();
    }

    void BuildNav()
    {
        nav.Children.Clear();
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 18) };
        var logo = new Image { Source = AppIcon(), Width = 26, Height = 26, Margin = new Thickness(0, 0, 10, 0) };
        var name = S.Text("Ostrov", 17, FontWeights.SemiBold);
        name.FontFamily = Theme.Display;
        name.VerticalAlignment = VerticalAlignment.Center;
        head.Children.Add(logo); head.Children.Add(name);
        nav.Children.Add(head);
        painters.Add(() => name.Foreground = Theme.Brush(Theme.Text));
        foreach (var (id, icon) in PageList)
        {
            var pid = id;
            var b = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 2), Cursor = Cursors.Hand, Background = Brushes.Transparent };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            var ic = new TextBlock { Text = icon, FontFamily = Theme.Icons, FontSize = 16, Width = 26, VerticalAlignment = VerticalAlignment.Center };
            var t = S.Text(I18n.Tr("settings.pages." + id), 14, FontWeights.Medium);
            t.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(ic); row.Children.Add(t);
            b.Child = row;
            b.MouseLeftButtonUp += (_, e) => { e.Handled = true; Go(pid); };
            b.MouseEnter += (_, _) => Paint();
            b.MouseLeave += (_, _) => Paint();
            void Paint()
            {
                var sel = pid == current;
                b.Background = sel ? Theme.Brush(Theme.Alpha(Theme.Text, 0.1)) : b.IsMouseOver ? Theme.Brush(Theme.Alpha(Theme.Text, 0.05)) : Brushes.Transparent;
                ic.Foreground = Theme.Brush(sel ? Theme.A8 : Theme.Dim);
                t.Foreground = Theme.Brush(sel ? Theme.Text : Theme.Dim);
            }
            painters.Add(Paint);
            nav.Children.Add(b);
        }
    }

    public static ImageSource? AppIcon()
    {
        try
        {
            var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ostrov.ico");
            return s == null ? null : BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        }
        catch { return null; }
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    public static void DarkTitleBar(IntPtr hwnd)
    {
        var on = 1;
        try { DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int)); } catch { }   // DWMWA_USE_IMMERSIVE_DARK_MODE
    }

    public static void OpenPath(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception e) { Log.Error("open " + path, e); }
    }

    // ------------------------------------------------------------------ the self-test renders pages
    public FrameworkElement Shot => (FrameworkElement)Content;
}

/// <summary>Lays out a page: section titles, rounded groups of rows, footers.</summary>
public sealed class Pb
{
    readonly StackPanel root;
    readonly Painters p;
    StackPanel? group;

    public Pb(StackPanel root, Painters p) { this.root = root; this.p = p; }

    public void Section(string title)
    {
        var t = S.Text(title, 13, FontWeights.SemiBold);
        t.Margin = new Thickness(4, 22, 0, 8);
        var b = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(18, 2, 18, 2) };
        group = new StackPanel();
        b.Child = group;
        p.Add(() => { t.Foreground = Theme.Brush(Theme.Dim); b.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.05)); });
        root.Children.Add(t);
        root.Children.Add(b);
    }

    void Separate()
    {
        if (group == null) Section("");
        if (group!.Children.Count == 0) return;
        var line = new Border { Height = 1 };
        p.Add(() => line.Background = Theme.Brush(Theme.Alpha(Theme.Text, 0.07)));
        group.Children.Add(line);
    }

    /// <summary>A row whose description changes (a status line), repainted with the theme.</summary>
    public void StatusRow(string title, Func<string> desc, UIElement? control)
    {
        Row(title, " ", control);
        var g = (Grid)group!.Children[^1];
        var d = (TextBlock)((StackPanel)g.Children[0]).Children[1];
        p.Add(() => d.Text = desc());
    }

    public void Row(string title, string? desc, UIElement? control)
    {
        Separate();
        var g = new Grid { Margin = new Thickness(0, 12, 0, 12), MinHeight = 28 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 18, 0) };
        var t = S.Text(title, 14, FontWeights.Medium, wrap: true);
        left.Children.Add(t);
        TextBlock? d = null;
        if (!string.IsNullOrEmpty(desc)) { d = S.Text(desc, 12.5, wrap: true); d.Margin = new Thickness(0, 3, 0, 0); left.Children.Add(d); }
        g.Children.Add(left);
        if (control != null) { Grid.SetColumn(control, 1); g.Children.Add(control); }
        p.Add(() => { t.Foreground = Theme.Brush(Theme.Text); if (d != null) d.Foreground = Theme.Brush(Theme.Dim); });
        group!.Children.Add(g);
    }

    public void Block(UIElement el)
    {
        Separate();
        if (el is FrameworkElement fe) fe.Margin = new Thickness(0, 14, 0, 12);
        group!.Children.Add(el);
    }

    /// <summary>Anything outside the groups (the about page's header).</summary>
    public void Raw(UIElement el) => root.Children.Add(el);

    public void Footer(string text)
    {
        var t = S.Text(text, 12.5, wrap: true);
        t.Margin = new Thickness(4, 8, 0, 0);
        p.Add(() => t.Foreground = Theme.Brush(Theme.Faint));
        root.Children.Add(t);
    }
}
