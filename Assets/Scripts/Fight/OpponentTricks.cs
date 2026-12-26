using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// What makes an exchange more than copying a marker: the all-in gap beside the safe one (RSB-T67), and what the late fighters do
    /// about being followed (RSB-T69). Only for the robots the
    /// game drives; between two people the server's rules stand.
    /// </summary>
    public sealed partial class Opponent
    {
        /// <summary>The gym turns these on for its lesson about them.</summary>
        public bool TeachAllIn { get; set; }
        /// <summary>It throws nothing but hooks, for catching (RSB-T134).</summary>
        public bool TeachHooks { get; set; }

        Spot allIn;

        /// <summary>The all-in gap, while it's there, and how much of its time is left (1..0).</summary>
        public Spot AllInSpot => State == St.Opened && allIn != Spot.None && AllInLeft > 0f ? allIn : Spot.None;
        public float AllInLeft => openLen > 0f ? Mathf.Clamp01((openLeft / openLen - (1f - AllInFor)) / AllInFor) : 0f;
        /// <summary>The gap the last fitting punch went into, and whether that was an all-in.</summary>
        public Spot Found { get; private set; }
        public bool WentAllIn { get; private set; }

        bool Practice => Sparring || Dummy;

        /// <summary>How much is said about its gaps. The gym and a bout between two people always say it all.</summary>
        public PromptLevel Prompt => Driven || Practice ? PromptLevel.Keys : Prompts.For(Def);

        /// <summary>
        /// Every chain offers one at its second gap, and now and then again further on. Never at the last: the break is worth
        /// more there anyway.
        /// </summary>
        void OfferAllIn(int hand)
        {
            if (Practice && !TeachAllIn) return;
            if (Chain < 1 || Chain + 1 >= Def.Chain) return;
            if (Chain > 1 && !TeachAllIn && Random.value > AllInAgain) return;
            Spot s = Openings.AllIn(open, 1 - hand);
            if (PlateOn && Openings.IsHead(s)) return;
            allIn = s;
        }

        // ---------------------------------------------------------------- bait, breaking out, remembering (RSB-T69)

        // Fields, not constants, so a trial can try others (Trials, -tune).
        static float BaitFor = 0.6f, BreakTell = 0.46f, AllInWorth = Openings.AllInWorth, AllInFor = Openings.AllInFor, AllInAgain = 0.45f;
        float baitLeft;
        /// <summary>For the trials: baits put out and taken, times it swung out of a chain, all-ins landed and late.</summary>
        public string Tricks => baited + " baits " + tookBait + " taken, " + broke + " breaks, " + allIns + " all-ins " + lates + " late, " + wentOver + " over the arm " + wentUnder + " under " + hitArm + " into it, " + swept + " swept aside " + sweptBack + " answered";
        int baited, tookBait, broke, allIns, lates;
        bool breaking;                 // it's swinging out of a chain: that punch can't be countered, and stopping it keeps the chain
        int route, lastRoute = -1;     // the first two punches of this chain, and of the one before

        /// <summary>The gap isn't one yet: its hands hang halfway and shimmer. Hit it now and it hits back; wait and it opens.</summary>
        public bool Baiting => State == St.Opened && baitLeft > 0f;

        void MaybeBait()
        {
            if (Practice || Random.value >= Def.Baits) return;
            baitLeft = BaitFor;
            baited++;
            AudioHub.I.Play(Sfx.Chirp, 0.9f, 1.6f);
        }

        /// <summary>True while the bait is out, and the gap's own time hasn't started.</summary>
        bool TickBait(float dt)
        {
            if (baitLeft <= 0f) return false;
            baitLeft -= dt;
            if (baitLeft <= 0f) AudioHub.I.Play(Sfx.Clink, 0.8f, 0.8f);
            return true;
        }

        PunchResult TookBait()
        {
            baitLeft = 0f;
            tookBait++;
            Hud.Popup("BAIT! WAIT FOR ITS HANDS TO DROP");
            Flash(Anchor.Fist0, 1f);
            Flash(Anchor.Fist1, 1f);
            StartAttack(CounterAttack(), 0.36f, 0);
            return PunchResult.Blocked;
        }

        /// <summary>
        /// After a punch of the chain: whether it swings out of it instead of leaving the next gap. One that remembers always does
        /// when a chain starts with the same two punches as the last.
        /// </summary>
        bool BreaksOut(int side, PunchType type)
        {
            if (Practice) return false;
            int code = Combos.Code(side, type) + 1;
            route = Chain == 1 ? code : Chain == 2 ? route * 8 + code : route;
            bool known = false;
            if (Chain == 2)
            {
                known = Def.Remembers && route == lastRoute;
                lastRoute = route;
            }
            if (Chain < 2 || (!known && Random.value >= Def.Breaks)) return false;
            AttackKind kind = Random.value < 0.5f ? AttackKind.Hook : AttackKind.Jab;
            StartAttack(Make(kind, 1 - side, 1f), Mathf.Max(BreakTell, Def.Windup), 0);
            breaking = true;
            broke++;
            Hud.Popup(known ? "IT KNOWS THAT ONE" : "IT SWINGS BACK");
            return true;
        }

        /// <summary>A punch of its own was stopped, which leaves a gap: a new chain, or the one it tried to break out of.</summary>
        void LeaveGap(Spot s, float seconds)
        {
            bool still = breaking;
            breaking = false;
            OpenUp(s, seconds, !still);
            if (still) Hud.Popup("STILL OPEN");
            else MaybeBait();
        }

        // ---------------------------------------------------------------- the arm that's still out (RSB-T105)

        Spot beside;
        int armOut = -1, wentOver, wentUnder, hitArm;

        /// <summary>The other way in past the arm that threw, while it's there.</summary>
        public Spot BesideSpot => State == St.Opened && !Baiting ? beside : Spot.None;

        float jarred;

        /// <summary>A block jars it: for about a second everything it does comes a little slower, the more so the firmer the block (RSB-T106).</summary>
        void Jar(float block) => jarred = Mathf.Max(jarred, Mathf.Lerp(0.6f, 1.2f, block));
        const float JarredPace = 0.8f;

        /// <summary>Its punch was blocked, and the arm is still out there with it.</summary>
        void LeaveArm(float seconds)
        {
            int side = Current.Side;
            Spot s = Openings.After(Current.Kind, side, true), other = Openings.Beside(s, side);
            // Under a plate only the ribs are any good.
            if (PlateOn) { s = Openings.IsHead(s) ? other : s; other = Spot.None; }
            LeaveGap(s, seconds);
            beside = other;
            armOut = side;
        }

        // ---------------------------------------------------------------- knocked aside (RSB-T120)

        /// <summary>
        /// It has swept a straight aside. That fist is out of place and has to come home before it can do anything, but the arm that swept it
        /// is off its own guard: for a moment the other hand's straight goes right in, and nothing else does.
        /// </summary>
        public int OnlyHand { get; private set; } = -1;
        const float SweepShare = 0.35f, SweepFor = 0.75f, SweepRest = 3.5f;
        float sweepRest;
        int swept, sweptBack;

        bool Sweeps(int side, PunchType type)
        {
            if (type != PunchType.Straight || Dummy || PlateOn || sweepRest > 0f || Random.value >= SweepShare) return false;
            sweepRest = SweepRest;
            swept++;
            OpenUp(Spot.Face, SweepFor, true);
            OnlyHand = 1 - side;
            Flash(Anchor.Fist0 + side, 1f);
            Hud.Popup("KNOCKED ASIDE");
            return true;
        }

        PunchResult ArmInTheWay(int side)
        {
            hitArm++;
            Hud.Popup(Openings.InTheWay);
            Flash(Anchor.Fist0 + side, 1.4f);
            Flash(Anchor.Fore0 + side, 1.4f);
            openLeft -= Openings.WrongPunch * openLen;
            return PunchResult.Blocked;
        }

        /// <summary>Went for the all-in after it had closed: it has seen it coming, and it's already swinging.</summary>
        PunchResult TooLate()
        {
            lates++;
            Hud.Popup("TOO LATE");
            Flash(Anchor.Fist0, 0.8f);
            Flash(Anchor.Fist1, 0.8f);
            Charge.Gain(Charge.Blocked);
            StartAttack(CounterAttack(), 0.36f, 0);
            return PunchResult.Blocked;
        }
    }
}
