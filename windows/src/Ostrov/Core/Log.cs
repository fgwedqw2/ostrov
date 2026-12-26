// A plain text log in %LOCALAPPDATA%\Ostrov\ostrov.log; the previous run's log is kept as ostrov.old.log.
using System;
using System.IO;

namespace Ostrov.Core;

public static class Log
{
    static readonly object Gate = new();
    static StreamWriter? writer;

    public static void Start()
    {
        try
        {
            if (File.Exists(Paths.LogFile)) File.Copy(Paths.LogFile, Path.ChangeExtension(Paths.LogFile, ".old.log"), true);
            writer = new StreamWriter(new FileStream(Paths.LogFile, FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true };
        }
        catch { writer = null; }   // a second copy or a locked file: log to nowhere rather than fail
    }

    public static void Info(string msg) => Write("INFO ", msg);
    public static void Warn(string msg) => Write("WARN ", msg);
    public static void Error(string msg, Exception? e = null) => Write("ERROR", e == null ? msg : msg + ": " + e);

    static void Write(string level, string msg)
    {
        var line = $"{DateTime.Now:HH:mm:ss.fff} {level} {msg}";
        lock (Gate)
        {
            try { writer?.WriteLine(line); } catch { }
        }
        System.Diagnostics.Debug.WriteLine(line);
    }
}
