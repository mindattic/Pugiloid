using System;
using System.Collections.Generic;

namespace ScrapJockey
{
    // How each fighter fights (RSB-T37): plain data and plain rules, with nothing of Unity's in them, so a server can run
    // them too. Opponent acts them out. Sides are the screen's: 0 = left, 1 = right.

    /// <summary>The one defence that answers a special. Any is an ordinary punch; None can't be answered.</summary>
    public enum Answer { Any, BlockHigh, BlockLow, BlockLate, Lean, LeanAway, Duck, Step, HitBody, HoldStill, None }

    /// <summary>When a sequence comes to mind. Anything but Always joins the choice only while it's true.</summary>
    public enum When { Always, PilotHigh, PilotLow, PilotDucks, PilotLeans, Blocked, Missed, Landed, Repeats, Hurt }

    /// <summary>How it chooses what to throw next.</summary>
    public enum Habit { None, InOrder, YourLastHand, YourLastPunch }

    /// <summary>What sets a quirk off, and what the robot then does.</summary>
    public enum Trigger { None, Threw, Landed, Missed, PerfectBlocked, Swayed, HeadHit, HeadOpened }
    public enum Effect { None, Vent, Pose, Rage, Open, Answer }

    /// <summary>The sound of a tell.</summary>
    public enum Cue { Chirp, Tick, Stamp, Inhale, Whirr, Shriek, Drone }

    public struct Blow
    {
        public AttackKind Kind;
        public bool Other;             // thrown with the hand the sequence didn't start with
        public float Speed;            // its wind-up, against the fighter's own
        public bool Feint;
    }

    /// <summary>
    /// Punches it likes to throw together, written a letter each: J jab, H hook, U uppercut, B body blow. A small letter is
    /// the other hand. After a letter, - holds it back, + hurries it and ! is a feint.
    /// </summary>
    public sealed class Sequence
    {
        public Blow[] Blows;
        public float Weight;
        public When When;
        public bool Tap;               // it knocks its gloves together first

        public Sequence(Blow[] blows, bool tap)
        {
            Blows = blows;
            Weight = 1f;
            Tap = tap;
        }

        public Sequence(string blows, float weight = 1f, When when = When.Always, bool tap = false)
        {
            Weight = weight;
            When = when;
            Tap = tap;
            var list = new List<Blow>();
            foreach (char c in blows)
            {
                if (c == ' ') continue;
                if (c == '-' || c == '+' || c == '!')
                {
                    Blow last = list[list.Count - 1];
                    if (c == '-') last.Speed *= 1.4f;
                    else if (c == '+') last.Speed *= 0.75f;
                    else last.Feint = true;
                    list[list.Count - 1] = last;
                    continue;
                }
                int kind = "JHUB".IndexOf(char.ToUpperInvariant(c));
                if (kind < 0) throw new ArgumentException("No punch is written '" + c + "' in " + blows);
                list.Add(new Blow { Kind = (AttackKind)kind, Other = char.IsLower(c), Speed = list.Count == 0 ? 1f : 0.62f });
            }
            Blows = list.ToArray();
        }
    }

    /// <summary>
    /// How it holds itself through a special's tell: each fist's place off the chest in metres (x is outward, y up, z back),
    /// then the body. The first fist is the one that swings; a special thrown with both puts them both there.
    /// </summary>
    public sealed class Tell
    {
        public float X, Y, Z, OtherX, OtherY, OtherZ;
        public float Lean, Turn;       // degrees: forward is minus; the punching shoulder drawn away
        public float Rise, Back;       // metres: up on its toes (or crouched), and hopped back
        public float Whirl;            // how fast the fists circle
        public int Beats;              // it's counted in: the pose climbs a step on each, with a sound
        public bool Dark, Steam, Shine;    // its lights go out; it draws steam; its fists blaze

        public Tell(float x, float y, float z, float otherX, float otherY, float otherZ)
        {
            X = x; Y = y; Z = z; OtherX = otherX; OtherY = otherY; OtherZ = otherZ;
        }
    }

