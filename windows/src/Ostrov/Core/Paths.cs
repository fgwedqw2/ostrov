// Where Ostrov keeps its files. OSTROV_HOME moves all of them (the self-test uses a temp folder).
using System;
using System.IO;

namespace Ostrov.Core;

public static class Paths
{
    static readonly string? Home = Environment.GetEnvironmentVariable("OSTROV_HOME");

    /// <summary>%APPDATA%\Ostrov: config.json</summary>
    public static readonly string Roaming = Home ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Ostrov");
    /// <summary>%LOCALAPPDATA%\Ostrov: log, cache, extracted sounds</summary>
    public static readonly string Local = Home ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ostrov");

    public static string ConfigFile => Path.Combine(Roaming, "config.json");
    public static string LogFile => Path.Combine(Local, "ostrov.log");
    public static string Cache => Path.Combine(Local, "cache");
    public static string Exe => Environment.ProcessPath ?? "Ostrov.exe";

    static Paths()
    {
        Directory.CreateDirectory(Roaming);
        Directory.CreateDirectory(Local);
        Directory.CreateDirectory(Cache);
    }
}
