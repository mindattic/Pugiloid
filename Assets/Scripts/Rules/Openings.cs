namespace ScrapJockey
{
    /// <summary>Where a robot has left itself open. Left and right are the pilot's: the hand that reaches it.</summary>
    public enum Spot { None, Face, Chin, HeadLeft, HeadRight, BodyLeft, BodyRight }

    /// <summary>
    /// The dance (RSB-T27). A robot on guard gives away next to nothing; its own punches are what open it. Block one or
    /// make it miss and the arm that threw it leaves a gap, and which gap depends on the punch and on how it was dealt
    /// with. The one punch that fits lands hard and moves the robot, and the way it moves opens the next gap: a cross to
    /// the face lifts the chin, a body shot folds it on to an uppercut. Follow it and a single block becomes a whole
    /// exchange; throw the wrong hand, or wait, and it covers up.
    /// </summary>
    public static class Openings
    {
        /// <summary>How long a gap stays open at first, and how much quicker each one after it closes.</summary>
        public const float Hurry = 0.93f, PerfectBonus = 1.3f, WrongPunch = 0.45f;

        /// <summary>What a punch into a guardless robot is worth when it isn't an opening, and what ends a full chain.</summary>
        public const float Chip = 0.35f, Finish = 1.6f;

        /// <summary>
        /// Going all in (RSB-T67). Beside some gaps there's a second one: a hit there is worth as much as most of what's left of the
        /// chain, but it ends the chain, it's only there for the first part of the gap's time, and a punch that comes after that is
        /// met with one.
        /// </summary>
        public const float AllInWorth = 5.2f, AllInFor = 0.55f;

        /// <summary>The all-in gap beside that one, for the hand that didn't throw the last punch. Never one the same punch fits.</summary>
        public static Spot AllIn(Spot safe, int hand)
        {
            switch (safe)
            {
                case Spot.Face:
                case Spot.Chin: return Head(hand);
                case Spot.HeadLeft: return Spot.BodyRight;
                case Spot.HeadRight: return Spot.BodyLeft;
                case Spot.BodyLeft:
                case Spot.BodyRight: return Spot.Face;
                default: return Spot.None;
            }
        }

        static Spot Head(int side) => side == 0 ? Spot.HeadLeft : Spot.HeadRight;
        static Spot Body(int side) => side == 0 ? Spot.BodyLeft : Spot.BodyRight;
        public static bool IsHead(Spot s) => s == Spot.Face || s == Spot.Chin || s == Spot.HeadLeft || s == Spot.HeadRight;

        /// <summary>The gap an attack leaves. side is the side of the screen its fist came from.</summary>
        public static Spot After(AttackKind kind, int side, bool blocked)
        {
            switch (kind)
            {
                case AttackKind.Jab: return blocked ? Spot.Face : Head(side);           // caught: answer down the middle; slipped: over its arm
                case AttackKind.Hook: return blocked ? Body(side) : Head(1 - side);      // the elbow's up; or it has swung itself round
                case AttackKind.Upper: return blocked ? Body(side) : Spot.Chin;          // the arm went up, and bares the ribs under it
                default: return Spot.Face;                                               // a body blow leaves its hand at its hip
            }
        }

        /// <summary>
        /// The other way in after a block (RSB-T105). The arm that threw is still out there: a straight goes over it to the face, the cross
        /// from the other shoulder best of all, and an uppercut goes under it to the ribs on that side. The hook on that side can't: the arm's in the way.
        /// </summary>
        public static Spot Beside(Spot first, int side) => first == Spot.Face ? Body(side) : Spot.Face;

        /// <summary>Which side's arm is out, from a pair of gaps like that; -1 when there's no pair.</summary>
        public static int ArmOut(Spot first, Spot beside)
        {
            if (beside == Spot.None) return -1;
            return first == Spot.BodyLeft || beside == Spot.BodyLeft ? 0 : 1;
        }

        public const string InTheWay = "ITS ARM IS IN THE WAY";

        /// <summary>The gap the last punch opened. again counts how many times running the chin has been found.</summary>
        public static Spot Next(Spot hit, int side, int again)
        {
            switch (hit)
            {
                case Spot.Face: return Spot.Chin;                                         // the head goes back
                case Spot.Chin: return again < 2 ? Spot.Chin : Body(1 - side);            // still up there: once more
                case Spot.HeadLeft: return Spot.BodyRight;                                // it covers its head from one side,
                case Spot.HeadRight: return Spot.BodyLeft;                                // and bares the other
                default: return Spot.Chin;                                                // it folds over the punch
            }
        }

        public static bool Fits(Spot s, int side, PunchType t)
        {
            switch (s)
            {
                case Spot.Face: return t == PunchType.Straight;
                case Spot.Chin: return t == PunchType.Upper;
                case Spot.HeadLeft: return t == PunchType.Hook && side == 0;
                case Spot.HeadRight: return t == PunchType.Hook && side == 1;
                case Spot.BodyLeft: return t == PunchType.Upper && side == 0;
                case Spot.BodyRight: return t == PunchType.Upper && side == 1;
                default: return false;
            }
        }

        /// <summary>The chin is worth the most, so it's worth going back to.</summary>
        public static float Worth(Spot s) => s == Spot.Chin ? 2.3f : s == Spot.Face ? 1.5f : IsHead(s) ? 1.75f : 1.65f;

        public static string NameOf(Spot s)
        {
            switch (s)
            {
                case Spot.Face: return "FACE";
                case Spot.Chin: return "CHIN";
                case Spot.HeadLeft:
                case Spot.HeadRight: return "TEMPLE";
                default: return "RIBS";
            }
        }
    }
}