    /// <summary>
    /// One fighter's named punch. It's told a long way off, spends extra charge, has one right answer and hurts whoever
    /// gives another. Answered, it leaves the biggest opening the fighter ever gives.
    /// </summary>
    public sealed class SpecialMove
    {
        public string Name, Hint, Advice;      // what's called out, the answer in two or three words, and the corner's line
        public bool Teach;                     // the answer is shown from the first time; otherwise only once it has caught you
        public AttackKind Kind;                // the road the fist takes
        public int Side = -1;                  // always this fist, or either (-1)
        public bool Both;
        public float Windup = 1f, Strike = 0.2f;
        public int Hits = 1;
        public float Power = 2f, Cost = 24f;   // damage against its ordinary punch, and charge
        public Answer Right, Worst;            // Worst hurts a third more
        public float Reach = 3.4f;             // Step: this far off counts as out of its way too
        public float Every = 9f, EveryMax = 12f;   // seconds between them
        public Spot Opens = Spot.Face;         // HeadLeft and BodyLeft mean the side it swung from
        public float OpenFor = 2f;
        public Cue Cue;
        public Tell Tell;

        /// <summary>HoldStill: a punch already on its way when the lights go out isn't held against you.</summary>
        public const float Grace = 0.4f;
        /// <summary>HitBody: how much of the wind-up it can be stopped in. BlockLate: how fresh the guard has to be.</summary>
        public const float StopBefore = 0.88f, Fresh = 0.45f;

        public SpecialMove Copy() => (SpecialMove)MemberwiseClone();

        public Spot GapFor(int side)
        {
            if (Opens == Spot.HeadLeft && side == 1) return Spot.HeadRight;
            if (Opens == Spot.BodyLeft && side == 1) return Spot.BodyRight;
            return Opens;
        }
    }

    /// <summary>The habit that gives it away: when something has happened often enough, it always does the same thing.</summary>
    public sealed class Quirk
    {
        public string Name, Tell, Advice;      // what it's called, what flashes up when it happens, and the corner's line
        public Trigger On;
        public int Count = 1;
        public bool InARow;                    // the count starts again when it goes the other way
        public Effect Does;
        public float Seconds = 1.6f;
        public Spot Opens;
        public string Throws;                  // Answer: the sequence it always comes back with
        Sequence answer;
        public Sequence Reply => answer ??= new Sequence(Throws);
        public Quirk Copy() => (Quirk)MemberwiseClone();
    }

    /// <summary>What a fighter can see of the pilot when it picks a punch.</summary>
    public struct PilotView
    {
        public bool High0, High1, Low0, Low1, Ducking, Leaning;
    }

    /// <summary>One fighter's way of boxing: what it throws, to what rhythm, from what stance, and what's its own.</summary>
    public sealed class Moveset
    {
        public string Summary;
        public Sequence[] Sequences;
        public Habit Habit;
        public float LeadSide = 0.5f;          // how often it starts with its own left, the screen's right
        public float[] Rhythm = { 1f };        // its pauses, one after another, against its usual pause
        public bool Even;                      // every punch of a sequence takes as long as the first
        public float Nettle = 0.35f;           // how much sooner it swings for being hit on guard (less than 0: it backs off)
        public float Punish;                   // chance it counters the third of the same punch in a row
        public float Range = 2.65f, Walk = 0.9f;
        public bool FliesOut;                  // gets back out to its range after an attack
        // How it stands on guard.
        public float Lean = -7f, Sway = 0.07f, SwayRate = 1.3f, Bob = 0.03f, BobRate = 2.4f, Circle, HandDrop;
        public float Shift = 1f;           // how much it passes its weight from foot to foot
        public SpecialMove Special;
        public Quirk Quirk;
        public Moveset Copy() => (Moveset)MemberwiseClone();

        public bool Uses(AttackKind kind)
        {
            foreach (Sequence s in Sequences)
                foreach (Blow b in s.Blows)
                    if (b.Kind == kind) return true;
            return false;
        }

        public int Longest
        {
            get
            {
                int n = 1;
                foreach (Sequence s in Sequences) n = Math.Max(n, s.Blows.Length);
                return n;
            }
        }
    }

