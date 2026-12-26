#nullable enable
namespace ScrapJockey.Server.Bots;

/// <summary>How a bot plays. The same settings on both sides, unless a run says otherwise.</summary>
public sealed class Habits
{
    public bool Attacks = true, Defends = true;
    /// <summary>From seeing a punch to having answered it, in ticks: a quick person, and not the same every time.</summary>
    public double Reaction = 20, Spread = 4.5;
    public double Dodges = 0.35;
    /// <summary>Reacts to news as it comes in, instead of when it should be drawn. A cheat's client would.</summary>
    public bool ReadsAhead;
}

/// <summary>What happened to the punches thrown at a bot.</summary>
public sealed class Tally
{
    public int Blocks, BlockTries, Dodges, DodgeTries, Punches, Stopped;
    public void Add(Tally t)
    {
        Blocks += t.Blocks; BlockTries += t.BlockTries; Dodges += t.Dodges; DodgeTries += t.DodgeTries; Punches += t.Punches; Stopped += t.Stopped;
    }
}

/// <summary>
/// A pilot with no hands. It knows only what the messages say, by its own copy of the server's clock, and it answers with the
/// same inputs a person would. The live bots and the lab both use it.
/// </summary>
public sealed class Brain(Habits habits, int seed)
{
    readonly Random dice = new(seed);
    readonly Dictionary<int, bool> tried = [];       // the punches it meant to answer, and whether with a dodge
    readonly List<(double At, Held Hold, double Until)> plan = [];
    public readonly Tally Tally = new();
    public int Seat;
    BoutPhase phase = BoutPhase.Intro;
    Spot gap;
    double gapUntil, next, openedUntil, mashAt;
    float range = 2.7f;

    double Bell(double mean, double spread) =>
        mean + spread * Math.Sqrt(-2 * Math.Log(1 - dice.NextDouble())) * Math.Cos(2 * Math.PI * dice.NextDouble());

    public void See(BoutEvent e, double now)
    {
        switch (e.What)
        {
            case BoutNews.Phase:
                phase = e.Phase;
                if (phase == BoutPhase.Fight) { plan.Clear(); tried.Clear(); gap = Spot.None; openedUntil = 0; next = now + 20 + dice.Next(40); }
                break;
            case BoutNews.Throw when e.By == 1 - Seat && habits.Defends && now > openedUntil && !e.Rush: Answer(e, now); break;
            case BoutNews.Blow when e.By == 1 - Seat && !e.Rush: Mark(e, now); break;
            case BoutNews.Cut when e.By == 1 - Seat: tried.Remove(e.Id); break;
            case BoutNews.Open when e.By == Seat: openedUntil = e.Until; plan.Clear(); break;
            case BoutNews.Open:
                gap = e.Spot;
                gapUntil = e.Until;
                next = now + Math.Max(6, Bell(habits.Reaction, habits.Spread) - 4);
                break;
            case BoutNews.Cover:
                // The exchange is over. Nobody pounces on the very tick it ends.
                if (e.By == Seat) openedUntil = 0; else gap = Spot.None;
                next = now + Math.Max(6, Bell(habits.Reaction, habits.Spread)) + dice.Next(70);
                break;
        }
    }

    public void See(FighterView me, FighterView other) => range = Bout.Apart(me.X, me.Z, other.X, other.Z);

    void Answer(BoutEvent e, double now)
    {
        double seen = habits.ReadsAhead ? now : Math.Max(now, e.OnOther), lands = e.OnOther + e.Wind;
        bool dodge = dice.NextDouble() < habits.Dodges;
        Held h;
        if (dodge) h = e.Type == PunchType.Hook ? Held.Duck : dice.Next(2) == 0 ? Held.LeanLeft : Held.LeanRight;
        else
        {
            bool mine = e.Side == 1;                   // their right hand comes at our left
            h = e.Type == PunchType.Upper ? mine ? Held.Low0 : Held.Low1 : mine ? Held.High0 : Held.High1;
        }
        tried[e.Id] = dodge;
        double at = seen + Math.Max(9, Bell(habits.Reaction, habits.Spread));
        // A lean is only off the line for a quarter of a second (RSB-T121), so it waits for the punch.
        if ((h & (Held.LeanLeft | Held.LeanRight)) != 0) at = Math.Max(at, lands - 12);
        plan.Add((at, h, lands + 5));
    }

    void Mark(BoutEvent e, double now)
    {
        // What a block or a dodge came to isn't known until the server says, and only then does it think of hitting back.
        if (!tried.Remove(e.Id, out bool dodge)) return;
        next = Math.Max(next, now + 6);
        // Short of the bot, or thrown while it was rocked: nothing to do with its timing.
        if (e.Result == PunchResult.Short || e.Result == PunchResult.Opening || e.Text == "OUT OF REACH") return;
        bool stopped = e.Result is PunchResult.Blocked or PunchResult.Missed;
        Tally.Punches++;
        if (stopped) Tally.Stopped++;
        if (dodge) { Tally.DodgeTries++; if (stopped) Tally.Dodges++; }
        else { Tally.BlockTries++; if (stopped) Tally.Blocks++; }
    }

    /// <summary>What its hands are doing now, by the server's clock as the bot knows it.</summary>
    public FighterInput Hands(double now)
    {
        var i = FighterInput.Nothing;
        if (phase == BoutPhase.Down)
        {
            if (now >= mashAt) { i.Punch = 0; mashAt = now + 6; }
            return i;
        }
        if (phase != BoutPhase.Fight) return i;
        plan.RemoveAll(p => now > p.Until);
        foreach (var p in plan) if (now >= p.At) i.Held |= p.Hold;
        i.Y = range > 2.75f ? 1f : range < 2.5f ? -1f : 0f;
        if (!habits.Attacks || now < next || now < openedUntil || gap == Spot.None && (plan.Count > 0 || tried.Count > 0)) return i;
        if (gap != Spot.None && now < gapUntil)
        {
            for (int c = 0; c < 6; c++) if (Openings.Fits(gap, c / 3, (PunchType)(c % 3))) i.Punch = c;
            gap = Spot.None;                            // it waits to see what that one opened
            next = now + 60;
        }
        else
        {
            i.Punch = dice.Next(6);
            next = now + 35 + dice.Next(70);
        }
        return i;
    }
}
