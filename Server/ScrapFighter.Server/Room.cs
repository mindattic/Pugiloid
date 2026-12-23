#nullable enable
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ScrapFighter.Server;

/// <summary>Two corners, whoever's watching, and the bout. All of it runs on the hall's thread.</summary>
public sealed class Room(Hall hall, string id, string name, string password)
{
    const double SeatWait = 60_000, PasswordWait = 1000;

    sealed class Corner(string name, string token)
    {
        public readonly string Name = name, Token = token;
        public Person? Who;            // null while their line is down
        public RobotPlan Robot = null!;
        public bool Ready, Left, Slow;
        public double GoneAt;
        public int Delay = -1, View = -1;
    }

    public string Id => id;
    public bool Fighting => bout != null;

    readonly Corner?[] corners = new Corner?[2];
    readonly List<Person> watchers = [];
    // What the watchers haven't been shown yet, by when it happened in the ring.
    readonly PriorityQueue<byte[], (int At, int Order)> later = new();
    Bout? bout;
    int overAt, order;
    double passwordFrom, emptyFrom = -1;
    string owner = "", last = "";

    // ---------------------------------------------------------------- coming and going

    /// <summary>Why this password won't do, or null. After a wrong one the room waits a moment, for everyone.</summary>
    public string? Refuses(string given, double now)
    {
        if (password == "") return null;
        if (now < passwordFrom) return Protocol.TooFast;
        if (CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(password))) return null;
        passwordFrom = now + PasswordWait;
        return Protocol.WrongPassword;
    }

    public void Sit(Person p, RobotPlan robot)
    {
        int seat = Array.IndexOf(corners, null);
        if (seat < 0) { p.Refuse(Protocol.Full); return; }
        corners[seat] = new Corner(p.Name, Convert.ToHexString(RandomNumberGenerator.GetBytes(16))) { Who = p, Robot = robot };
        if (owner == "") owner = p.Name;
        p.Room = this;
        TellSeat(p, seat);
        Update();
    }

    public void Watch(Person p)
    {
        if (watchers.Count >= Limits.Watchers) { p.Refuse(Protocol.Full); return; }
        watchers.Add(p);
        p.Room = this;
        TellSeat(p, -1);
        Update();
    }

    public bool Return(Person p, string token)
    {
        int seat = Array.FindIndex(corners, c => c != null && !c.Left && c.Token == token);
        if (seat < 0) return false;
        Corner c = corners[seat]!;
        if (c.Who != null)
        {
            // The same corner from a second game: the newest one has it.
            c.Who.Room = null;
            c.Who.Post(Protocol.Make(Protocol.Left, w => w.WriteString("why", "elsewhere")));
        }
        c.Who = p;
        c.Delay = c.View = -1;
        p.Room = this;
        TellSeat(p, seat);
        bout?.Away(seat, false);
        Update();
        return true;
    }

    /// <param name="onPurpose">Leaving gives the corner up, and the bout with it. A dropped line keeps it for a while.</param>
    public void Leave(Person p, bool onPurpose)
    {
        p.Room = null;
        if (onPurpose)
        {
            p.Post(Protocol.Make(Protocol.Left, w => w.WriteString("why", "left")));
            hall.ShowLobby(p);
        }
        if (watchers.Remove(p)) { Update(); return; }
        int seat = Array.FindIndex(corners, c => c?.Who == p);
        if (seat < 0) return;
        Corner c = corners[seat]!;
        c.Who = null;
        c.GoneAt = hall.Ms;
        c.Ready = false;
        c.Left = onPurpose;
        if (!onPurpose) bout?.Away(seat, true);
        else if (bout == null) corners[seat] = null;
        else bout.Forfeit(seat);                   // the corner goes when the bout has been put away
        if (corners.All(x => x == null || x.Left)) hall.Close(this);
        else Update();
    }

    /// <summary>The room has closed: everyone's back in the lobby.</summary>
    public void Empty()
    {
        foreach (Person p in Everyone().ToArray())
        {
            p.Room = null;
            p.Post(Protocol.Make(Protocol.Left, w => w.WriteString("why", Protocol.Closed)));
            hall.ShowLobby(p);
        }
        watchers.Clear();
        corners[0] = corners[1] = null;
        bout = null;
    }

    // ---------------------------------------------------------------- before the bell

    public void UseRobot(Person p, Message m)
    {
        Corner? c = CornerOf(p);
        if (c == null || bout != null) return;
        if (Protocol.ReadRobot(m, "robot") is not RobotPlan robot) { p.Refuse(Protocol.BadRobot); return; }
        c.Robot = robot;
        // Whoever was ready was ready for the robot they saw.
        foreach (Corner? any in corners) if (any != null) any.Ready = false;
        Update();
    }

    public void SetReady(Person p, bool on)
    {
        Corner? c = CornerOf(p);
        if (c == null || bout != null) return;
        c.Ready = on;
        Update();
    }

    Corner? CornerOf(Person p) => Array.Find(corners, c => c?.Who == p);

    void Begin(int now)
    {
        bout = new Bout(corners[0]!.Robot, corners[1]!.Robot, now);
        overAt = 0;
        later.Clear();
        last = "";
        for (int s = 0; s < 2; s++) Measure(s, true);
        Update();
        byte[] start = Protocol.Make(Protocol.Start, w => w.WriteNumber("k", now));
        foreach (Person p in Everyone()) p.Post(start);
    }

    // ---------------------------------------------------------------- the bout

    public void Hear(Person p, Message m, int arrived)
    {
        int seat = Array.FindIndex(corners, c => c?.Who == p);
        if (seat >= 0) bout?.Hear(seat, m.Int("k"), Math.Min(arrived, bout.Tick), Protocol.ReadInput(m));
    }

    public void Step(int now)
    {
        if (bout == null)
            for (int s = 0; s < 2; s++)
                if (corners[s] is { Who: null } c && hall.Ms - c.GoneAt > SeatWait) { corners[s] = null; Update(); }
        if (corners.Any(c => c?.Who != null)) emptyFrom = -1;
        else if (emptyFrom < 0) emptyFrom = hall.Ms;
        if (corners.All(c => c == null) || emptyFrom >= 0 && hall.Ms - emptyFrom > SeatWait) { hall.Close(this); return; }

        if (bout == null)
        {
            if (corners.All(c => c is { Ready: true, Who: not null } && c.Who.Line.Known)) Begin(now);
            return;
        }
        if (now % 30 == 0) for (int s = 0; s < 2; s++) Measure(s, bout.Phase != BoutPhase.Fight);
        while (bout.Tick < now)
        {
            bout.Step();
            foreach (BoutEvent e in bout.News) Report(e);
            bout.News.Clear();
            if (bout.Tick % Protocol.SnapshotEvery != 0) continue;
            byte[] snap = Protocol.MakeSnapshot(bout);
            foreach (Corner? c in corners) c?.Who?.Post(snap);
            later.Enqueue(snap, (bout.Tick, order++));
        }
        while (later.TryPeek(out byte[]? m, out var when) && when.At <= now - Protocol.ObserverDelay)
        {
            later.Dequeue();
            foreach (Person p in watchers) p.Post(m);
        }
        if (!bout.Over) return;
        // The watchers are a second behind, and the room mustn't tell them how it ends.
        if (overAt == 0) overAt = now;
        if (now - overAt > Protocol.ObserverDelay + 10) PutAway();
    }

    void Report(BoutEvent e)
    {
        for (int s = 0; s < 2; s++) corners[s]?.Who?.Post(Protocol.MakeEvent(e, s));
        // By when it happened in the ring, so a punch and what it came to are the right distance apart for them.
        later.Enqueue(Protocol.MakeEvent(e, -1), (e.OnAll, order++));
    }

    void PutAway()
    {
        last = bout!.Winner < 0 ? "Draw, " + bout.How : corners[bout.Winner]?.Name + " by " + bout.How;
        bout = null;
        for (int s = 0; s < 2; s++)
        {
            if (corners[s] is not Corner c) continue;
            c.Ready = false;
            if (c.Left) corners[s] = null;
        }
        Update();
    }

    /// <summary>Tells the rules, and the player, what their line is like. In a round it moves a tick at a time.</summary>
    void Measure(int seat, bool atOnce)
    {
        Corner? c = corners[seat];
        if (c?.Who == null || bout == null) return;
        Line l = c.Who.Line;
        if (!l.Known) return;
        Fighter f = bout.Fighters[seat];
        int Toward(int from, int to) => atOnce ? to : from + Math.Sign(to - from);
        int delay = Toward(f.Delay, l.Delay), view = Toward(f.View, l.View);
        bout.Connection(seat, delay, Toward(f.Jitter, l.Jitter), view);
        delay = f.Delay;                               // less, if the line has proved quicker than it says
        view = f.View;
        if (delay == c.Delay && view == c.View && l.Slow == c.Slow) return;
        c.Delay = delay;
        c.View = view;
        c.Slow = l.Slow;
        c.Who.Post(Protocol.Make(Protocol.Link, w =>
        {
            w.WriteNumber("d", delay);
            w.WriteNumber("view", view);
            if (l.Slow) w.WriteBoolean("slow", true);
        }));
    }

    // ---------------------------------------------------------------- telling everyone

    IEnumerable<Person> Everyone() => corners.Select(c => c?.Who).OfType<Person>().Concat(watchers);

    void TellSeat(Person p, int seat) => p.Post(Protocol.Make(Protocol.Seat, w =>
    {
        w.WriteString("id", id);
        w.WriteNumber("seat", seat);
        if (seat >= 0) w.WriteString("token", corners[seat]!.Token);
    }));

    /// <summary>What the room and its line in the lobby both say.</summary>
    void Sign(Utf8JsonWriter w)
    {
        w.WriteString("id", id);
        w.WriteString("name", name);
        w.WriteString("owner", owner);
        if (password != "") w.WriteBoolean("locked", true);
        if (bout != null) w.WriteBoolean("fighting", true);
        w.WriteNumber("watching", watchers.Count);
    }

    void Update()
    {
        byte[] m = Protocol.Make(Protocol.Room, w =>
        {
            Sign(w);
            if (last != "") w.WriteString("last", last);
            w.WriteStartArray("corners");
            foreach (Corner? c in corners)
            {
                if (c == null) { w.WriteNullValue(); continue; }
                w.WriteStartObject();
                w.WriteString("name", c.Name);
                if (c.Ready) w.WriteBoolean("ready", true);
                if (c.Who == null) w.WriteBoolean("away", true);
                else if (c.Who.Line.Known) w.WriteNumber("ping", Math.Round(c.Who.Line.OneWay * 2));
                Protocol.Write(w, "robot", c.Robot);
                w.WriteEndObject();
            }
            w.WriteEndArray();
        });
        foreach (Person p in Everyone()) p.Post(m);
    }

    public void Describe(Utf8JsonWriter w)
    {
        w.WriteStartObject();
        Sign(w);
        w.WriteStartArray("people");
        foreach (Corner? c in corners) if (c != null) w.WriteStringValue(c.Name);
        w.WriteEndArray();
        w.WriteEndObject();
    }
}
