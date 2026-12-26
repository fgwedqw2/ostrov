// Commands between copies of Ostrov: a second Ostrov.exe hands its command to the running one
// over a named pipe and exits. `Ostrov.exe --call toggle`, `--call settings music`, `--call quit`.
// The pipe is open to the current user only.
using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Ostrov.Core;

public static class Ipc
{
    static string PipeName => "ostrov-" + Environment.UserName;

    /// <summary>Answer commands until the app exits; handler runs on the UI thread and returns a reply.</summary>
    public static void Serve(Func<string, string> handler, Dispatcher ui, CancellationToken stop)
    {
        Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    using var pipe = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
                                                               PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await pipe.WaitForConnectionAsync(stop);
                    using var reader = new StreamReader(pipe, Encoding.UTF8, false, 1024, true);
                    using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, true) { AutoFlush = true };
                    var line = (await reader.ReadLineAsync(stop))?.Trim() ?? "";
                    var reply = line == "" ? "?" : await ui.InvokeAsync(() => handler(line));
                    await writer.WriteLineAsync(reply);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception e) { Log.Warn("ipc: " + e.Message); await Task.Delay(200); }
            }
        });
    }

    /// <summary>Send one command to the running Ostrov; null when none answers.</summary>
    public static string? Send(string command, int timeoutMs = 1500)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.CurrentUserOnly);
            pipe.Connect(timeoutMs);
            using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, true) { AutoFlush = true };
            using var reader = new StreamReader(pipe, Encoding.UTF8, false, 1024, true);
            writer.WriteLine(command);
            return reader.ReadLine();
        }
        catch { return null; }
    }
}
