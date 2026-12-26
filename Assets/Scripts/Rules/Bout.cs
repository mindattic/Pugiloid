using System;
using System.Collections.Generic;

namespace ScrapJockey
{
    /// <summary>Where a bout has got to. Ready is the breath before each start: a round, after a count, after somebody's line dropped.</summary>
    public enum BoutPhase { Intro, Ready, Fight, Down, RoundEnd, Result, Held }

    public enum BoutNews { Throw, Blow, Open, Cover, Cut, RushReady, Phase, Count, Down, Up, End }

    /// <summary>
    /// Something that happened, for the screens. By is the fighter it's about. The three clocks are when it belongs on each
    /// screen, in server ticks: the thrower's own, the other fighter's, and everybody else's.
    /// </summary>
    public struct BoutEvent
    {
        public BoutNews What;
        public int By, Id;
        public int OnBy, OnOther, OnAll;
        public int Wind;               // Throw: how long the wind-up is, from then until it lands
        public int Side;
        public PunchType Type;
        public bool Rush;
        public PunchResult Result;
        public bool Perfect, Heavy, Broke;
        public float Damage;
        public Spot Spot, Beside;      // Open: the gap, and the other way in after a block
        public int Until, Chain;
        public string Text;            // the combination's name, how it was dodged, how it ended
        public BoutPhase Phase;
        public int Number;             // the round, the count, or who won (-1: nobody)

        /// <param name="viewer">A seat, or anything else for somebody watching.</param>
        public int AtFor(int viewer) => viewer == By ? OnBy : viewer == 1 - By ? OnOther : OnAll;
    }

    /// <summary>
    /// A bout between two robots people have built (RSB-T42), refereed in fixed steps of a sixtieth of a second. Both sides
    /// have the same punches, the same defences and the same openings, and nothing in it is random.
    ///
    /// Fair under lag: a punch is told to the other fighter as it's thrown and is drawn on their screen landing at Lands,
    /// which allows for how long the news takes to reach them. Their guard is judged as it was at Lands by their own clock,
    /// so the time they get to answer a punch is its wind-up, whatever their connection. The judging waits until their
    /// messages from that moment have had time to arrive (Fighter).
    /// </summary>
    public sealed class Bout
    {
        public const int Rounds = 3;
        public const float RoundLength = 60f;
        public const float Ring = 2.6f, Nearest = 1.9f, Mark = 1.35f;
        /// <summary>How long an opening lasts, and how many punches through them break a fighter.</summary>
        public const float OpenTime = 1.2f;
        public const int ChainMax = 4;
        /// <summary>What a point of a punch's power takes off, and what a clean hit on a fighter who isn't open is worth.</summary>
        const float Wear = 0.6f, Clean = 1.5f;
        const int RushBlows = 10;
        const float RushWind = 0.5f, RushGap = 0.1f, RushPower = 2.6f, RushReach = 0.3f;
        /// <summary>How long a fighter's line may be down in all, over a whole bout.</summary>
        public const float HeldFor = 60f;
        /// <summary>And how long at a time.</summary>
        public const float HeldAtOnce = 20f;
        const int MashGap = 4;         // no hand is quicker than fifteen a second

        sealed class Swing
        {
            public int Id, By, Side, Start, Wind, Pressed, Lands;
            public PunchType Type;
            public bool Rush, Last;
            public float Load, Balance, Behind;
            public float FromX, FromZ, Tall, AimX, AimZ;
            public bool InReach;       // when it was thrown
            /// <summary>When it arrives on the thrower's own clock.</summary>
            public int Arrives => Pressed + Wind;
        }

        public readonly Fighter[] Fighters;
        public int Tick { get; private set; }
        public BoutPhase Phase { get; private set; }
        public int Round { get; private set; } = 1;
        public float TimeLeft => clock / (float)Fighter.Rate;
        public int Count { get; private set; }
        /// <summary>-1 while it's undecided, and after a draw.</summary>
        public int Winner { get; private set; } = -1;
        public string How { get; private set; } = "";
        public bool Over => Phase == BoutPhase.Result;
        /// <summary>What has happened since somebody last looked. Whoever runs the bout empties it.</summary>
        public readonly List<BoutEvent> News = new List<BoutEvent>();

