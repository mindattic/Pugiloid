#nullable enable
using System.Diagnostics;

namespace ScrapFighter.Server.Bots;

/// <summary>A bot on a real socket: the game's own NetClient, a Brain, and a connection as bad as it's told to have.</summary>
public sealed class Player : IDisposable
{
    readonly int server;
    readonly Slow? slow;
    public NetClient Net = null!;
    public readonly string Name;
    public readonly Brain? Brain;
    public readonly List<string> Heard = [];             // refusals and goodbyes, as "no:wrongPassword"
    public readonly Dictionary<string, int> Counts = [];
    public string Result = "";
    public double ResultAt, StartAt;
    public int Snapshots, LastTick, Seat = -1;
    public Message Room, Lobby;
    public FighterView[] Views = new FighterView[2];

    public Player(int port, string name, Wire? wire = null, Brain? brain = null)
    {
        server = port;
        Name = name;
        Brain = brain;
        if (wire != null) slow = new Slow(wire, port);
        Dial();
    }

    public void Dial()
    {
        Net = new NetClient();
        Net.Connect($"ws://127.0.0.1:{slow?.Port ?? server}/ws", Name);
    }

    public void Cut() => slow?.Cut();

    public void Turn(double ms)
    {
        while (Net.Poll(out Message m))
        {
            Counts[m.Type] = Counts.GetValueOrDefault(m.Type) + 1;
            switch (m.Type)
            {
                case Protocol.No: Heard.Add("no:" + m.Text("why")); break;
                case Protocol.Left: Heard.Add("left:" + m.Text("why")); break;
                case Protocol.Room: Room = m; break;
                case Protocol.Lobby: Lobby = m; break;
                case Protocol.Seat: Seat = m.Int("seat", -1); if (Brain != null) Brain.Seat = Seat; break;
                case Protocol.Start: StartAt = ms; Result = ""; break;
                case Protocol.Snapshot:
                    Snapshots++;
                    LastTick = m.Int("k");
                    Message[] f = m.List("f");
                    if (f.Length == 2 && FighterView.Read(f[0], out Views[0]) && FighterView.Read(f[1], out Views[1]) && Seat >= 0) Brain?.See(Views[Seat], Views[1 - Seat]);
                    break;
                case Protocol.Event:
                    BoutEvent e = Protocol.ReadEvent(m);
                    Counts[e.What.ToString()] = Counts.GetValueOrDefault(e.What.ToString()) + 1;
                    if (e.What == BoutNews.End) { Result = (e.Number < 0 ? "draw" : "corner " + e.Number) + " by " + e.Text; ResultAt = ms; }
                    Brain?.See(e, Net.ServerTick);
                    break;
            }
        }
        if (Brain != null && Seat >= 0 && Net.ClockReady) Net.Send(Brain.Hands(Net.ServerTick));
    }

    public void Dispose() { Net.Dispose(); slow?.Dispose(); }
}

/// <summary>Everyone in a run, turned over by one thread as a game's frames would.</summary>
public sealed class Crowd : IDisposable
{
    readonly List<Player> all = [];
    readonly Stopwatch clock = Stopwatch.StartNew();
    public double Ms => clock.Elapsed.TotalMilliseconds;
    public Player Add(Player p) { all.Add(p); return p; }

    /// <summary>Plays on until something is so, or the time is up.</summary>
    public bool Until(Func<bool> done, double seconds)
    {
        double stop = Ms + seconds * 1000;
        while (true)
        {
            foreach (Player p in all) p.Turn(Ms);
            if (done()) return true;
            if (Ms > stop) return false;
            Thread.Sleep(2);
        }
    }

    public void For(double seconds) => Until(() => false, seconds);
    public void Dispose() { foreach (Player p in all) p.Dispose(); }
}

public static class Live
{
    static RobotPlan Robot(string of, params (string Slot, string From)[] parts)
    {
        var r = new RobotPlan { name = of + " II", @base = of };
        foreach (var (slot, from) in parts) r.parts.Add(new SlotChoice { slot = slot, from = from });
        return r;
    }

