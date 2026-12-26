using System;
using System.Collections.Generic;

namespace ScrapJockey
{
    /// <summary>What a pilot is holding down, as one number on the wire.</summary>
    [Flags]
    public enum Held
    {
        None = 0, High0 = 1, Low0 = 2, High1 = 4, Low1 = 8, LeanLeft = 16, LeanRight = 32, Duck = 64, Tall = 128,
        LeadFoot = 256, RearFoot = 512, All = 1023
    }

    /// <summary>One message from a pilot: everything held from now on, and at most one punch pressed.</summary>
    public struct FighterInput
    {
        public const int NoPunch = -1;
        public Held Held;
        public float X, Y;             // footwork: side step, and in (+) or out (-)
        public int Punch;              // Combos.Code(side, type), or NoPunch
        public float Ease0, Ease1;     // how much of each block is held back: 0 is all the way in (RSB-T106)
        public static FighterInput Nothing => new FighterInput { Punch = NoPunch };
    }

    /// <summary>
    /// One robot in an online bout (RSB-T42): what PlayerRig is without a camera, the same for both corners. It has its own
    /// clock. A fighter's clock runs a little behind the server's, by as long as its messages take to arrive, so every
    /// step is taken with what its pilot was really doing at that moment and nothing ever has to be wound back.
    /// </summary>
    public sealed class Fighter
    {
        public const int Rate = 60;                      // steps a second
        const float Dt = 1f / Rate;
        /// <summary>The share of its health a Scrapper shakes off each second of boxing (RSB-T103): over eight minutes from nothing to whole.</summary>
        public const float Mend = 0.002f;
        public const float MaxHp = 100f, StepSpeed = 1.6f;
        const float QueueTime = 0.5f;
        /// <summary>How soon after one punch arrives the next can be drawn back.</summary>
        const int Follow = 3;
        const int InputsKept = 64;

        public static int Ticks(float seconds) => (int)Math.Round(seconds * Rate);

        public readonly int Seat;
        public readonly RobotPlan Robot;
        public readonly RobotStats Stats;
        public readonly Feet Feet = new Feet();
        public readonly Charge Charge = new Charge();
        public readonly Stance Stance = new Stance();
        public readonly Sway Sway = new Sway();
        public readonly ComboRun Run = new ComboRun();

        /// <summary>The tick this fighter has got to, on the server's clock.</summary>
        public int Now;
        /// <summary>In ticks: how long its messages take, how much more to wait for a late one, and how far behind the server it sees.</summary>
        public int Delay, Jitter, View;
        public int Lag => Delay + Jitter;
        /// <summary>The most delay it's allowed for: less, once it has answered punches sooner than that delay leaves time to.</summary>
        public int Trusted = Rate;
        const int Quickest = 15, Proofs = 8;             // nobody sees a punch and picks the right answer much inside a quarter of a second
        readonly List<int> answers = new List<int>();
        /// <summary>When the message that last changed its guard, lean or crouch came in.</summary>
        public int AnsweredAt { get; private set; }

        public float Hp = MaxHp, Rush;
        public float X, Z;
        public bool High0, Low0, High1, Low1;
        readonly float[] deep = new float[2];
        readonly int[] guardSince = new int[2], busyUntil = new int[2];
        public bool Rushing;
        public bool Down;
        /// <summary>It can act from this tick on; never, between rounds and during a count.</summary>
        public int LiveFrom = int.MaxValue;

        // Where it's open, and until when on the other fighter's clock.
        public Spot Open, Beside;      // Beside: the other way in after a block, past the arm that threw (RSB-T105)
        public int OpenUntil, OpenLength, Chain, Chins;
        public int StunUntil, StaggerUntil, SteadyUntil, ColdUntil;

        // The tally.
        public int Thrown, Landed, Blocks, Evades, BestCombo, Knockdowns;
        public float Points;

        const Held Defending = Held.High0 | Held.Low0 | Held.High1 | Held.Low1 | Held.LeanLeft | Held.LeanRight | Held.Duck;
        FighterInput held = FighterInput.Nothing;
        bool leanLeft, leanRight;
        int queued = FighterInput.NoPunch, queueUntil, nextPunchAt;
        readonly List<(int At, int Arrived, FighterInput What)> inbox = new List<(int, int, FighterInput)>();

        public Fighter(int seat, RobotPlan robot)
        {
            Seat = seat;
            Robot = robot;
            Stats = PartStats.Of(robot);
            Charge.Fit(Stats.Charge);
            Charge.Reset();
            Feet.Forgiveness = Stats.Balance;
            Feet.Quickness = Stats.Speed;
        }