        readonly List<Swing> swings = new List<Swing>();
        readonly float[] mash = new float[2];
        readonly int[] mashedAt = new int[2], heldLeft = new int[2], goneFor = new int[2];
        readonly bool[] away = new bool[2];
        int clock, wait, nextId, countWait;
        BoutPhase heldFrom;
        int heldWait;

        public Bout(RobotPlan a, RobotPlan b, int tick)
        {
            Tick = tick;
            Fighters = new[] { new Fighter(0, a), new Fighter(1, b) };
            foreach (Fighter f in Fighters) f.Now = tick;
            heldLeft[0] = heldLeft[1] = Fighter.Ticks(HeldFor);
            clock = Fighter.Ticks(RoundLength);
            ToMarks();
            Go(BoutPhase.Intro, 3f);
        }

        public static float Apart(float ax, float az, float bx, float bz) => Num.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        public float Range => Apart(Fighters[0].X, Fighters[0].Z, Fighters[1].X, Fighters[1].Z);

        /// <summary>How long the wind-up is, in ticks: long enough to see and answer, and only a little shorter on a fast robot.</summary>
        public static int WindFor(int side, PunchType t, float speed)
        {
            float s = t == PunchType.Straight ? (side == 0 ? 0.38f : 0.42f) : t == PunchType.Hook ? 0.45f : 0.48f;
            return Fighter.Ticks(s / (1f + 0.3f * (speed - 1f)));
        }

        /// <summary>How far through getting up a fighter is, 0..1.</summary>
        public float Rising(int seat) => Fighters[seat].Down ? Num.Clamp01(mash[seat] / MashNeed(seat)) : 0f;
        float MashNeed(int seat) => 8f + Fighters[seat].Knockdowns * 6f;

        // ---------------------------------------------------------------- what the server tells it

        /// <summary>A fighter's connection, in ticks. It changes a little at a time, so that a clock never jumps.</summary>
        public void Connection(int seat, int delay, int jitter, int view)
        {
            Fighter f = Fighters[seat];
            int allowed = Num.Min(delay, f.Trusted);
            view -= delay - allowed;
            f.Delay = Num.Clamp(allowed, 0, Fighter.Rate / 4);
            f.Jitter = Num.Clamp(jitter, 1, Fighter.Rate / 8);
            f.View = Num.Clamp(view, 0, Fighter.Rate / 3);
        }

        /// <param name="stamp">When its pilot did it, by their copy of this clock. Held to what the connection makes possible.</param>
        public void Hear(int seat, int stamp, int arrived, FighterInput what)
        {
            Fighter f = Fighters[seat];
            what.Held &= Held.All;
            what.X = float.IsNaN(what.X) ? 0f : Num.Clamp(what.X, -1f, 1f);
            what.Y = float.IsNaN(what.Y) ? 0f : Num.Clamp(what.Y, -1f, 1f);
            if (what.Punch < 0 || what.Punch > 5) what.Punch = FighterInput.NoPunch;
            if (what.Punch != FighterInput.NoPunch && Phase == BoutPhase.Down && f.Down && arrived - mashedAt[seat] >= MashGap)
            {
                mashedAt[seat] = arrived;
                mash[seat] += 1f;
            }
            f.Hear(Num.Clamp(stamp, arrived - f.Lag, arrived), arrived, what);
        }

        /// <summary>A fighter's line dropped, or is back. The bout stops and waits, for so long in all.</summary>
        public void Away(int seat, bool gone)
        {
            if (Over || away[seat] == gone) return;
            away[seat] = gone;
            goneFor[seat] = 0;
            if (gone)
            {
                Fighters[seat].Hear(Tick, Tick, FighterInput.Nothing);
                // Nobody starts anything new, but what's already on its way still lands: pulling the plug is no defence.
                foreach (Fighter f in Fighters) f.LiveFrom = int.MaxValue;
            }
            else if (!away[1 - seat] && Phase == BoutPhase.Fight) Go(BoutPhase.Ready, 2f);
            else if (!away[1 - seat] && Phase == BoutPhase.Held)
            {
                if (heldFrom == BoutPhase.Fight) Go(BoutPhase.Ready, 2f);
                else Go(heldFrom, heldWait / (float)Fighter.Rate);
            }
        }

