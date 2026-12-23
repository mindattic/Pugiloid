#nullable enable
using System.Net.WebSockets;
using System.Threading.Channels;

namespace ScrapFighter.Server;

/// <summary>
/// One connection. Its two loops only read and write the socket; everything it asks for is done on the hall's thread, so
/// nothing about rooms or bouts needs a lock.
/// </summary>
public sealed class Person(Hall hall, WebSocket ws)
{
    // Over two seconds of a bout. Somebody further behind than that isn't watching it any more.
    readonly Channel<byte[]> outbox = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(256) { SingleReader = true });
    readonly CancellationTokenSource gone = new();
    // A game sends at most sixty-odd a second; a line that stalled for a few seconds delivers them all at once.
    readonly Allowance messages = new(300, 90);

    // The hall's thread only, from here on.
    public readonly Allowance Asks = new(10, 1);
    public string Name = "";
    public bool Greeted;
    public Room? Room;
    public double HeardAt = hall.Ms, PingAt;
    public int Pings;
    public readonly Line Line = new();

    public async Task Run(CancellationToken aborted)
    {
        using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(aborted, gone.Token);
        Task sending = Send(either.Token);
        hall.Tell(this, null, true);
        try { await Receive(either.Token); }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException or IOException) { }
        hall.Tell(this, null, false);
        outbox.Writer.TryComplete();
        await sending;
    }

    async Task Receive(CancellationToken stop)
    {
        var buffer = new byte[Protocol.MostBytes];
        int have = 0;
        while (have < buffer.Length)
        {
            ValueWebSocketReceiveResult r = await ws.ReceiveAsync(buffer.AsMemory(have), stop);
            if (r.MessageType == WebSocketMessageType.Close) return;
            have += r.Count;
            if (!r.EndOfMessage) continue;
            if (!messages.Take() || r.MessageType != WebSocketMessageType.Text) return;
            // Stamped as it comes off the wire, not when the hall gets round to it.
            if (Message.Read(buffer.AsMemory(0, have), out Message m)) hall.Tell(this, m, true);
            have = 0;
        }
    }

    async Task Send(CancellationToken stop)
    {
        try
        {
            await foreach (byte[] m in outbox.Reader.ReadAllAsync(stop)) await ws.SendAsync(m, WebSocketMessageType.Text, true, stop);
            using var patience = new CancellationTokenSource(2000);
            await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, patience.Token);
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException or IOException or ObjectDisposedException or InvalidOperationException) { }
        // However it ended, the reading side has little more to wait for.
        gone.CancelAfter(2000);
    }

    public void Post(byte[] m)
    {
        if (!outbox.Writer.TryWrite(m)) gone.Cancel();
    }

    public void Refuse(string why, bool bye = false)
    {
        Post(Protocol.Make(Protocol.No, w =>
        {
            w.WriteString("why", why);
            w.WriteString("say", Protocol.Say(why));
            if (bye) w.WriteBoolean("bye", true);
        }));
        if (bye) HangUp();
    }

    /// <summary>Sends what's waiting, then closes.</summary>
    public void HangUp() => outbox.Writer.TryComplete();
}

/// <summary>What one connection is like, measured from here: the client's own word for it counts for nothing.</summary>
public sealed class Line
{
    /// <summary>One way, in ms. Past this a player is told their line is slow, and the rest of the delay is theirs to bear.</summary>
    public const double MostDelay = 100;
    /// <summary>A screen draws this much behind the news, to have two snapshots to move between.</summary>
    const int Between = Protocol.SnapshotEvery;
    const int Kept = 12;

    readonly double[] trips = new double[Kept], sentAt = new double[32];
    int answers, nextPing;

    /// <summary>The quickest half round trip lately, for the client to set its clock by.</summary>
    public double Quickest { get; private set; }
    public double OneWay { get; private set; }
    public bool Known => answers >= 4;
    public bool Slow => OneWay > MostDelay;
    /// <summary>In ticks, as the rules want them.</summary>
    public int Delay { get; private set; }
    public int Jitter { get; private set; } = 1;
    public int View => Delay + Between;

    public int Ping(double now)
    {
        sentAt[nextPing % sentAt.Length] = now;
        return nextPing++;
    }

    public void Pong(int n, double now)
    {
        if (n < 0 || n >= nextPing || n < nextPing - sentAt.Length || sentAt[n % sentAt.Length] < 0) return;
        trips[answers++ % Kept] = now - sentAt[n % sentAt.Length];
        sentAt[n % sentAt.Length] = -1;
        double[] sorted = trips.Take(Math.Min(answers, Kept)).Order().ToArray();
        Quickest = sorted[0] / 2;
        OneWay = sorted[sorted.Length / 2] / 2;
        Delay = (int)Math.Ceiling(Math.Min(OneWay, MostDelay) * Protocol.TicksPerMs);
        // How much later than usual a message can be. One held up by a lost packet is later than any margin worth waiting for.
        double late = sorted[(int)(sorted.Length * 0.8)] - sorted[sorted.Length / 2];
        Jitter = 1 + (int)Math.Min(3, Math.Ceiling(late * Protocol.TicksPerMs));
    }
}