    /// <summary>
    /// What one fighter is thinking during a bout: where it is in its rhythm, what the pilot keeps doing, and how close its
    /// quirk is to going off. roll gives a number from 0 to 1.
    /// </summary>
    public sealed class Mind
    {
        readonly Moveset m;
        readonly Func<float> roll;
        int turn, beat, count;
        When outcome = When.Always;
        int lastHand = -1, copyHand = -1;
        PunchType lastType;
        AttackKind copyKind;

        /// <summary>The same punch from the same hand, this many times running.</summary>
        public int Repeats { get; private set; }
        /// <summary>Seconds until it's ready to throw its special.</summary>
        public float SpecialIn { get; set; }

        public Mind(Moveset moves, Func<float> roll)
        {
            m = moves;
            this.roll = roll;
            // The first one waits until there has been a little ordinary boxing to compare it with.
            SpecialIn = Between(m.Special.Every, m.Special.EveryMax) * 0.75f;
        }

        public float Between(float a, float b) => a + (b - a) * roll();

        public void SpecialThrown() => SpecialIn = Between(m.Special.Every, m.Special.EveryMax);

        /// <summary>How long it waits this time, against its usual pause.</summary>
        public float Pause() => m.Rhythm[beat++ % m.Rhythm.Length];

        /// <summary>The pilot threw something, whatever came of it.</summary>
        public void Saw(int hand, PunchType type)
        {
            Repeats = hand == lastHand && type == lastType ? Repeats + 1 : 1;
            lastHand = hand;
            lastType = type;
        }

        /// <summary>The pilot landed one cleanly. A copycat remembers it, and says so.</summary>
        public bool Felt(int hand, PunchType type)
        {
            if (m.Habit != Habit.YourLastPunch) return false;
            copyHand = hand;
            copyKind = type == PunchType.Straight ? AttackKind.Jab : type == PunchType.Hook ? AttackKind.Hook : AttackKind.Body;
            return true;
        }

        /// <summary>How its last attack went, which some sequences wait for.</summary>
        public void Went(When how) => outcome = how;

        /// <summary>Counts toward its quirk; true when that sets it off.</summary>
        public bool Count(Trigger t)
        {
            Quirk q = m.Quirk;
            if (q.On == Trigger.None || q.On != t || ++count < q.Count) return false;
            count = 0;
            return true;
        }

        /// <summary>It went the other way, so a quirk that needs a run of them starts again.</summary>
        public void Break(Trigger t)
        {
            if (m.Quirk.InARow && m.Quirk.On == t) count = 0;
        }

        /// <summary>The hand it means to lead with, as far as it knows before it goes.</summary>
        public int Leaning => m.Habit == Habit.YourLastHand ? lastHand : m.Habit == Habit.YourLastPunch ? copyHand : -1;
        public bool TapNext => m.Habit == Habit.InOrder && m.Sequences[turn % m.Sequences.Length].Tap;

        bool Holds(When w, in PilotView v, float health)
        {
            switch (w)
            {
                case When.Always: return true;
                case When.PilotHigh: return v.High0 || v.High1;
                case When.PilotLow: return v.Low0 || v.Low1;
                case When.PilotDucks: return v.Ducking;
                case When.PilotLeans: return v.Leaning;
                case When.Repeats: return Repeats >= 3;
                case When.Hurt: return health < 0.4f;
                default: return outcome == w;
            }
        }

        /// <summary>What it throws next, and with which hand first. smart: it goes where the guard isn't.</summary>
        public Sequence Next(in PilotView v, float health, bool smart, out int side)
        {
            side = roll() < m.LeadSide ? 1 : 0;
            if (smart)
            {
                if ((v.High0 && !v.High1) || (v.Low0 && !v.Low1)) side = 1;
                else if ((v.High1 && !v.High0) || (v.Low1 && !v.Low0)) side = 0;
            }
            if (m.Habit == Habit.YourLastHand && lastHand >= 0) side = lastHand;
            if (m.Habit == Habit.InOrder) return m.Sequences[turn++ % m.Sequences.Length];
            if (copyHand >= 0)
            {
                side = copyHand;
                copyHand = -1;
                return new Sequence("JHUB".Substring((int)copyKind, 1));
            }

            float sum = 0f;
            foreach (Sequence s in m.Sequences) if (Holds(s.When, v, health)) sum += s.Weight;
            float r = roll() * sum;
            Sequence pick = m.Sequences[0];
            foreach (Sequence s in m.Sequences)
            {
                if (!Holds(s.When, v, health)) continue;
                pick = s;
                r -= s.Weight;
                if (r < 0f) break;
            }
            return pick;
        }
    }