        /// <summary>How much longer the bout will wait for a fighter whose line is down.</summary>
        public float HeldLeft(int seat) => Num.Min(heldLeft[seat], Fighter.Ticks(HeldAtOnce) - goneFor[seat]) / (float)Fighter.Rate;

        /// <summary>A fighter has left for good.</summary>
        public void Forfeit(int seat)
        {
            if (!Over) End(1 - seat, "FORFEIT");
        }

        // ---------------------------------------------------------------- one tick

        public void Step()
        {
            Tick++;
            // Whose clock goes first takes turns, for the rare tick where both have something settled in it.
            Run(Fighters[Tick & 1]);
            Run(Fighters[1 - (Tick & 1)]);
            foreach (Fighter f in Fighters)
                if (f.Open != Spot.None && Tick >= f.OpenUntil && !Answered(f)) CoverUp(f);

            if (Over) return;
            for (int s = 0; s < 2; s++)
                if (away[s] && (--heldLeft[s] <= 0 || ++goneFor[s] >= Fighter.Ticks(HeldAtOnce))) { End(1 - s, "WALKED OUT"); return; }
            if (Phase == BoutPhase.Held) return;
            if ((away[0] || away[1]) && swings.Count == 0 && !Out(Fighters[0]) && !Out(Fighters[1]))
            {
                heldFrom = Phase;
                heldWait = wait;
                Go(BoutPhase.Held, 0f);
                return;
            }

            if (wait > 0) wait--;
            switch (Phase)
            {
                case BoutPhase.Intro:
                    if (wait == 0) Go(BoutPhase.Ready, 1.3f);
                    break;
                case BoutPhase.Ready:
                    if (wait > 0) break;
                    foreach (Fighter f in Fighters) f.LiveFrom = Tick;
                    Go(BoutPhase.Fight, 0f);
                    break;
                case BoutPhase.Fight:
                    if (!away[0] && !away[1]) clock--;
                    if (Fighters[0].Hp <= 0f || Fighters[1].Hp <= 0f) KnockDown();
                    else if (clock <= 0) EndRound();
                    else if (!away[0] && !away[1])
                        foreach (Fighter f in Fighters) f.Hp = Num.Min(Fighter.MaxHp, f.Hp + Fighter.MaxHp * Fighter.Mend / Fighter.Ticks(1f));
                    break;
                case BoutPhase.Down:
                    CountOn();
                    break;
                case BoutPhase.RoundEnd:
                    if (wait > 0) break;
                    if (Round == Rounds) { Decide(); break; }
                    Round++;
                    clock = Fighter.Ticks(RoundLength);
                    foreach (Fighter f in Fighters) f.Hp += (Fighter.MaxHp - f.Hp) * 0.35f;
                    ToMarks();
                    Go(BoutPhase.Ready, 1.3f);
                    break;
            }
        }

        bool Out(Fighter f) => Phase == BoutPhase.Fight && f.Hp <= 0f;

        void Go(BoutPhase p, float seconds)
        {
            Phase = p;
            wait = Fighter.Ticks(seconds);
            Tell(new BoutEvent { What = BoutNews.Phase, By = -1, Phase = p, Number = Round, Until = p == BoutPhase.Fight ? Tick + clock : Tick + wait });
        }

        void Tell(BoutEvent e)
        {
            if (e.OnAll == 0) e.OnBy = e.OnOther = e.OnAll = Tick;
            News.Add(e);
        }

        void ToMarks()
        {
            swings.Clear();
            Fighters[0].Place(0f, -Mark);
            Fighters[1].Place(0f, Mark);
            foreach (Fighter f in Fighters) f.LiveFrom = int.MaxValue;
        }

