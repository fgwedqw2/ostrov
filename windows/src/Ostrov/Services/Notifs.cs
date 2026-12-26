// Notifications in the island: a copy of the toasts Windows gets, read with UserNotificationListener.
// Windows hands them only to an app with package identity (see Identity) that the user allowed
// (Settings > Privacy & security > Notifications). New ones show up in the change event where Windows
// delivers it to a desktop app, and in a light poll of the list otherwise.
// During a Dota 2 or CS2 match (notifications.gameDnd) they wait, and the island says how many came.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Ostrov.Core;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace Ostrov.Services;

public static class Notifs
{
    public sealed record Notif(uint Id, string App, string Aumid, string Title, string Body, ImageSource? Icon);

    public static Notif? Current { get; private set; }
    /// <summary>on, ask (not decided yet), denied, noIdentity, restart, error, off (module off).</summary>
    public static string Status { get; private set; } = "noIdentity";
    public static string Error { get; private set; } = "";
    public static event Action? Changed;

    static UserNotificationListener? listener;
    static readonly HashSet<uint> seen = new();
    static readonly DispatcherTimer poll = new() { Interval = TimeSpan.FromMilliseconds(1500) };
    static readonly DispatcherTimer hide = new();
    static Dispatcher ui = Dispatcher.CurrentDispatcher;
    static bool busy, primed, hovered;
    static int held;

    public static bool Enabled => Config.Bool("modules.notifications", true);
    static int TimeoutMs => (int)Math.Max(2, Config.Num("notifications.timeout", 5)) * 1000;
    public static bool GameHold => Config.Bool("notifications.gameDnd", true) && (Dota.Live || Cs2.Live);

    public static void Start(bool askAccess)
    {
        ui = Dispatcher.CurrentDispatcher;
        hide.Tick += (_, _) => Close();
        poll.Tick += (_, _) => _ = Poll();
        _ = Init(askAccess);
    }

    /// <summary>Connect to the listener; with ask, Windows asks the user once if it may.</summary>
    public static async Task Init(bool ask)
    {
        poll.Stop();
        if (!Identity.Has)
        {
            Status = Identity.State() == "restart" ? "restart" : "noIdentity";
            Changed?.Invoke();
            return;
        }
        try
        {
            listener ??= UserNotificationListener.Current;
            var access = listener.GetAccessStatus();
            if (access == UserNotificationListenerAccessStatus.Unspecified && ask) access = await listener.RequestAccessAsync();
            Status = access switch
            {
                UserNotificationListenerAccessStatus.Allowed => "on",
                UserNotificationListenerAccessStatus.Denied => "denied",
                _ => "ask",
            };
        }
        catch (Exception e) { Status = "error"; Error = e.Message.Trim(); Log.Warn("notifs: " + e.Message); }
        Log.Info("notifs: " + Status);
        if (Status == "on")
        {
            primed = false;
            await Poll();                                        // what is already there stays there
            try
            {
                listener!.NotificationChanged += (_, _) => ui.BeginInvoke(() => _ = Poll());
                poll.Interval = TimeSpan.FromSeconds(5);         // the event works: the poll only backs it up
            }
            catch (Exception e) { Log.Info("notifs: no change event (" + e.Message.Trim() + "), polling"); }
            poll.Start();
        }
        Changed?.Invoke();
    }

    static async Task Poll()
    {
        if (busy || listener == null) return;
        busy = true;
        try
        {
            var list = await listener.GetNotificationsAsync(NotificationKinds.Toast);
            var fresh = list.Where(n => !seen.Contains(n.Id)).OrderBy(n => n.CreationTime).ToList();
            seen.IntersectWith(list.Select(n => n.Id));
            foreach (var n in fresh) seen.Add(n.Id);
            if (primed)
                foreach (var n in fresh.Where(n => n.CreationTime > DateTimeOffset.Now.AddMinutes(-2)))
                    Incoming(await Read(n));
            primed = true;
        }
        catch (Exception e) { Log.Warn("notifs: read: " + e.Message); }
        finally { busy = false; }
    }