    /// <summary>The ten movesets, in ladder order (RSB-T37, RSB-T38).</summary>
    public static class Movesets
    {
        static readonly Dictionary<string, Moveset> all = new Dictionary<string, Moveset>(StringComparer.OrdinalIgnoreCase)
        {
            // Goes by the manual: the same three punches in the same order, for ever.
            ["RIVET"] = new Moveset
            {
                Summary = "Jab, jab, body blow, over and over",
                Habit = Habit.InOrder, LeadSide = 1f, Nettle = 0.2f,
                Sequences = new[] { new Sequence("J"), new Sequence("j"), new Sequence("B", tap: true) },
                Special = new SpecialMove
                {
                    Name = "DROP HAMMER", Hint = "LEAN ASIDE", Teach = true, Advice = "Fist over its head: lean aside. Never duck under it",
                    Kind = AttackKind.Jab, Side = 0, Windup = 1.4f, Strike = 0.2f, Power = 1.8f, Cost = 22f, Right = Answer.Lean, Worst = Answer.Duck,
                    Every = 11f, EveryMax = 13f, Opens = Spot.Face, OpenFor = 2.5f, Cue = Cue.Drone,
                    Tell = new Tell(-0.02f, 0.95f, 0f, 0.1f, -0.25f, -0.35f) { Lean = 5f, Turn = 36f, Rise = 0.03f }
                },
                Quirk = new Quirk { Name = "BY THE MANUAL", Advice = "Jab, jab, body. When its gloves knock together, block low" }
            },

            // A bull: hooks in pairs, mostly from its right, and a temper.
            ["AUROCH"] = new Moveset
            {
                Summary = "Heavy hooks in pairs, swung from its right",
                LeadSide = 0.3f, Nettle = 0.6f, Walk = 1.15f, Range = 2.5f, Rhythm = new[] { 1f, 1.2f },
                Lean = -17f, Sway = 0.13f, SwayRate = 0.9f, Bob = 0.045f, BobRate = 1.6f,
                Sequences = new[]
                {
                    new Sequence("H", 1.1f), new Sequence("H h", 1f), new Sequence("B H", 0.7f), new Sequence("H h H-", 1.2f, When.Landed),
                    new Sequence("B b", 1f, When.PilotHigh)
                },
                Special = new SpecialMove
                {
                    Name = "STAMPEDE", Hint = "STEP OUT OF ITS WAY", Teach = true, Advice = "Two stamps, then the charge. Step off its line",
                    Kind = AttackKind.Body, Both = true, Windup = 1.35f, Strike = 0.3f, Power = 1.9f, Cost = 26f, Right = Answer.Step, Worst = Answer.BlockHigh,
                    Every = 10f, EveryMax = 13f, Opens = Spot.BodyLeft, OpenFor = 2.3f, Cue = Cue.Stamp,
                    Tell = new Tell(0.22f, -0.38f, 0.42f, 0.22f, -0.38f, 0.42f) { Lean = -34f, Rise = -0.13f, Back = 0.22f, Beats = 2, Steam = true }
                },
                Quirk = new Quirk
                {
                    Name = "SEES RED", Tell = "IT SEES RED", Advice = "Three to the head and it drops its guard and swings. Make it miss",
                    On = Trigger.HeadHit, Count = 3, InARow = true, Does = Effect.Rage, Seconds = 4.5f
                }
            },

            // A stoker: hooks to the head and body that build up heat it has to let go of.
            ["FURNACE"] = new Moveset
            {
                Summary = "Hooks upstairs and down, close in",
                LeadSide = 0.4f, Range = 2.45f, Walk = 0.8f, Rhythm = new[] { 0.8f, 0.8f, 1.4f },
                Lean = -10f, Sway = 0.05f, SwayRate = 1.1f, Bob = 0.02f, BobRate = 3.4f,
                Sequences = new[]
                {
                    new Sequence("B h", 1.1f), new Sequence("H b", 1f), new Sequence("H-", 0.6f), new Sequence("B", 0.7f),
                    new Sequence("B b h", 1.4f, When.PilotHigh), new Sequence("H h", 1.2f, When.PilotLow)
                },
                Special = new SpecialMove
                {
                    Name = "BACKDRAFT", Hint = "BLOCK LOW, BOTH HANDS", Teach = true, Advice = "When it breathes in, get both hands low",
                    Kind = AttackKind.Body, Both = true, Windup = 1.25f, Strike = 0.18f, Power = 1.9f, Cost = 26f, Right = Answer.BlockLow, Worst = Answer.BlockHigh,
                    Every = 10f, EveryMax = 12f, Opens = Spot.Chin, OpenFor = 2.2f, Cue = Cue.Inhale,
                    Tell = new Tell(0.1f, -0.2f, 0.22f, 0.1f, -0.2f, 0.22f) { Lean = 17f, Rise = 0.02f, Steam = true, Shine = true }
                },
                Quirk = new Quirk
                {
                    Name = "OVERHEATS", Tell = "VENTING", Advice = "Count its punches: every seventh makes it vent. Hit it then",
                    On = Trigger.Threw, Count = 7, Does = Effect.Vent, Seconds = 1.7f
                }
            },

            // A flyer: in from long range with straights, and out again.
            ["KESTREL"] = new Moveset
            {
                Summary = "Darts in with straights and flies back out",
                LeadSide = 0.65f, Nettle = -0.25f, Range = 3.02f, Walk = 1.3f, FliesOut = true, Rhythm = new[] { 1.1f, 0.6f },
                Lean = -3f, Sway = 0.12f, SwayRate = 2.6f, Bob = 0.055f, BobRate = 6f,
                Sequences = new[]
                {
                    new Sequence("J", 1f), new Sequence("J J+", 1.1f), new Sequence("J j", 0.9f), new Sequence("H", 1.6f, When.PilotLeans),
                    new Sequence("U", 1.8f, When.PilotDucks)
                },
                Special = new SpecialMove
                {
                    Name = "STOOP", Hint = "DUCK", Teach = true, Advice = "Wings out, then the dive. Duck and it goes over you",
                    Kind = AttackKind.Jab, Both = true, Windup = 1.15f, Strike = 0.28f, Power = 2f, Cost = 24f, Right = Answer.Duck, Worst = Answer.BlockHigh, Reach = 4.6f,
                    Every = 9f, EveryMax = 12f, Opens = Spot.Chin, OpenFor = 2.1f, Cue = Cue.Shriek,
                    Tell = new Tell(0.55f, 0.55f, 0.12f, 0.55f, 0.55f, 0.12f) { Lean = -14f, Rise = 0.08f, Back = 0.35f }
                },
                Quirk = new Quirk
                {
                    Name = "SHOWS OFF", Tell = "SHOWING OFF", Advice = "Every second hit it lands, it stops to spread its wings. Punch it",
                    On = Trigger.Landed, Count = 2, Does = Effect.Pose, Seconds = 1.5f
                }
            },

            // A fencer: still, upright, one long line, and an answer ready for whatever misses.
            ["STILETTO"] = new Moveset
            {
                Summary = "Long fast straights, uppercuts for duckers",
                LeadSide = 0.75f, Nettle = 0.1f, Punish = 0.35f, Range = 2.8f, Rhythm = new[] { 1.2f, 0.7f, 1f },
                Lean = -2f, Sway = 0.03f, SwayRate = 0.8f, Bob = 0.012f, BobRate = 1.5f,
                Sequences = new[]
                {
                    new Sequence("J", 1.2f), new Sequence("J j", 1f), new Sequence("J U", 0.6f), new Sequence("U-", 0.4f),
                    new Sequence("U", 2.5f, When.PilotDucks), new Sequence("B J", 1.3f, When.Blocked)
                },
                Special = new SpecialMove
                {
                    Name = "THREAD THE NEEDLE", Hint = "LEAN AWAY FROM THAT FIST", Advice = "It goes between your gloves. Lean away from the fist it aims",
                    Kind = AttackKind.Jab, Windup = 1f, Strike = 0.13f, Power = 2f, Cost = 24f, Right = Answer.LeanAway, Worst = Answer.Lean, Reach = 3.7f,
                    Every = 9f, EveryMax = 11f, Opens = Spot.HeadLeft, OpenFor = 1.9f, Cue = Cue.Shriek,
                    Tell = new Tell(0.12f, 0.16f, -0.08f, -0.05f, 0.18f, -0.62f) { Lean = -5f, Turn = 56f, Shine = true }
                },
                Quirk = new Quirk
                {
                    Name = "RIPOSTE", Tell = "RIPOSTE", Advice = "When it sways off your jab it jabs straight back. Block that",
                    On = Trigger.Swayed, Does = Effect.Answer, Throws = "J"
                }
            },

            // A clock: three-beat phrases, every punch as far apart as the last.
            ["CADENCE"] = new Moveset
            {
                Summary = "Three-punch phrases, dead on the beat",
                Even = true, LeadSide = 0.5f, Nettle = 0f, Punish = 0.2f,
                Lean = -4f, Sway = 0.1f, SwayRate = 3.31f, Bob = 0f, BobRate = 3.31f, Shift = 0.4f,      // sways once every two beats of its pause
                Sequences = new[]
                {
                    new Sequence("J j B", 1f), new Sequence("J J h", 1f), new Sequence("B b H", 0.8f), new Sequence("J b J", 1.2f, When.PilotHigh)
                },
                Special = new SpecialMove
                {
                    Name = "DOWNBEAT", Hint = "BOTH HANDS UP ON FOUR", Advice = "Count its four clicks, then both hands high",
                    Kind = AttackKind.Jab, Both = true, Windup = 1.4f, Strike = 0.16f, Power = 2f, Cost = 26f, Right = Answer.BlockHigh, Worst = Answer.Duck,
                    Every = 9f, EveryMax = 11f, Opens = Spot.Face, OpenFor = 1.9f, Cue = Cue.Tick,
                    Tell = new Tell(0.12f, 0.72f, 0f, 0.12f, 0.72f, 0f) { Lean = 6f, Rise = 0.05f, Beats = 4 }
                },
                Quirk = new Quirk
                {
                    Name = "KEEPS TIME", Tell = "OUT OF TIME", Advice = "Catch one with a perfect block and it loses the beat",
                    On = Trigger.PerfectBlocked, Does = Effect.Open, Opens = Spot.Chin, Seconds = 2.3f
                }
            },

            // A whirlwind: bursts of three with feints in them, then a breath.
            ["CYCLONE"] = new Moveset
            {
                Summary = "Bursts of three with feints, then a breather",
                LeadSide = 0.5f, Rhythm = new[] { 0.45f, 0.45f, 2.1f }, Circle = 0.1f, Walk = 1.1f,
                Lean = -8f, Sway = 0.1f, SwayRate = 2.2f, Bob = 0.03f, BobRate = 5f,
                Sequences = new[]
                {
                    new Sequence("J h B", 1f), new Sequence("H h H", 0.9f), new Sequence("B b J", 0.9f), new Sequence("J j h", 1f),
                    new Sequence("H! b J", 0.7f), new Sequence("U", 1.2f, When.PilotDucks)
                },
                Special = new SpecialMove
                {
                    Name = "TWISTER", Hint = "STAY DOWN UNDER ALL FOUR", Advice = "It winds up its fists for four hooks. Duck, and stay ducked",
                    Kind = AttackKind.Hook, Windup = 1.05f, Strike = 0.24f, Hits = 4, Power = 0.75f, Cost = 30f, Right = Answer.Duck, Worst = Answer.Lean,
                    Every = 9f, EveryMax = 12f, Opens = Spot.Chin, OpenFor = 1.9f, Cue = Cue.Whirr,
                    Tell = new Tell(0.5f, 0.12f, 0.05f, 0.5f, 0.12f, 0.05f) { Lean = -9f, Turn = 34f, Whirl = 15f }
                },
                Quirk = new Quirk
                {
                    Name = "SPINS ITSELF DIZZY", Tell = "DIZZY", Advice = "Make it miss twice running and it goes dizzy. Move, don't block",
                    On = Trigger.Missed, Count = 2, InARow = true, Does = Effect.Open, Opens = Spot.Chin, Seconds = 2.2f
                }
            },

            // A siege engine: one blow at a time, and nothing hurries it.
            ["BULWARK"] = new Moveset
            {
                Summary = "One heavy blow at a time, mostly rising",
                LeadSide = 0.35f, Nettle = 0f, Range = 2.5f, Walk = 0.65f, Rhythm = new[] { 1.1f, 0.9f },
                Lean = -6f, Sway = 0.04f, SwayRate = 0.7f, Bob = 0.02f, BobRate = 1.1f,
                Sequences = new[]
                {
                    new Sequence("U", 1.2f), new Sequence("H-", 0.8f), new Sequence("B", 0.9f), new Sequence("U-", 0.5f),
                    new Sequence("B H", 1f, When.PilotHigh), new Sequence("U u", 1.2f, When.Hurt)
                },
                Special = new SpecialMove
                {
                    Name = "PORTCULLIS", Hint = "UPPERCUT ITS BODY NOW", Advice = "Both arms up means its ribs are bare. Uppercut before they drop",
                    Kind = AttackKind.Jab, Both = true, Windup = 1.35f, Strike = 0.2f, Power = 2f, Cost = 28f, Right = Answer.HitBody, Worst = Answer.BlockHigh, Reach = 3.6f,
                    Every = 10f, EveryMax = 12f, Opens = Spot.Chin, OpenFor = 2.2f, Cue = Cue.Drone,
                    Tell = new Tell(0.2f, 0.95f, 0.1f, 0.2f, 0.95f, 0.1f) { Lean = 10f, Rise = 0.04f }
                },
                Quirk = new Quirk
                {
                    Name = "MINDS ITS FACE", Tell = "IT COVERS ITS FACE", Advice = "Plate off, two clean ones to its head make it bare its ribs",
                    On = Trigger.HeadOpened, Count = 2, Does = Effect.Open, Opens = Spot.BodyLeft, Seconds = 2.4f
                }
            },

            // An ambusher: waits, watches your hands, and hits the side you just opened.
            ["VESPER"] = new Moveset
            {
                Summary = "Waits, then hits the side you punched from",
                Habit = Habit.YourLastHand, Nettle = 0.5f, Punish = 0.5f, Range = 2.75f, Walk = 0.7f, Rhythm = new[] { 1.5f, 0.6f },
                Lean = -4f, Sway = 0.16f, SwayRate = 0.75f, Bob = 0.015f, BobRate = 1.2f, HandDrop = 0.12f,
                Sequences = new[]
                {
                    new Sequence("J", 1f), new Sequence("J h", 1f), new Sequence("H", 0.7f), new Sequence("B J", 0.8f),
                    new Sequence("U", 2f, When.PilotDucks), new Sequence("H U", 1.4f, When.Repeats), new Sequence("J- H+", 1f, When.Missed)
                },
                Special = new SpecialMove
                {
                    Name = "LIGHTS OUT", Hint = "DON'T PUNCH", Advice = "Lights out is bait. Keep your hands still until it reaches",
                    Kind = AttackKind.Upper, Windup = 1.6f, Strike = 0.12f, Power = 2.1f, Cost = 26f, Right = Answer.HoldStill,
                    Every = 9f, EveryMax = 11f, Opens = Spot.Chin, OpenFor = 1.8f, Cue = Cue.Drone,
                    Tell = new Tell(0.1f, -0.55f, 0.05f, 0.1f, -0.55f, 0.05f) { Lean = 3f, Dark = true }
                },
                Quirk = new Quirk { Name = "WATCHES YOUR HANDS", Advice = "It swings at the side you last punched from. Guard that hand" }
            },

            // The champion: a little of everything, and your own punches back.
            ["SOVEREIGN"] = new Moveset
            {
                Summary = "Everything, aimed where your guard isn't",
                Habit = Habit.YourLastPunch, LeadSide = 0.55f, Nettle = 0.35f, Punish = 0.45f, Rhythm = new[] { 1f, 0.6f, 1.4f }, Walk = 1f,
                Lean = -3f, Sway = 0.06f, SwayRate = 1.5f, Bob = 0.025f, BobRate = 2.8f,
                Sequences = new[]
                {
                    new Sequence("J", 0.6f), new Sequence("J h", 1f), new Sequence("J j H", 0.8f), new Sequence("B U", 0.7f), new Sequence("H! b", 0.5f),
                    new Sequence("B b", 1.6f, When.PilotHigh), new Sequence("J H", 1.4f, When.PilotLow), new Sequence("U", 2.4f, When.PilotDucks),
                    new Sequence("J j B U", 1.2f, When.Hurt)
                },
                Special = new SpecialMove
                {
                    Name = "ROYAL DECREE", Hint = "GUARD UP AT THE LAST MOMENT", Advice = "It breaks a guard that's waiting. Raise both hands late",
                    Kind = AttackKind.Jab, Both = true, Windup = 1.15f, Strike = 0.15f, Power = 2f, Cost = 28f, Right = Answer.BlockLate, Worst = Answer.Duck, Reach = 3.7f,
                    Every = 8.5f, EveryMax = 11f, Opens = Spot.Face, OpenFor = 1.8f, Cue = Cue.Shriek,
                    Tell = new Tell(-0.24f, 0.42f, -0.3f, -0.24f, 0.42f, -0.3f) { Lean = 9f, Rise = 0.05f, Shine = true }
                },
                Quirk = new Quirk { Name = "COPIES YOU", Advice = "It answers with the punch you just landed. Feed it jabs" }
            },
        };

