#nullable enable
namespace ScrapFighter.Server.Bots;

/// <summary>One bot's connection: ping is the round trip in ms.</summary>
public sealed record Wire(double Ping, double Jitter = 0, double Loss = 0)
{
    /// <summary>Holds its answers to the server's pings back by this much, to look slower than it is.</summary>
    public double Fake;
    /// <summary>Lets it get away with that, to see what the rules' own check is worth.</summary>
    public bool Unchecked;
}

/// <summary>
/// Whole bouts without sockets or waiting: the real rules, the server's own measuring of a line (Line) and the client's own
/// clock (NetClock), with the network between them made up a millisecond at a time. A few seconds for hundreds of bouts.
/// </summary>
public static class Lab
{
    public sealed class Outcome
    {
        public readonly Tally[] Tallies = [new(), new()];
        public readonly int[] Wins = new int[2];
        public int Bouts, Draws, Decisions;
        public double Knockdowns, Delay0, Delay1;
        public readonly float[] Points = new float[2];
    }

    /// <summary>Messages one way: in order, each as late as its delay, its jitter and any packet lost in front of it.</summary>
    sealed class Pipe(Wire wire, Random dice)
    {
        readonly Queue<(double At, Action<double> Do)> way = new();
        double last;

        public void Send(double now, Action<double> arrive, double extra = 0)
        {
            double at = now + extra + wire.Ping / 2 + dice.NextDouble() * wire.Jitter;
            // TCP sends a lost packet again after about a round trip and a bit, and nothing behind it gets past.
            if (dice.NextDouble() < wire.Loss) at += Math.Max(200, wire.Ping * 1.5);
            last = Math.Max(last, at);
            double when = last;
            way.Enqueue((when, arrive));
        }

        public void Deliver(double now)
        {
            while (way.TryPeek(out var m) && m.At <= now) { way.Dequeue(); m.Do(m.At); }
        }
    }

    sealed class End(Wire wire, Habits habits, int seat, int seed)
    {
        public readonly Random Dice = new(seed * 7 + seat);
        public readonly Brain Brain = new(habits, seed * 2 + seat) { Seat = seat };
        public readonly NetClock Clock = new();
        public readonly Line Line = new();
        public Pipe Out = null!, In = null!;
        public double Ahead, PingAt, Frame;
        public FighterInput Sent = FighterInput.Nothing;
        public readonly double Fake = wire.Fake;
        // Pongs leave late but don't hold up what's sent after them.
        public Pipe Pongs = null!;

        public End Wired()
        {
            Out = new Pipe(wire, Dice);
            In = new Pipe(wire, Dice);
            Pongs = Fake > 0 ? new Pipe(wire, Dice) : In;
            Ahead = Dice.NextDouble() * 1e6;           // its clock was started whenever its machine was
            Frame = Dice.NextDouble() * 16;
            return this;
        }
    }

    static readonly string[] Fighters = ["RIVET", "AUROCH", "FURNACE", "KESTREL", "STILETTO", "CADENCE", "CYCLONE", "BULWARK", "VESPER", "SOVEREIGN"];

