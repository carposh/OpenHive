using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text.Json;

namespace OpenHive;

public record Order(string[] Programs, int Key, int Delay, string Run);

public class Link(string pipeName, int ownSession)
{
    public static readonly string PipeName = "OpenHive-" + Environment.UserName;

    StreamWriter? agent;

    public event Action? AgentConnected;
    public event Action<string>? AgentSaid;
    public event Action? OpenedAgain;

    public bool HasAgent => agent != null;

    public async void Listen()
    {
        while (true)
        {
            var pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                await pipe.WaitForConnectionAsync();
                Serve(pipe);
            }
            catch (IOException)
            {
                pipe.Dispose();
            }
        }
    }

    async void Serve(NamedPipeServerStream pipe)
    {
        StreamWriter? writer = null;
        try
        {
            using (pipe)
            {
                var reader = new StreamReader(pipe);
                writer = new StreamWriter(pipe) { AutoFlush = true };
                var isSame = await reader.ReadLineAsync() == ownSession.ToString();
                await writer.WriteLineAsync(isSame ? "same" : "agent");
                if (isSame)
                {
                    OpenedAgain?.Invoke();
                    return;
                }
                agent = writer;
                AgentConnected?.Invoke();
                while (await reader.ReadLineAsync() is { } line) AgentSaid?.Invoke(line);
            }
        }
        catch (IOException) { }
        finally
        {
            if (agent == writer) agent = null;
        }
    }

    public void Send(Order order) => Write(JsonSerializer.Serialize(order, OrderJson.Default.Order));

    public void Press(int key) => Write("press " + key);

    public void LogOff() => Write("logoff");

    void Write(string line)
    {
        try { agent?.WriteLine(line); }
        catch (IOException) { agent = null; }
    }
}

public static class Agent
{
    static readonly TimeSpan SettleTime = TimeSpan.FromSeconds(2);
    static readonly TimeSpan NatroWait = TimeSpan.FromSeconds(30);

    public static bool Run(string pipeName, int session, int firstWait, bool stay)
    {
        var wait = firstWait;
        string? lastRun = null;
        while (true)
        {
            try
            {
                using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.CurrentUserOnly | PipeOptions.Asynchronous);
                pipe.Connect(wait);
                var reader = new StreamReader(pipe);
                var writer = new StreamWriter(pipe) { AutoFlush = true };
                writer.WriteLine(session);
                if (reader.ReadLine() != "agent") return true;
                wait = Timeout.Infinite;
                while (reader.ReadLine() is { } line)
                {
                    if (line == "logoff") Native.LogOffHere();
                    else if (line.StartsWith("press ")) Press(int.Parse(line[6..]), writer, stay);
                    else if (JsonSerializer.Deserialize(line, OrderJson.Default.Order) is { } order && order.Run != lastRun)
                    {
                        Launch(lastRun == null ? order : order with { Programs = [] }, writer, stay);
                        lastRun = order.Run;
                    }
                }
            }
            catch (TimeoutException) { return false; }
            catch (IOException) when (wait == Timeout.Infinite) { }
            catch (IOException) { return false; }
            if (!stay) return true;
            Thread.Sleep(2000);
        }
    }

    static void Launch(Order order, StreamWriter reply, bool helpNatro)
    {
        foreach (var program in order.Programs)
        {
            try
            {
                Process.Start(new ProcessStartInfo(program) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(program) })?.Dispose();
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception or FileNotFoundException)
            {
                reply.WriteLine("failed " + Path.GetFileNameWithoutExtension(program));
            }
        }
        if (order.Key == 0) return;
        Task.Run(() =>
        {
            var latest = DateTime.Now.AddSeconds(order.Delay);
            while (DateTime.Now < latest)
            {
                if (Native.IsClaimed(order.Key))
                {
                    Thread.Sleep(SettleTime);
                    break;
                }
                Thread.Sleep(250);
            }
            Press(order.Key, reply, helpNatro);
        });
    }

    static void Press(int key, StreamWriter reply, bool helpNatro)
    {
        var isPressed = Native.PressKey((ushort)key);
        if (helpNatro) Task.Run(MakeSureNatroStarted);
        reply.WriteLine((isPressed ? "pressed " : "blocked ") + key);
    }

    static void MakeSureNatroStarted()
    {
        var latest = DateTime.Now + NatroWait;
        while (Native.FindNatro() == IntPtr.Zero && DateTime.Now < latest) Thread.Sleep(250);
        Thread.Sleep(SettleTime);
        var natro = Native.FindNatro();
        if (natro != IntPtr.Zero) Native.StartNatro(natro);
    }
}