        /// <summary>One fighter's own moveset; RIVET's for anyone else.</summary>
        public static Moveset For(string fighter) => fighter != null && all.TryGetValue(fighter, out Moveset m) ? m : all["RIVET"];

        /// <summary>How a robot fights: its fighter's moveset, with another's special or quirk in it if it was designed that way (RSB-T46).</summary>
        public static Moveset Of(RobotDef d)
        {
            Moveset m = For(d?.Style);
            if (d == null || (string.IsNullOrEmpty(d.SpecialStyle) && string.IsNullOrEmpty(d.QuirkStyle) && d.SpecialWait == 1f)) return m;
            Moveset mix = m.Copy();
            mix.Special = (string.IsNullOrEmpty(d.SpecialStyle) ? m : For(d.SpecialStyle)).Special.Copy();
            mix.Special.Every = Math.Max(5f, mix.Special.Every * d.SpecialWait);
            mix.Special.EveryMax = Math.Max(6.5f, mix.Special.EveryMax * d.SpecialWait);
            Moveset by = string.IsNullOrEmpty(d.QuirkStyle) ? m : For(d.QuirkStyle);
            if (by == m) return mix;
            // Some quirks are the way a fighter picks its punches, so that comes with them.
            mix.Quirk = by.Quirk;
            mix.Habit = by.Habit;
            if (mix.Habit == Habit.InOrder)
            {
                var order = new List<Sequence>();
                foreach (Sequence s in m.Sequences)
                    if (s.When == When.Always) order.Add(new Sequence(s.Blows, s.Blows[0].Kind == AttackKind.Body));
                mix.Sequences = order.ToArray();
                mix.Quirk = by.Quirk.Copy();
                mix.Quirk.Advice = order.Exists(s => s.Tap) ? "Same punches, same order. When its gloves knock together, block low"
                                                            : "It throws the same punches in the same order. Learn it";
            }
            else if (mix.Quirk.On == Trigger.HeadOpened && !d.Parts.Exists(p => p.Tag == "plate"))
            {
                mix.Quirk = by.Quirk.Copy();
                mix.Quirk.Advice = "Two clean ones to its head make it bare its ribs";
            }
            return mix;
        }
    }
}