    /// <summary>One whole bout in real time: two bots, one watching from the start, one who comes late, and a dropped line on the way.</summary>
    public static bool Bout(int port, Wire a, Wire b)
    {
        using var crowd = new Crowd();
        Player red = crowd.Add(new Player(port, "Red bot", a, new Brain(new Habits(), 11))), blue = crowd.Add(new Player(port, "Blue bot", b, new Brain(new Habits(), 12)));
        Player early = crowd.Add(new Player(port, "Early", new Wire(40, 5))), late = crowd.Add(new Player(port, "Late"));
        if (!crowd.Until(() => red.Net.ClockReady && blue.Net.ClockReady, 10)) { Console.WriteLine("no clock"); return false; }
        red.Net.Create("Bot night", "", Robot("AUROCH", ("Thigh0", "KESTREL"), ("Thigh1", "KESTREL")));
        crowd.Until(() => red.Seat == 0, 5);
        string room = red.Net.RoomId;
        blue.Net.Join(room, "", Robot("CYCLONE"));
        early.Net.Watch(room, "");
        crowd.Until(() => blue.Seat == 1 && early.Counts.ContainsKey(Protocol.Seat), 5);
        red.Net.Ready(true);
        blue.Net.Ready(true);
        if (!crowd.Until(() => blue.StartAt > 0, 10)) { Console.WriteLine("the bout never started"); return false; }
        Console.WriteLine($"Room {room}: Red bot ({a.Ping} ms, jitter {a.Jitter}, loss {a.Loss:P0}) against Blue bot ({b.Ping} ms, jitter {b.Jitter}, loss {b.Loss:P0}), one watching");

        crowd.For(25);
        late.Net.Watch(room, "");
        crowd.For(5);
        Console.WriteLine($"  30 s: somebody came in late and is seeing it: {late.Snapshots} snapshots; {blue.LastTick - early.LastTick} ticks behind the fighters");
        string token = blue.Net.Token;
        blue.Cut();
        crowd.Until(() => red.Room.List("corners") is { Length: 2 } c && c[1].Yes("away"), 8);
        crowd.For(4);
        blue.Net.Dispose();
        blue.Seat = -1;
        blue.Dial();
        blue.Net.Rejoin(room, token);
        bool back = crowd.Until(() => blue.Seat == 1, 8);
        Console.WriteLine($"  35 s: Blue's cable came out for 4 s; back in its corner: {back}");
        bool over = crowd.Until(() => red.Result != "" && blue.Result != "" && early.Result != "" && late.Result != "", 420);
        bool again = crowd.Until(() => red.Room.Text("last") != "", 5);
        Console.WriteLine($"  Result: {red.Result}. Red hears {red.Result == blue.Result}ly the same as Blue, watchers {early.Result == red.Result && late.Result == red.Result}; they heard {early.ResultAt - red.ResultAt:0} ms after Red. Room says \"{red.Room.Text("last")}\"".Replace("Truely", "exactly"));
        FighterView[] v = red.Views;
        Console.WriteLine($"  Red {v[0].Hp:0} left, down {v[0].Knockdowns}; Blue {v[1].Hp:0} left, down {v[1].Knockdowns}. {(red.ResultAt - red.StartAt) / 1000:0} s; " +
                          $"events seen by Red: {string.Join(", ", red.Counts.Where(k => char.IsUpper(k.Key[0])).OrderBy(k => k.Key).Select(k => k.Key + " " + k.Value))}");
        Tally r = red.Brain!.Tally, l = blue.Brain!.Tally;
        Console.WriteLine($"  Red stopped {r.Stopped} of {r.Punches} it tried to, Blue {l.Stopped} of {l.Punches}");
        return over && back && again && red.Result == blue.Result && early.Result == red.Result && late.Result == red.Result;
    }

