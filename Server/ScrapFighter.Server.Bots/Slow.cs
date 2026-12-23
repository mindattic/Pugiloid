#nullable enable
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace ScrapFighter.Server.Bots;

/// <summary>
/// A bad connection: a port that passes everything on to the server, late. Each way takes half the ping and some jitter, and
/// now and then a packet is lost, which over TCP means it and all behind it wait for it to be sent again.
/// </summary>
public sealed class Slow : IDisposable
{
    static readonly ConcurrentDictionary<Way, bool> ways = new();
    static readonly Thread pump = Start();
    readonly TcpListener door = new(IPAddress.Loopback, 0);
    readonly Wire wire;
    readonly int to;
    readonly List<Socket> lines = [];
    public int Port { get; }

    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);

    static Thread Start()
    {
        // Windows sleeps in steps of 16 ms unless it's asked not to. Linux doesn't need asking.
        if (OperatingSystem.IsWindows()) _ = timeBeginPeriod(1);
        var t = new Thread(() =>
        {
            while (true)
            {
                foreach (Way w in ways.Keys) w.Push();
                Thread.Sleep(1);
            }
        }) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
        t.Start();
        return t;
    }

    public static void Wake() => _ = pump;

    public Slow(Wire wire, int to)
    {
        this.wire = wire;
        this.to = to;
        door.Start();
        Port = ((IPEndPoint)door.LocalEndpoint).Port;
        _ = Accept();
    }

    async Task Accept()
    {
        try
        {
            while (true)
            {
                Socket near = await door.AcceptSocketAsync();
                var far = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                await far.ConnectAsync(IPAddress.Loopback, to);
                near.NoDelay = far.NoDelay = true;
                lock (lines) { lines.Add(near); lines.Add(far); }
                _ = new Way(wire, near, far).Read();
                _ = new Way(wire, far, near).Read();
            }
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException) { }
    }

    /// <summary>The cable comes out: no goodbye, both ends just find it gone.</summary>
    public void Cut()
    {
        lock (lines) { foreach (Socket s in lines) { s.LingerState = new LingerOption(true, 0); s.Dispose(); } lines.Clear(); }
    }

    public void Dispose() { door.Stop(); Cut(); }

    sealed class Way(Wire wire, Socket from, Socket to)
    {
        readonly ConcurrentQueue<(double At, byte[] Bytes)> queue = new();
        double last;

        static double Ms => Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency;

        public async Task Read()
        {
            ways[this] = true;
            var buffer = new byte[16384];
            try
            {
                int n;
                while ((n = await from.ReceiveAsync(buffer)) > 0)
                {
                    double at = Ms + wire.Ping / 2 + Random.Shared.NextDouble() * wire.Jitter;
                    if (Random.Shared.NextDouble() < wire.Loss) at += Math.Max(200, wire.Ping * 1.5);
                    last = Math.Max(last, at);
                    queue.Enqueue((last, buffer[..n]));
                }
            }
            catch (Exception e) when (e is SocketException or ObjectDisposedException) { }
            queue.Enqueue((Math.Max(last, Ms + wire.Ping / 2), []));
        }

        public void Push()
        {
            while (queue.TryPeek(out var next) && next.At <= Ms)
            {
                queue.TryDequeue(out _);
                try
                {
                    if (next.Bytes.Length == 0) { ways.TryRemove(this, out _); to.Shutdown(SocketShutdown.Send); }
                    else to.Send(next.Bytes);
                }
                catch (Exception e) when (e is SocketException or ObjectDisposedException) { ways.TryRemove(this, out _); return; }
            }
        }
    }
}