        void Halt()
        {
            swings.Clear();
            foreach (Fighter f in Fighters)
            {
                f.StopEverything();
                f.LiveFrom = int.MaxValue;
            }
        }

        // ---------------------------------------------------------------- punches

        void Run(Fighter f)
        {
            Fighter other = Fighters[1 - f.Seat];
            while (f.Now < Tick - f.Lag)
            {
                int code = f.Step(other);
                if (code != FighterInput.NoPunch) Throw(f, other, code / 3, (PunchType)(code % 3));
                foreach (Swing w in swings)
                {
                    if (w.By == f.Seat && w.Arrives == f.Now) { w.FromX = f.X; w.FromZ = f.Z; w.Tall = f.Sway.Tall; }
                    if (w.By != f.Seat && w.Lands - Fighter.Ticks(Punches.StrikeTime(KindOf(w.Type))) == f.Now) { w.AimX = f.X; w.AimZ = f.Z; }
                }
                for (int i = 0; i < swings.Count; i++)
                {
                    Swing w = swings[i];
                    if (w.By == f.Seat || w.Lands > f.Now) continue;
                    swings.RemoveAt(i);
                    Judge(w, other, f);
                    i = -1;            // what it did may have called off others
                }
                if (f.Rushing && !swings.Exists(w => w.By == f.Seat && w.Rush && w.Arrives > f.Now)) f.Rushing = false;
            }
        }

        void Throw(Fighter by, Fighter at, int side, PunchType t)
        {
            bool rush = by.RushReady;
            int wind = rush ? Fighter.Ticks(RushWind) : WindFor(side, t, by.Stats.Speed);
            var w = new Swing
            {
                Id = ++nextId, By = by.Seat, Side = side, Type = t, Start = Tick, Wind = wind, Pressed = by.Now, Lands = Tick + at.View + wind,
                FromX = by.X, FromZ = by.Z, AimX = at.X, AimZ = at.Z, Load = 1f, Balance = 1f, Behind = 1f, Rush = rush
            };
            w.InReach = Range <= ReachOf(w);
            Tell(new BoutEvent
            {
                What = BoutNews.Throw, By = by.Seat, Id = w.Id, Side = side, Type = t, Wind = wind, Rush = rush,
                OnBy = w.Pressed, OnOther = Tick + at.View, OnAll = Tick
            });
            if (rush)
            {
                by.Rush = 0f;
                by.Run.End();
                int gap = Fighter.Ticks(RushGap);
                for (int i = 0; i < RushBlows; i++)
                    swings.Add(new Swing
                    {
                        Id = w.Id, By = w.By, Side = i % 2 == 0 ? side : 1 - side, Type = t, Start = Tick, Wind = wind + i * gap, Pressed = w.Pressed,
                        Lands = w.Lands + i * gap, FromX = w.FromX, FromZ = w.FromZ, AimX = w.AimX, AimZ = w.AimZ, Load = 1f, Balance = 1f, Behind = 1f,
                        Rush = true, Last = i == RushBlows - 1, InReach = w.InReach
                    });
                by.Thrown += RushBlows;
                by.CommitRush(w.Arrives + (RushBlows - 1) * gap);
                return;
            }
            w.Load = by.Stance.LoadFor(side, t, by.Sway.DuckAmount, by.Sway.Lean);
            by.Stance.Recoil(side, t);
            by.Feet.Turn(side, t);
            w.Balance = by.Feet.Balance;
            w.Behind = by.Charge.Spend(Charge.CostOf(side, t), w.Balance);
            by.Run.Hold();
            by.Thrown++;
            by.Commit(side, w.Arrives);
            swings.Add(w);
        }

        /// <summary>A pilot's uppercut digs to the body, so that's how it's defended; the rest are what they look like.</summary>
        static AttackKind KindOf(PunchType t) => t == PunchType.Straight ? AttackKind.Jab : t == PunchType.Hook ? AttackKind.Hook : AttackKind.Body;