        public bool Live => Now >= LiveFrom && !Down;
        /// <summary>Open or broken: it can only take what comes.</summary>
        public bool Helpless => Open != Spot.None || Now < StaggerUntil;
        public bool CanAct => Live && !Helpless && Now >= StunUntil && !Rushing;
        public bool RushReady => Rush >= 1f;
        public bool HighUp(int side) => side == 0 ? High0 : High1;

        /// <summary>A guard put up only just in time (Defence.PerfectWindow).</summary>
        /// <summary>How deep that hand's block is, 0..1.</summary>
        public float Depth(int side) => 1f - Num.Clamp(side == 0 ? held.Ease0 : held.Ease1, 0f, 1f);
        public bool FreshGuard(int side) => (Now - guardSince[side]) * Dt < Defence.PerfectWindow;

        public Posture Posture => Helpless ? new Posture { OffBalance = Feet.OffBalance } : new Posture
        {
            High0 = High0, High1 = High1, Low0 = Low0, Low1 = Low1,
            Slipped = Sway.Evading, Ducked = Sway.Ducking, Rolling = Sway.Rolling, OffBalance = Feet.OffBalance,
            Home0 = Now >= busyUntil[0] && Now >= StunUntil, Home1 = Now >= busyUntil[1] && Now >= StunUntil
        };

        public void Place(float x, float z)
        {
            X = x;
            Z = z;
            Feet.Reset();
            Stance.Reset();
            Sway.Reset();
            StopEverything();
        }

        /// <summary>At the bell and after a count: nothing left over from before.</summary>
        public void StopEverything()
        {
            Open = Beside = Spot.None;
            Chain = Chins = 0;
            StunUntil = StaggerUntil = SteadyUntil = ColdUntil = 0;
            busyUntil[0] = busyUntil[1] = nextPunchAt = 0;
            queued = FighterInput.NoPunch;
            High0 = High1 = Low0 = Low1 = false;
            Rushing = false;
            Run.End();
            Sway.LetGo();
        }

        /// <summary>Takes a message in, to be used when this fighter's clock gets to it. at is already held to what's believable.</summary>
        public void Hear(int at, int arrived, FighterInput what)
        {
            if (inbox.Count >= InputsKept) return;
            // In the order they were sent, whatever their stamps say.
            if (inbox.Count > 0) at = Math.Max(at, inbox[inbox.Count - 1].At);
            inbox.Add((at, arrived, what));
        }

        /// <summary>
        /// It stopped a punch thrown at that tick. A line that says it's slower than it is buys time to answer in, and this is
        /// what gives it away: again and again the answer is here before a line that slow could have brought it.
        /// </summary>
        public void Stopped(int thrown)
        {
            int took = AnsweredAt - thrown - 2 * Delay;
            if (took <= 0) return;                       // a guess, or it was covered already
            answers.Add(took);
            if (answers.Count < Proofs) return;
            answers.Sort();
            int usual = answers[Proofs / 2];
            answers.Clear();
            if (usual < Quickest) Trusted = Num.Max(0, Num.Min(Trusted, Delay) - (Quickest - usual + 1) / 2);
        }

        /// <summary>One tick of this fighter's own clock. The answer is a punch that sets off now, or NoPunch.</summary>
        public int Step(Fighter other)
        {
            Now++;
            Read();
            bool live = Live, helpless = Helpless;
            Held h = live && !helpless ? held.Held : Held.None;
            float mx = live && !helpless ? held.X : 0f, my = live && !helpless ? held.Y : 0f;

            Charge.Tick(Dt, High0 || High1 || Low0 || Low1);
            Stance.Tick(Dt);
            bool stepping = Walk(other, mx, my);
            Swayed did = Sway.Tick(new SwayInput
            {
                LeanLeft = leanLeft && h != Held.None, LeanRight = leanRight && h != Held.None,
                LeanLeftHeld = (h & Held.LeanLeft) != 0, LeanRightHeld = (h & Held.LeanRight) != 0,
                Crouch = (h & Held.Duck) != 0 ? 1f : 0f, Tall = (h & Held.Tall) != 0 ? 1f : 0f,
                Push = ((h & Held.RearFoot) != 0 ? 1f : 0f) - ((h & Held.LeadFoot) != 0 ? 1f : 0f), Stepping = stepping
            }, Rushing, Stance, Feet, Dt);
            leanLeft = leanRight = false;
            if ((did & Swayed.WentUnder) != 0) Run.WentUnder();
            Feet.Tick(Dt, stepping);
            Run.Tick(Dt);

            bool can = CanAct;
            for (int s = 0; s < 2; s++)
            {
                // A punch waiting for this hand takes it out of its block first.
                bool leaving = queued != FighterInput.NoPunch && Now < queueUntil && queued / 3 == s;
                bool free = can && !leaving && Now >= busyUntil[s], was = s == 0 ? High0 || Low0 : High1 || Low1;
                bool high = free && (h & (s == 0 ? Held.High0 : Held.High1)) != 0;
                bool low = free && !high && (h & (s == 0 ? Held.Low0 : Held.Low1)) != 0;
                if (s == 0) { High0 = high; Low0 = low; } else { High1 = high; Low1 = low; }
                if ((high || low) && !was) guardSince[s] = Now;
                deep[s] = Defence.Deeper(deep[s], high || low ? Depth(s) : 0f, Dt * Stats.Speed);
            }

            if (Now >= queueUntil) queued = FighterInput.NoPunch;
            if (!can || queued == FighterInput.NoPunch || Now < nextPunchAt || Now < busyUntil[queued / 3] || deep[queued / 3] > Defence.Out || !Feet.Planted) return FighterInput.NoPunch;
            int code = queued;
            queued = FighterInput.NoPunch;
            return code;
        }

