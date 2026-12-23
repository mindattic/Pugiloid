#nullable enable
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;

namespace ScrapFighter.Server;

/// <summary>Everybody connected and every room, all worked by one thread, sixty times a second.</summary>
public sealed class Hall : IHostedService
{
    const int Resting = 400;               // a room's number isn't used again until this many others have been
    const double Silent = 5000, PingEvery = 500;

    readonly ConcurrentQueue<(Person Who, Message? What, bool Here, double At)> doorway = new();
    readonly HashSet<Person> people = [];
    readonly Dictionary<string, Room> rooms = [];
    readonly Queue<string> used = new();
    readonly long started = Stopwatch.GetTimestamp();
    readonly CancellationTokenSource stop = new();
    Thread? thread;
    byte[]? published;
    int publishedAt;

    public Limits Limits { get; } = new();
    public double Ms => Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    public string Health { get; private set; } = "{\"ok\":true}";

    public Task StartAsync(CancellationToken _)
    {
        thread = new Thread(Work) { IsBackground = true, Name = "Hall" };
        thread.Start();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken _)
    {
        stop.Cancel();
        thread?.Join(1000);
        return Task.CompletedTask;
    }

    /// <summary>From a connection's own thread. No message and here: it has just come in. Not here: it has gone.</summary>
    public void Tell(Person who, Message? what, bool here) => doorway.Enqueue((who, what, here, Ms));

    void Work()
    {
        int tick = 0;
        while (!stop.IsCancellationRequested)
        {
            int now = (int)(Ms * Protocol.TicksPerMs);
            while (doorway.TryDequeue(out var d)) Guarded(d.Who.Room, () => Hear(d.Who, d.What, d.Here, d.At));
            if (now > tick)
            {
                tick = now;
                foreach (Room r in rooms.Values.ToArray()) Guarded(r, () => r.Step(now));
                foreach (Person p in people.ToArray()) Look(p);
                Publish(now);
                if (now % 60 == 0) Health = $"{{\"ok\":true,\"v\":{Protocol.Version},\"people\":{people.Count},\"rooms\":{rooms.Count},\"bouts\":{rooms.Values.Count(r => r.Fighting)}}}";
            }
            Thread.Sleep(1);
        }
        foreach (Person p in people) p.HangUp();
    }

    /// <summary>A fault in one room must not take the others with it.</summary>
    void Guarded(Room? room, Action work)
    {
        try { work(); }
        catch (Exception e)
        {
            Console.Error.WriteLine($"Room {room?.Id ?? "-"}: {e}");
            if (room != null) Close(room);
        }
    }

    void Look(Person p)
    {
        double now = Ms;
        // A game that's still there answers a ping twice a second.
        if (now - p.HeardAt > Silent) { Gone(p); p.HangUp(); return; }
        if (!p.Greeted || now < p.PingAt) return;
        // A few quick ones first, so there's a clock and a measure before anyone can start a bout.
        p.PingAt = now + (p.Pings++ < 8 ? 80 : PingEvery);
        int n = p.Line.Ping(now);
        p.Post(Protocol.Make(Protocol.Ping, w => { w.WriteNumber("n", n); w.WriteNumber("k", Math.Round(now, 1)); w.WriteNumber("d", Math.Round(p.Line.Quickest, 1)); }));
    }