    static async Task<Notif> Read(UserNotification n)
    {
        string app = "", aumid = "", title = "", body = "";
        ImageSource? icon = null;
        try { app = n.AppInfo.DisplayInfo.DisplayName; aumid = n.AppInfo.AppUserModelId; } catch { }
        try
        {
            var binding = n.Notification?.Visual?.GetBinding(KnownNotificationBindings.ToastGeneric);
            var texts = binding?.GetTextElements().Select(t => Clean(t.Text)).Where(s => s != "").ToList() ?? new();
            title = texts.FirstOrDefault() ?? "";
            body = string.Join(" · ", texts.Skip(1));
        }
        catch { }
        try
        {
            var logo = n.AppInfo.DisplayInfo.GetLogo(new Windows.Foundation.Size(96, 96));
            using var stream = await logo.OpenReadAsync();
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.StreamSource = System.IO.WindowsRuntimeStreamExtensions.AsStreamForRead(stream);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth = 96;
            bmp.EndInit();
            bmp.Freeze();
            icon = bmp;
        }
        catch { }
        return new Notif(n.Id, app, aumid, title, body, icon);
    }

    static string Clean(string? s) => string.Join(' ', (s ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    // ------------------------------------------------------------------ incoming -> shown
    static void Incoming(Notif x)
    {
        Remember(x.App);
        if (!Enabled || x.Title == "") return;
        if (Config.Node("notifications.blocklist") is JsonArray block
            && block.Any(b => b != null && string.Equals(b.ToString(), x.App, StringComparison.OrdinalIgnoreCase))) return;
        if (GameHold || Fullscreen.Active) { if (GameHold) held++; return; }
        Show(x);
    }

    static void Show(Notif x)
    {
        Current = x;
        hide.Stop();
        hide.Interval = TimeSpan.FromMilliseconds(TimeoutMs);
        if (!hovered) hide.Start();
        Changed?.Invoke();
    }

    /// <summary>The island is under the mouse: the notification stays until it leaves.</summary>
    public static void Hover(bool on)
    {
        hovered = on;
        if (Current == null) return;
        hide.Stop();
        if (!on) hide.Start();
    }

    public static void Close()
    {
        hide.Stop();
        if (Current == null) return;
        Current = null;
        Changed?.Invoke();
    }

    /// <summary>Click: bring its app up (shell:AppsFolder starts or activates it by its app id).</summary>
    public static void Activate()
    {
        var x = Current;
        Close();
        if (x == null || x.Aumid == "" || !Config.Bool("notifications.clickToFocus", true)) return;
        try { Process.Start(new ProcessStartInfo("explorer.exe", @"shell:AppsFolder\" + x.Aumid) { UseShellExecute = false }); }
        catch (Exception e) { Log.Warn("notifs: open " + x.Aumid + ": " + e.Message); }
    }

    /// <summary>Settings and the self-test: a sample without Windows.</summary>
    public static void Sample(string title, string body, ImageSource? icon = null) =>
        Show(new Notif(0, "Ostrov", "", title, body, icon));

    /// <summary>The island is back in view after a match: say how many came in meanwhile.</summary>
    public static void ReleaseHeld()
    {
        if (GameHold || held == 0) return;
        var k = held;
        held = 0;
        Pops.Show("\ue0ce", Theme.A8, I18n.Tr("notif.whileAway"), I18n.Tr("notif.count", ("n", k)));
    }

    // apps seen lately, for the block list in settings (newest first, 12 kept)
    public static List<string> RecentApps =>
        Store.Node("recentApps") is JsonArray a ? a.Select(x => x?.ToString() ?? "").Where(s => s != "").ToList() : new();
    static void Remember(string app)
    {
        if (app == "") return;
        var list = RecentApps;
        if (list.FirstOrDefault() == app) return;
        list.Remove(app);
        list.Insert(0, app);
        Store.Set("recentApps", new JsonArray(list.Take(12).Select(s => (JsonNode?)JsonValue.Create(s)).ToArray()));
    }

    /// <summary>Open Windows' notification settings (to turn the system banners off: the island shows them).</summary>
    public static void OpenWindowsSettings(string page = "ms-settings:notifications")
    {
        try { Process.Start(new ProcessStartInfo(page) { UseShellExecute = true }); }
        catch (Exception e) { Log.Warn("notifs: " + e.Message); }
    }
}
