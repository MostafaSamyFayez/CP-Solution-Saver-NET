using System.IO;
using System.IO.Pipes;

namespace CPSaver.App.Services;

/// <summary>
/// Keeps one copy of the app running. A second start (Start Menu, shortcut, "--quick" ...) passes its
/// command to the running copy through a named pipe and exits.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private readonly string _name;
    private readonly Mutex _mutex;
    private readonly CancellationTokenSource _cts = new();
    public bool IsFirst { get; }

    public SingleInstance(string name)
    {
        _name = name + "_" + Environment.UserName;
        _mutex = new Mutex(true, "Local\\" + _name, out var created);
        IsFirst = created;
    }

    /// <summary>Sends a command to the running copy. Returns false when it does not answer.</summary>
    public bool SendToRunning(string command)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", _name, PipeDirection.Out);
            client.Connect(3000);
            using var w = new StreamWriter(client) { AutoFlush = true };
            w.WriteLine(command);
            return true;
        }
        catch { return false; }
    }

    /// <summary>Listens for commands from later starts; <paramref name="onCommand"/> runs on a background thread.</summary>
    public void Listen(Action<string> onCommand)
    {
        _ = Task.Run(async () =>
        {
            while (!_cts.IsCancellationRequested)
            {
                try
                {
                    using var server = new NamedPipeServerStream(_name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    await server.WaitForConnectionAsync(_cts.Token).ConfigureAwait(false);
                    using var r = new StreamReader(server);
                    var line = await r.ReadLineAsync(_cts.Token).ConfigureAwait(false);
                    if (!string.IsNullOrWhiteSpace(line)) onCommand(line.Trim());
                }
                catch (OperationCanceledException) { break; }
                catch { await Task.Delay(200).ConfigureAwait(false); }
            }
        });
    }

    public void Dispose()
    {
        _cts.Cancel();
        if (IsFirst) { try { _mutex.ReleaseMutex(); } catch { } }
        _mutex.Dispose();
    }
}