    void Hear(Person p, Message? what, bool here, double at)
    {
        if (!here) { Gone(p); p.HangUp(); return; }
        if (what is not Message m) { p.HeardAt = at; people.Add(p); return; }
        if (!people.Contains(p)) return;
        p.HeardAt = at;
        if (!p.Greeted)
        {
            string? why = m.Type != Protocol.Hello ? Protocol.Bad : m.Int("v") != Protocol.Version ? Protocol.Update : null;
            if (why != null) { p.Refuse(why, true); people.Remove(p); return; }
            p.Greeted = true;
            p.Name = Protocol.CleanName(m.Text("name"), Protocol.NameLength, "Pilot");
            p.Post(Protocol.Make(Protocol.Welcome, w => { w.WriteNumber("v", Protocol.Version); w.WriteString("name", p.Name); }));
            ShowLobby(p);
            return;
        }
        switch (m.Type)
        {
            case Protocol.Pong: p.Line.Pong(m.Int("n", -1), at); return;
            case Protocol.Input: p.Room?.Hear(p, m, (int)(at * Protocol.TicksPerMs)); return;
            case Protocol.Leave: p.Room?.Leave(p, true); return;
        }
        // The rest cost something, or could be used to guess with.
        if (!p.Asks.Take()) { p.Refuse(Protocol.TooFast); return; }
        switch (m.Type)
        {
            case Protocol.Create: Create(p, m); break;
            case Protocol.Join: Enter(p, m, true); break;
            case Protocol.Watch: Enter(p, m, false); break;
            case Protocol.Rejoin: Rejoin(p, m); break;
            case Protocol.Robot: p.Room?.UseRobot(p, m); break;
            case Protocol.Ready: p.Room?.SetReady(p, m.Yes("on")); break;
            default: p.Refuse(Protocol.Bad); break;
        }
    }

    void Gone(Person p)
    {
        people.Remove(p);
        p.Room?.Leave(p, false);
    }

    // ---------------------------------------------------------------- rooms

    /// <summary>Three digits: short enough to read out over the phone.</summary>
    string Number()
    {
        string id;
        do id = RandomNumberGenerator.GetInt32(100, 1000).ToString(); while (rooms.ContainsKey(id) || used.Contains(id));
        used.Enqueue(id);
        if (used.Count > Resting) used.Dequeue();
        return id;
    }

    void Create(Person p, Message m)
    {
        if (p.Room != null) { p.Refuse(Protocol.InRoom); return; }
        if (rooms.Count >= Limits.Rooms) { p.Refuse(Protocol.AllTaken); return; }
        if (Protocol.ReadRobot(m, "robot") is not RobotPlan robot) { p.Refuse(Protocol.BadRobot); return; }
        string pass = m.Text("pass");
        var r = new Room(this, Number(), Protocol.CleanName(m.Text("name"), Protocol.RoomNameLength, ""), pass[..Math.Min(pass.Length, Protocol.PasswordLength)]);
        rooms[r.Id] = r;
        r.Sit(p, robot);
    }

    void Enter(Person p, Message m, bool toFight)
    {
        if (p.Room != null) { p.Refuse(Protocol.InRoom); return; }
        if (!rooms.TryGetValue(m.Text("id"), out Room? r)) { p.Refuse(Protocol.Closed); return; }
        if (r.Refuses(m.Text("pass"), Ms) is string why) { p.Refuse(why); return; }
        if (!toFight) { r.Watch(p); return; }
        if (Protocol.ReadRobot(m, "robot") is not RobotPlan robot) { p.Refuse(Protocol.BadRobot); return; }
        r.Sit(p, robot);
    }

    void Rejoin(Person p, Message m)
    {
        if (p.Room != null) { p.Refuse(Protocol.InRoom); return; }
        if (!rooms.TryGetValue(m.Text("id"), out Room? r) || !r.Return(p, m.Text("token"))) p.Refuse(Protocol.SeatGone);
    }

    public void Close(Room r)
    {
        if (rooms.Remove(r.Id)) r.Empty();
    }

    byte[] Lobby() => Protocol.Make(Protocol.Lobby, w =>
    {
        w.WriteStartArray("rooms");
        foreach (Room r in rooms.Values) r.Describe(w);
        w.WriteEndArray();
    });

    /// <summary>The list of rooms, to everyone who isn't in one, when it has changed.</summary>
    void Publish(int now)
    {
        if (now - publishedAt < 15) return;
        publishedAt = now;
        byte[] list = Lobby();
        if (published != null && list.AsSpan().SequenceEqual(published)) return;
        published = list;
        foreach (Person p in people) if (p.Greeted && p.Room == null) p.Post(list);
    }

    public void ShowLobby(Person p) => p.Post(Lobby());
}