        static float ReachOf(Swing w) =>
            Punches.Reach(w.Side, w.Type) + (w.Type == PunchType.Straight ? w.Tall * 0.1f : 0f) + (w.Rush ? RushReach : 0f);

        /// <summary>The punch has arrived, and what the other fighter was doing at that moment is known.</summary>
        void Judge(Swing w, Fighter by, Fighter at)
        {
            float range = Apart(w.FromX, w.FromZ, at.X, at.Z), reach = ReachOf(w);
            var e = new BoutEvent
            {
                What = BoutNews.Blow, By = by.Seat, Id = w.Id, Side = w.Side, Type = w.Type, Rush = w.Rush,
                OnBy = w.Arrives, OnOther = w.Lands, OnAll = w.Start + w.Wind
            };
            // They face each other, so one's left hand comes from the other's right.
            int from = 1 - w.Side;
            AttackKind kind = KindOf(w.Type);
            if (range > reach && !w.InReach)
            {
                // It never could have reached: nobody dodged anything.
                e.Result = PunchResult.Short;
                by.Run.End();
                Tell(e);
                return;
            }
            Posture p = at.Posture;
            DefenseResult r = Defence.Judge(kind, from, p, range, reach, Apart(at.X, at.Z, w.AimX, w.AimZ), out float mult, out string how);
            if (r != DefenseResult.Hit && !w.Rush) at.Stopped(w.Start);
            if (r == DefenseResult.Evaded)
            {
                e.Result = PunchResult.Missed;
                e.Text = how;
                Tell(e);
                by.Run.End();
                at.Evades++;
                Meter(at, w.Rush ? 0f : Defence.RushEvade);
                if (w.Rush && !w.Last) return;
                at.Charge.Gain(Charge.Evaded);
                by.Charge.Drain(Charge.Foiled);
                OpenUp(by, Openings.After(kind, from, false), OpenTime * 1.1f, true);
                return;
            }

            float power = w.Rush ? RushPower : Punches.Damage(w.Side, w.Type) * w.Load * Punches.RangeMul(range, w.Type)
                                               * Num.Lerp(0.7f, 1f, w.Balance) * (1f + by.Run.Bonus(w.Balance)) * w.Behind;
            power *= by.Stats.Power * Wear / at.Stats.Armour;
            if (r == DefenseResult.Blocked)
            {
                e.Result = PunchResult.Blocked;
                e.Perfect = !w.Rush && at.FreshGuard(from);
                float depth = kind == AttackKind.Upper ? Num.Min(at.Depth(0), at.Depth(1)) : at.Depth(from);
                float chip = power * (w.Rush ? Num.Lerp(0.8f, 0.45f, depth) : Clean * Defence.Through(depth, e.Perfect));
                chip = Num.Min(chip, Num.Max(0f, at.Hp - 1f));
                at.Hp -= chip;
                by.Points += chip;
                e.Damage = chip;
                at.Blocks++;
                Tell(e);
                at.ColdUntil = at.Now + Fighter.Ticks(0.9f);
                if (w.Rush && !w.Last) return;
                at.Stance.Caught(from);
                Meter(at, e.Perfect ? Defence.RushPerfect : Defence.RushBlock);
                at.Charge.Gain(e.Perfect ? Charge.Perfect : Charge.Blocked);
                by.Charge.Drain(Charge.Foiled * 0.6f);
                Spot gap = Openings.After(kind, from, true);
                OpenUp(by, gap, OpenTime * (e.Perfect ? Openings.PerfectBonus : 1f), true, Openings.Beside(gap, from));
                return;
            }

            if (!w.Rush && w.Type == PunchType.Hook && at.Open != Spot.None && w.Side == Openings.ArmOut(at.Open, at.Beside))
            {
                // The arm that threw is still out on that side, and the hook hits it.
                e.Result = PunchResult.Blocked;
                e.Text = Openings.InTheWay;
                Tell(e);
                at.OpenUntil -= (int)(Openings.WrongPunch * at.OpenLength);
                return;
            }

            // Ducking into an uppercut meets it halfway; nothing else would stop somebody who never stands up.
            if (w.Type == PunchType.Upper && p.Ducked) mult *= 1.5f;
            int code = Combos.Code(w.Side, w.Type);
            Combination combination = w.Rush || w.Balance < Feet.GoodBalance || w.Behind < 1f ? null : by.Run.Finishing(code);
            if (combination != null) power *= 1f + combination.Bonus * w.Balance;
            bool big = combination != null && combination.Punches.Length >= 3;
            bool loaded = !w.Rush && w.Behind >= 1f && (big || w.Load >= 1.25f && w.Balance >= 0.5f);

            bool flurry = at.Now < at.ColdUntil;
            if (!w.Rush && at.Open == Spot.None) at.ColdUntil = at.Now + Fighter.Ticks(0.9f);
            Swing its = swings.Find(s => s.By == at.Seat && s.Arrives > at.Now);
            bool counter = its != null && !w.Rush && !flurry && at.Now - its.Pressed < its.Wind * 0.6f;
            Spot spot = !w.Rush && at.Beside != Spot.None && Openings.Fits(at.Beside, w.Side, w.Type) ? at.Beside : at.Open;
            bool fits = !w.Rush && Openings.Fits(spot, w.Side, w.Type), finish = false;
            bool high = w.Type != PunchType.Upper || fits && spot == Spot.Chin;
            float worth;
            if (fits)
            {
                at.Chain++;
                if (spot == Spot.Chin) at.Chins++;
                finish = at.Chain >= ChainMax;
                worth = Openings.Worth(spot) * (finish ? Openings.Finish : 1f);
            }
            else worth = w.Rush || at.Now < at.StaggerUntil ? 1f : spot != Spot.None ? Openings.Chip : Clean * (counter ? 1.6f : 1f);

            float dealt = Num.Min(at.Hp, power * worth * mult);
            at.TakeHit(dealt, !high, w.Rush);
            by.Points += dealt;
            by.Landed++;
            if (!w.Rush)
            {
                by.Run.Landed(code);
                by.BestCombo = Num.Max(by.BestCombo, by.Run.Count);
                Meter(by, counter ? 0.12f : fits ? 0.045f : loaded ? 0.06f : 0.03f);
            }
            e.Result = counter ? PunchResult.Counter : fits ? PunchResult.Opening : PunchResult.Hit;
            e.Damage = dealt;
            e.Heavy = loaded || counter || fits;
            e.Broke = finish;
            e.Spot = spot;
            e.Chain = at.Chain;
            e.Text = combination?.Name;
            Tell(e);
            if (fits)
            {
                by.Feet.Plant();
                by.Charge.Gain(Charge.Opening);
            }
            // A flurry stops at the first real hit its thrower takes.
            if (at.Rushing && !w.Rush || counter) CallOff(at);

            if (finish)
            {
                CoverUp(at);
                at.StaggerUntil = at.Now + Fighter.Ticks(0.75f);
                at.SteadyUntil = at.Now + Fighter.Ticks(2.2f);
            }
            else if (fits) OpenUp(at, Openings.Next(spot, w.Side, at.Chins), OpenTime * Num.Pow(Openings.Hurry, at.Chain), false);
            else if (spot != Spot.None)
            {
                // The wrong punch: it lands, but it wakes them up.
                if (!w.Rush) at.OpenUntil -= (int)(Openings.WrongPunch * at.OpenLength);
            }
            else if (counter) OpenUp(at, high ? Spot.Chin : w.Side == 0 ? Spot.HeadLeft : Spot.HeadRight, OpenTime, true);
            else if (big && at.Now >= at.SteadyUntil)
            {
                at.SteadyUntil = at.Now + Fighter.Ticks(5f);
                OpenUp(at, high ? Spot.Chin : w.Side == 0 ? Spot.HeadRight : Spot.HeadLeft, OpenTime * 0.85f, true);
            }
        }