    /// <summary>A bot opens a room and boxes whoever comes in, so one person can try an online bout alone.</summary>
    public static bool Spar(int port, Wire line, double seconds)
    {
        using var crowd = new Crowd();
        Player bot = crowd.Add(new Player(port, "Sparring bot", line, new Brain(new Habits(), 11)));
        if (!crowd.Until(() => bot.Net.ClockReady, 10)) { Console.WriteLine("no clock"); return false; }
        bot.Net.Create("Sparring", "", Robot("CYCLONE"));
        if (!crowd.Until(() => bot.Seat == 0, 5)) { Console.WriteLine("no room"); return false; }
        Console.WriteLine($"Room {bot.Net.RoomId} is open. Start the game with -server ws://127.0.0.1:{port}/ws -online join -player NAME");
        // Changing robots takes the ready back, so it says it again until the bout starts.
        for (double waited = 0; bot.StartAt <= 0 && waited < 300; waited++) { bot.Net.Ready(true); crowd.For(1); }
        if (bot.StartAt <= 0) { Console.WriteLine("nobody came in"); return false; }
        Console.WriteLine("Boxing");
        crowd.Until(() => bot.Result != "", seconds);
        Console.WriteLine(bot.Result != "" ? "Result: " + bot.Result : "Time's up");
        return true;
    }

    /// <summary>The lab's table again over real sockets, all at once, to see that the lab tells the truth.</summary>
    public static void Fairness(int port, int rooms, double seconds)
    {
        (double Def, double Att)[] rows = [(0, 0), (60, 60), (120, 120), (200, 200), (0, 120), (120, 0), (240, 0)];
        using var crowd = new Crowd();
        var pairs = new List<(int Row, Player Def, Player Att)>();
        for (int r = 0; r < rows.Length; r++)
            for (int i = 0; i < rooms; i++)
            {
                Wire Of(double ping) => new(ping, 2);
                pairs.Add((r, crowd.Add(new Player(port, "Guard", Of(rows[r].Def), new Brain(new Habits { Attacks = false }, r * 100 + i))),
                              crowd.Add(new Player(port, "Hitter", Of(rows[r].Att), new Brain(new Habits { Defends = false }, r * 100 + i + 50)))));
            }
        crowd.Until(() => pairs.All(p => p.Def.Net.ClockReady && p.Att.Net.ClockReady), 20);
        foreach (var p in pairs) p.Def.Net.Create("", "", Robot("RIVET"));
        crowd.Until(() => pairs.All(p => p.Def.Seat == 0), 10);
        foreach (var p in pairs) p.Att.Net.Join(p.Def.Net.RoomId, "", Robot("RIVET"));
        crowd.Until(() => pairs.All(p => p.Att.Seat == 1), 10);
        foreach (var p in pairs) { p.Def.Net.Ready(true); p.Att.Net.Ready(true); }
        crowd.For(seconds);
        Console.WriteLine($"FAIRNESS (live, {pairs.Count} bouts at once over real sockets, {seconds:0} s)");
        Console.WriteLine($"{"defender / attacker",-24} blocked         dodged          punches  delay the server measured");
        for (int r = 0; r < rows.Length; r++)
        {
            var t = new Tally();
            foreach (var p in pairs.Where(p => p.Row == r)) t.Add(p.Def.Brain!.Tally);
            double M(int of, int all) => 196 * Math.Sqrt((double)of / all * (1 - (double)of / all) / all);
            Console.WriteLine($"{rows[r].Def + " ms / " + rows[r].Att + " ms",-24} {100.0 * t.Blocks / t.BlockTries,5:0.0}% +-{M(t.Blocks, t.BlockTries),-4:0.0}  {100.0 * t.Dodges / t.DodgeTries,5:0.0}% +-{M(t.Dodges, t.DodgeTries),-4:0.0}  {t.Punches,7}  {pairs.Where(p => p.Row == r).Average(p => p.Def.Net.Delay) / 0.06:0} ms one way{(pairs.First(p => p.Row == r).Def.Net.Slow ? ", told it's slow" : "")}");
        }
    }
}