    static void Play(Wire[] wires, Habits[] habits, int seed, bool varied, Outcome total)
    {
        End[] ends = [new End(wires[0], habits[0], 0, seed).Wired(), new End(wires[1], habits[1], 1, seed).Wired()];
        var pick = new Random(seed);
        RobotPlan Any() => new() { name = "BOT", @base = varied ? Fighters[pick.Next(10)] : "RIVET" };
        Bout? bout = null;
        for (double ms = 1; ms < 400_000; ms++)
        {
            foreach (End e in ends) { e.In.Deliver(ms); if (e.Fake > 0) e.Pongs.Deliver(ms); }
            int tick = (int)(ms * Protocol.TicksPerMs);
            if (bout == null && ms > 1500)
            {
                bout = new Bout(Any(), Any(), tick);
                for (int s = 0; s < 2; s++) bout.Connection(s, ends[s].Line.Delay, ends[s].Line.Jitter, ends[s].Line.View);
            }
            while (bout != null && bout.Tick < tick && !bout.Over)
            {
                bout.Step();
                for (int s = 0; s < 2; s++) if (wires[s].Unchecked) bout.Fighters[s].Trusted = Fighter.Rate;
                if (bout.Tick % 30 == 0)
                    for (int s = 0; s < 2; s++)
                    {
                        // As Room.Measure does it.
                        Line l = ends[s].Line;
                        Fighter f = bout.Fighters[s];
                        int One(int from, int to) => bout.Phase == BoutPhase.Fight ? from + Math.Sign(to - from) : to;
                        bout.Connection(s, One(f.Delay, l.Delay), One(f.Jitter, l.Jitter), One(f.View, l.View));
                    }
                foreach (BoutEvent b in bout.News)
                    for (int s = 0; s < 2; s++)
                    {
                        End e = ends[s];
                        BoutEvent mine = b;
                        mine.OnBy = mine.OnOther = mine.OnAll = b.AtFor(s);
                        e.Out.Send(ms, at => e.Brain.See(mine, e.Clock.At(at + e.Ahead)));
                    }
                bout.News.Clear();
                if (bout.Tick % Protocol.SnapshotEvery != 0) continue;
                for (int s = 0; s < 2; s++)
                {
                    End e = ends[s];
                    FighterView me = FighterView.Of(bout, s), other = FighterView.Of(bout, 1 - s);
                    e.Out.Send(ms, _ => e.Brain.See(me, other));
                }
            }
            if (bout is { Over: true }) break;
            for (int s = 0; s < 2; s++)
            {
                End e = ends[s];
                int seat = s;
                if (ms >= e.PingAt)
                {
                    e.PingAt = ms + (ms < 700 ? 80 : 500);
                    int n = e.Line.Ping(ms);
                    double k = ms, d = e.Line.Quickest;
                    e.Out.Send(ms, at =>
                    {
                        // A cheat knows its real delay, and keeps an honest clock for itself.
                        e.Clock.Pinged(k, e.Fake > 0 ? wires[seat].Ping / 2 : d, at + e.Ahead);
                        e.Pongs.Send(at, back => e.Line.Pong(n, back), e.Fake);
                    });
                }
                e.Out.Deliver(ms);
                if (ms < e.Frame) continue;
                e.Frame += 1000.0 / 60;                // its screen
                if (bout == null || !e.Clock.Ready) continue;
                double now = e.Clock.At(ms + e.Ahead);
                FighterInput i = e.Brain.Hands(now);
                if (i.Punch == FighterInput.NoPunch && i.Held == e.Sent.Held && i.Y == e.Sent.Y) continue;
                e.Sent = i;
                int stamp = (int)now;
                e.In.Send(ms, at => bout.Hear(seat, stamp, Math.Min((int)(at * Protocol.TicksPerMs), bout.Tick), i));
            }
        }
        lock (total)
        {
            total.Bouts++;
            if (bout == null || !bout.Over) throw new Exception("a bout never ended");
            if (bout.Winner < 0) total.Draws++; else total.Wins[bout.Winner]++;
            if (bout.How == "DECISION") total.Decisions++;
            for (int s = 0; s < 2; s++)
            {
                total.Tallies[s].Add(ends[s].Brain.Tally);
                total.Knockdowns += bout.Fighters[s].Knockdowns;
                total.Points[s] += bout.Fighters[s].Points;
            }
            total.Delay0 += bout.Fighters[0].Delay;
            total.Delay1 += bout.Fighters[1].Delay;
        }
    }

    public static Outcome Run(Wire a, Wire b, Habits ha, Habits hb, int bouts, bool varied = false)
    {
        var total = new Outcome();
        Parallel.For(0, bouts, i => Play([a, b], [ha, hb], 1000 + i, varied, total));
        return total;
    }

    // ---------------------------------------------------------------- the tables

    static string Pct(int of, int all) => all == 0 ? "   -  " : $"{100.0 * of / all,5:0.0}%";
    static double Margin(int of, int all) => all == 0 ? 0 : 196 * Math.Sqrt((double)of / all * (1 - (double)of / all) / all);

    static void Row(string name, Tally t) =>
        Console.WriteLine($"{name,-34} {Pct(t.Blocks, t.BlockTries)} +-{Margin(t.Blocks, t.BlockTries):0.0}   {Pct(t.Dodges, t.DodgeTries)} +-{Margin(t.Dodges, t.DodgeTries):0.0}   {t.Punches,7}");

