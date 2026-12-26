// The tray icon: version, autostart, log folder, quit.
using System;
using System.Diagnostics;
using System.Reflection;
using Ostrov.Core;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace Ostrov;

public sealed class Tray : IDisposable
{
    readonly Forms.NotifyIcon icon;

    public Tray()
    {
        icon = new Forms.NotifyIcon { Icon = LoadIcon(), Text = "Ostrov", Visible = true };
        icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) App.OpenSettings(""); };
        Build();
        I18n.Changed += Build;
    }

    static Drawing.Icon LoadIcon()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ostrov.ico");
        return s != null ? new Drawing.Icon(s, Forms.SystemInformation.SmallIconSize) : Drawing.SystemIcons.Application;
    }

    void Build()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(new Forms.ToolStripMenuItem("Ostrov " + App.Version) { Enabled = false });
        menu.Items.Add(new Forms.ToolStripSeparator());
        var settings = new Forms.ToolStripMenuItem(I18n.Tr("win.tray.settings")) { Font = new Drawing.Font(Forms.Control.DefaultFont, Drawing.FontStyle.Bold) };
        settings.Click += (_, _) => App.OpenSettings("");
        menu.Items.Add(settings);
        var timer = new Forms.ToolStripMenuItem(I18n.Tr("timer.timer"));
        foreach (var min in new[] { 1, 5, 10, 25 })
        {
            var m = min;
            var it = new Forms.ToolStripMenuItem(I18n.Tr("timer.min", ("n", m)));
            it.Click += (_, _) => App.Call("timer", m.ToString());
            timer.DropDownItems.Add(it);
        }
        var sw = new Forms.ToolStripMenuItem(I18n.Tr("timer.stopwatch"));
        sw.Click += (_, _) => App.Call("stopwatch");
        timer.DropDownItems.Add(sw);
        menu.Items.Add(timer);
        var auto = new Forms.ToolStripMenuItem(I18n.Tr("win.tray.autostart")) { CheckOnClick = true, Checked = Autostart.Enabled };
        auto.CheckedChanged += (_, _) => Autostart.Enabled = auto.Checked;
        menu.Items.Add(auto);
        var log = new Forms.ToolStripMenuItem(I18n.Tr("win.tray.log"));
        log.Click += (_, _) => Open(Paths.Local);
        menu.Items.Add(log);
        menu.Items.Add(new Forms.ToolStripSeparator());
        var quit = new Forms.ToolStripMenuItem(I18n.Tr("win.tray.quit"));
        quit.Click += (_, _) => System.Windows.Application.Current.Shutdown();
        menu.Items.Add(quit);
        // keep the autostart tick in step with changes made elsewhere
        menu.Opening += (_, _) => auto.Checked = Autostart.Enabled;
        var old = icon.ContextMenuStrip;
        icon.ContextMenuStrip = menu;
        old?.Dispose();
        icon.Text = "Ostrov";
    }

    static void Open(string path)
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true }); }
        catch (Exception e) { Log.Error("tray: open " + path, e); }
    }

    public void Dispose()
    {
        icon.Visible = false;
        icon.ContextMenuStrip?.Dispose();
        icon.Dispose();
    }
}