        void Read()
        {
            int n = 0;
            for (; n < inbox.Count && inbox[n].At <= Now; n++)
            {
                FighterInput i = inbox[n].What;
                leanLeft |= (i.Held & Held.LeanLeft) != 0 && (held.Held & Held.LeanLeft) == 0;
                leanRight |= (i.Held & Held.LeanRight) != 0 && (held.Held & Held.LeanRight) == 0;
                if (((i.Held ^ held.Held) & Defending) != 0) AnsweredAt = inbox[n].Arrived;
                held = i;
                if (i.Punch == FighterInput.NoPunch || !Live || Helpless || Rushing || Now < StunUntil) continue;
                // Hammering over a punch that's still waiting outruns the feet.
                if (queued != FighterInput.NoPunch && Now < queueUntil) Feet.Shake(0.12f);
                queued = i.Punch;
                queueUntil = Now + Ticks(QueueTime);
            }
            inbox.RemoveRange(0, n);
        }

        bool Walk(Fighter other, float mx, float my)
        {
            float size = Num.Sqrt(mx * mx + my * my);
            if (size < 0.05f || Rushing) return false;
            if (size > 1f) { mx /= size; my /= size; }
            float fx = other.X - X, fz = other.Z - Z, far = Num.Max(1e-3f, Num.Sqrt(fx * fx + fz * fz));
            fx /= far;
            fz /= far;
            float speed = StepSpeed * Stats.Speed * (Feet.OffBalance ? 0.6f : 1f) * (Sway.Ducking ? 0.5f : 1f) * Dt;
            float x = Num.Clamp(X + (fz * mx + fx * my) * speed, -Bout.Ring, Bout.Ring);
            float z = Num.Clamp(Z + (-fx * mx + fz * my) * speed, -Bout.Ring, Bout.Ring);
            // Whoever is stepping is the one who's stopped by the other's body.
            float now = Bout.Apart(x, z, other.X, other.Z);
            if (now >= Bout.Nearest || now >= Bout.Apart(X, Z, other.X, other.Z)) { X = x; Z = z; }
            Stance.Step(my, Dt);
            return true;
        }

        /// <summary>That hand is out until its fist is home, and no other punch starts before this one has arrived.</summary>
        public void Commit(int side, int lands)
        {
            busyUntil[side] = lands + Ticks((Punches.Hold + Punches.Back) / Stats.Speed);
            nextPunchAt = lands + Follow;
        }

        public void CommitRush(int lands)
        {
            Rushing = true;
            busyUntil[0] = busyUntil[1] = nextPunchAt = lands + Follow;
        }

        /// <summary>Its wind-up has been knocked away: both hands are its own again.</summary>
        public void Uncommit()
        {
            busyUntil[0] = busyUntil[1] = Now;
            nextPunchAt = Now + Follow;
            Rushing = false;
        }

        public void Unqueue() => queued = FighterInput.NoPunch;

        public bool AddRush(float amount)
        {
            bool was = RushReady;
            Rush = Num.Min(1f, Rush + amount);
            return !was && RushReady;
        }

        public void OpenUp(Spot s, float seconds, int seenFrom, bool fresh, Spot beside = Spot.None)
        {
            if (fresh) Chain = Chins = 0;
            Open = s;
            Beside = beside;
            OpenLength = Ticks(seconds);
            OpenUntil = seenFrom + OpenLength;
            High0 = High1 = Low0 = Low1 = false;
            Unqueue();
        }

        public void TakeHit(float damage, bool body, bool rush)
        {
            Hp = Num.Max(0f, Hp - damage);
            Charge.Drain(body ? Charge.BodyBlow : Charge.HeadBlow);
            Run.End();
            // One blow of a flurry doesn't rock it, or the first would land the other nine.
            if (rush) { Feet.Shake(0.05f); return; }
            Feet.Shake(0.5f);
            Stance.Rocked();
            Unqueue();
            StunUntil = Now + Ticks(Defence.Rocked);
        }
    }
}
