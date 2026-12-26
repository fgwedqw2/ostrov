// Ostrov for Windows.
//   Ostrov.exe                     start (a second copy only brings the first one forward)
//   Ostrov.exe --call FN [ARG]     send a command to the running copy: toggle, settings music, quit...
//   Ostrov.exe --selftest DIR      render every page to DIR as PNG and exit (CI)
//   Ostrov.exe --identity-probe F  write this process's package identity and notification access to F (self-test)
using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Ostrov.Core;
using Ostrov.Island;
using Ostrov.Panels;
using Ostrov.Services;

namespace Ostrov;

public partial class App : Application
{
    public static string Version { get; } =
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    Mutex? single;
    Tray? tray;
    IslandWindow? island;
    ControlCenter? cc;
    static Action<string>? openSettings;
    static IslandWindow? islandRef;

    /// <summary>Run an island command (the same ones as Ostrov.exe --call).</summary>
    public static string Call(string fn, string arg = "") => islandRef?.Call(fn, arg) ?? "not ready";

    /// <summary>Open the settings window on a page ("" for the first one).</summary>
    public static void OpenSettings(string page) => openSettings?.Invoke(page);
    readonly CancellationTokenSource stop = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var args = e.Args;
        var probe = Arg(args, "--identity-probe");
        if (probe != null) { SelfTest.Probe(probe); Shutdown(0); return; }
        var selftest = Arg(args, "--selftest");
        if (selftest != null) Environment.SetEnvironmentVariable("OSTROV_HOME", System.IO.Path.Combine(selftest, "home"));

        var call = Arg(args, "--call");
        if (call != null) Native.AttachConsole(Native.ATTACH_PARENT_PROCESS);
        // started directly while the identity package is registered here: start again through it
        if (selftest == null && call == null && !Identity.Has && Identity.State() == "restart"
            && Identity.Activate(string.Join(' ', args.Select(a => a.Contains(' ') ? "\"" + a + "\"" : a))))
        {
            Shutdown(0);
            return;
        }
        if (selftest == null)
        {
            single = new Mutex(true, @"Local\Ostrov-" + Environment.UserName, out var first);
            if (!first)
            {
                var reply = Ipc.Send(call ?? "show");
                if (call != null && reply != null) Console.WriteLine(reply);
                Shutdown(reply == null ? 1 : 0);
                return;
            }
            if (call != null) { Console.WriteLine("Ostrov is not running"); Shutdown(1); return; }
        }

        Log.Start();
        Log.Info($"ostrov {Version} on Windows {Environment.OSVersion.Version}, {(selftest != null ? "selftest" : "normal")}");
        DispatcherUnhandledException += (_, ev) => { Log.Error("ui", ev.Exception); ev.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, ev) => Log.Error("fatal", ev.ExceptionObject as Exception);
        TaskSchedulerUnhandled();

        Config.Load();
        I18n.Load();
        Theme.Load();
        Log.Info($"lang {I18n.Lang}, theme {Theme.Source}{(Config.FirstRun ? ", first run" : "")}");

        island = new IslandWindow();
        islandRef = island;
        if (selftest == null)
            island.HwndReady += h => Hotkeys.Start(h, new()
            {
                ["player"] = () => island.Call("toggle", ""),
                ["controlCenter"] = () => island.Call("cc", ""),
            });
        island.Show();

        if (selftest != null)
        {
            Sounds.Muted = true;
            _ = SelfTest.Run(island, selftest);
            return;
        }
        Lyrics.Start();
        Weather.Start();
        Dota.Start();
        Cs2.Start();
        Gsi.Start();
        Notifs.Start(askAccess: args.Contains("--ask-notifications"));
        Audio.Start();
        Fullscreen.Start();
        _ = Media.Start();
        cc = new ControlCenter(fn => island.Call(fn, ""));
        island.OpenControlCenter = cc.Toggle;
        openSettings = page => Settings.SettingsWindow.Open(page);
        tray = new Tray();
        Ipc.Serve(Handle, Dispatcher, stop.Token);
        // first start (no config yet): the setup, once the island is on screen
        if (Config.FirstRun)
        {
            var later = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
            later.Tick += (_, _) => { later.Stop(); Settings.Wizard.Open(); };
            later.Start();
        }
    }

    /// <summary>Start a fresh copy and quit this one (after the identity package is registered).</summary>
    public static void Restart(string args = "")
    {
        var app = (App)Current;
        try { app.single?.ReleaseMutex(); } catch { }
        app.single?.Dispose();
        app.single = null;
        Log.Info("restart " + args);
        if (Identity.State() is not ("restart" or "on") || !Identity.Activate(args))
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Paths.Exe, args) { UseShellExecute = false });
        app.Shutdown();
    }

    // "fn arg..." from Ostrov.exe --call
    string Handle(string line)
    {
        var parts = line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var fn = parts.Length > 0 ? parts[0] : "";
        var arg = parts.Length > 1 ? parts[1] : "";
        if (fn == "quit") { Dispatcher.BeginInvoke(() => Shutdown()); return "bye"; }
        return island?.Call(fn, arg) ?? "not ready";
    }

    static string? Arg(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        if (i < 0) return null;
        return string.Join(' ', args.Skip(i + 1).TakeWhile(a => !a.StartsWith("--")));
    }

    static void TaskSchedulerUnhandled() =>
        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, ev) => { Log.Error("task", ev.Exception); ev.SetObserved(); };

    protected override void OnExit(ExitEventArgs e)
    {
        stop.Cancel();
        tray?.Dispose();
        try { Config.SaveNow(); } catch { }
        Log.Info("exit " + e.ApplicationExitCode);
        single?.Dispose();
        base.OnExit(e);
    }
}