        void Meter(Fighter f, float amount)
        {
            if (f.AddRush(amount)) Tell(new BoutEvent { What = BoutNews.RushReady, By = f.Seat });
        }

        /// <summary>
        /// Leaves a fighter open. It lasts as long on the other one's screen as it should: from when they'll have seen it.
        /// </summary>
        void OpenUp(Fighter f, Spot s, float seconds, bool fresh, Spot beside = Spot.None)
        {
            CallOff(f);
            f.OpenUp(s, seconds, Tick + Fighters[1 - f.Seat].View, fresh, beside);
            Tell(new BoutEvent { What = BoutNews.Open, By = f.Seat, Spot = s, Beside = beside, Until = f.OpenUntil, Chain = f.Chain });
        }

        /// <summary>A punch thrown in time to get into the gap is on its way, so the gap has to stay until it does.</summary>
        bool Answered(Fighter f) => swings.Exists(w => w.By != f.Seat && w.Arrives <= f.OpenUntil);

        void CoverUp(Fighter f)
        {
            f.Open = f.Beside = Spot.None;
            f.Chain = f.Chins = 0;
            Tell(new BoutEvent { What = BoutNews.Cover, By = f.Seat });
        }

        /// <summary>Knocks away whatever a fighter is still winding up. What has already left comes through.</summary>
        void CallOff(Fighter f)
        {
            Swing w = swings.Find(s => s.By == f.Seat && s.Arrives > f.Now);
            if (w == null) { f.Rushing = false; return; }
            swings.RemoveAll(s => s.By == f.Seat && s.Arrives > f.Now);
            f.Uncommit();
            Tell(new BoutEvent { What = BoutNews.Cut, By = f.Seat, Id = w.Id });
        }