    public static void Fairness(int bouts)
    {
        Console.WriteLine($"FAIRNESS (lab, {bouts} bouts a row). Ping is the round trip. One bot only attacks, the other only defends.");
        Console.WriteLine($"{"defender / attacker",-34} {"blocked",-12}  {"dodged",-12}  {"punches",7}");
        var hits = new Habits { Defends = false };
        var guards = new Habits { Attacks = false };
        void Try(string name, Wire def, Wire att) => Row(name, Run(def, att, guards, hits, bouts).Tallies[0]);
        foreach (double p in new double[] { 0, 60, 120, 200 }) Try($"{p} ms / {p} ms", new Wire(p), new Wire(p));
        Try("0 ms / 120 ms", new Wire(0), new Wire(120));
        Try("120 ms / 0 ms", new Wire(120), new Wire(0));
        Try("120 ms / 0 ms, jitter 20, loss 1%", new Wire(120, 20, 0.01), new Wire(0));
        Try("240 ms / 0 ms (over the limit)", new Wire(240), new Wire(0));
        Try("400 ms / 0 ms (over the limit)", new Wire(400), new Wire(0));

        Console.WriteLine($"\nWHOLE BOUTS (lab, {bouts * 5} a row, both bots attack and defend, robots picked at random)");
        Console.WriteLine($"{"A / B",-24} {"A wins",7} {"B wins",7} {"draws",6}  {"A blocks",8} {"B blocks",8}  {"A points",8} {"B points",8}  downs/bout");
        int many = bouts * 5;
        foreach (var (a, b) in new[] { (0.0, 0.0), (60, 60), (120, 120), (0, 120), (120, 0), (0, 200), (0, 400) })
        {
            Outcome o = Run(new Wire(a), new Wire(b), new Habits(), new Habits(), many, true);
            Console.WriteLine($"{a + " ms / " + b + " ms",-24} {Pct(o.Wins[0], o.Bouts)} {Pct(o.Wins[1], o.Bouts)} {o.Draws,6}  {Pct(o.Tallies[0].Blocks, o.Tallies[0].BlockTries),8} {Pct(o.Tallies[1].Blocks, o.Tallies[1].BlockTries),8}  {o.Points[0] / o.Bouts,8:0} {o.Points[1] / o.Bouts,8:0}  {o.Knockdowns / o.Bouts:0.0}");
        }
    }

    public static void Faking(int bouts)
    {
        Console.WriteLine($"\nFAKED SLOW LINE (lab, {bouts} bouts a row). A defender with a 20 ms ping holds back its answers to the server's pings.");
        Console.WriteLine($"{"",-34} {"blocked",-12}  {"dodged",-12}  {"punches",7}   delay allowed at the end");
        var hits = new Habits { Defends = false };
        foreach (double react in new[] { 20.0, 25.0 })
            foreach (var (fake, free) in new[] { (0.0, false), (60, true), (60, false), (180, true), (180, false) })
            {
                var cheat = new Habits { Attacks = false, Reaction = react, ReadsAhead = fake > 0 };
                Outcome o = Run(new Wire(20) { Fake = fake, Unchecked = free }, new Wire(20), cheat, hits, bouts);
                Tally t = o.Tallies[0];
                string name = $"reacts in {react / 0.06:0}, fakes +{fake:0}{(free ? ", no check" : "")}";
                Console.WriteLine($"{name,-34} {Pct(t.Blocks, t.BlockTries)} +-{Margin(t.Blocks, t.BlockTries):0.0}   {Pct(t.Dodges, t.DodgeTries)} +-{Margin(t.Dodges, t.DodgeTries):0.0}   {t.Punches,7}   {o.Delay0 / o.Bouts / 0.06:0} ms");
            }
        foreach (double react in new[] { 13.5, 15, 20 })
        {
            Outcome honest = Run(new Wire(200), new Wire(20), new Habits { Attacks = false, Reaction = react, Spread = react / 5 }, hits, bouts);
        Console.WriteLine($"{$"honest 200 ms ping, reacts in {react / 0.06:0}",-34} {Pct(honest.Tallies[0].Blocks, honest.Tallies[0].BlockTries)}         delay allowed at the end {honest.Delay0 / honest.Bouts / 0.06:0} ms (its real one-way is 100)");
        }
    }
}