        // ---------------------------------------------------------------- knockdowns, rounds and the decision

        void KnockDown()
        {
            Halt();
            Count = 0;
            countWait = Fighter.Ticks(1.3f);
            for (int s = 0; s < 2; s++)
            {
                Fighter f = Fighters[s];
                if (f.Hp > 0f) continue;
                f.Down = true;
                f.Knockdowns++;
                Fighters[1 - s].Points += 20f;
                mash[s] = 0f;
                Tell(new BoutEvent { What = BoutNews.Down, By = s, Number = f.Knockdowns });
            }
            bool a = Fighters[0].Knockdowns >= 3, b = Fighters[1].Knockdowns >= 3;
            if (a || b) End(a && b ? -1 : a ? 1 : 0, "T.K.O.");
            else Go(BoutPhase.Down, 0f);
        }

        void CountOn()
        {
            for (int s = 0; s < 2; s++)
            {
                Fighter f = Fighters[s];
                if (!f.Down) continue;
                if (mash[s] >= MashNeed(s))
                {
                    f.Down = false;
                    f.Hp = Fighter.MaxHp * (f.Knockdowns == 1 ? 0.5f : 0.35f);
                    f.Feet.Reset();
                    Tell(new BoutEvent { What = BoutNews.Up, By = s });
                }
                else mash[s] = Num.Max(0f, mash[s] - 1.6f / Fighter.Rate);
            }
            bool a = Fighters[0].Down, b = Fighters[1].Down;
            if (!a && !b) { Go(BoutPhase.Ready, 1f); return; }
            if (--countWait > 0) return;
            countWait = Fighter.Rate;
            Count++;
            Tell(new BoutEvent { What = BoutNews.Count, By = -1, Number = Count });
            if (Count >= 10) End(a && b ? -1 : a ? 1 : 0, "K.O.");
        }

        void EndRound()
        {
            Halt();
            Go(BoutPhase.RoundEnd, 2.6f);
        }

        void Decide()
        {
            float a = Fighters[0].Points, b = Fighters[1].Points;
            End(Num.Abs(a - b) < 0.5f ? -1 : a > b ? 0 : 1, "DECISION");
        }

        void End(int winner, string how)
        {
            Halt();
            Winner = winner;
            How = how;
            Phase = BoutPhase.Result;
            Tell(new BoutEvent { What = BoutNews.End, By = -1, Number = winner, Text = how });
        }
    }
}
