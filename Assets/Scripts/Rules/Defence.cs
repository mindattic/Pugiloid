namespace ScrapJockey
{
    /// <summary>What a fighter is doing about it at the moment a punch arrives.</summary>
    public struct Posture
    {
        public bool High0, High1, Low0, Low1;      // 0 = the hand on the left of its own view
        public bool Slipped, Ducked, Rolling, OffBalance;
        public bool Home0, Home1;                  // that fist is in its ready position by the face, not out on a punch (RSB-T122)

        public bool High(int side) => side == 0 ? High0 : High1;
        public bool Home(int side) => side == 0 ? Home0 : Home1;
        public bool Low(int side) => side == 0 ? Low0 : Low1;
    }

    /// <summary>What stops which punch (RSB-T2), the same whoever is being punched at (RSB-T42).</summary>
    public static class Defence
    {
        /// <summary>A guard raised this late caught the punch on purpose: no chip, and a longer opening.</summary>
        public const float PerfectWindow = 0.24f;
        /// <summary>How much of a punch comes through a block that isn't perfect.</summary>
        public const float ChipThrough = 0.12f;
        /// <summary>
        /// A block is as strong as it's deep (RSB-T106): 1 is a trigger pressed all the way. A hand takes that much longer to come out of a
        /// deep one, so covering up costs the answer. Each hand is on its own.
        /// </summary>
        public static float Through(float depth, bool perfect) => perfect ? Num.Max(0f, 0.3f - depth) : Num.Lerp(0.55f, ChipThrough, depth);
        public const float GoIn = 0.1f, ComeOut = 0.26f;

        /// <summary>How deep a hand has got into its block, a moment later.</summary>
        public static float Deeper(float now, float want, float dt) => now < want ? Num.Min(want, now + dt / GoIn) : Num.Max(want, now - dt / ComeOut);
        /// <summary>Near enough out of its block to throw.</summary>
        public const float Out = 0.02f;

        /// <summary>What a dodge and a block put on the Rush meter.</summary>
        public const float RushEvade = 0.22f, RushPerfect = 0.2f, RushBlock = 0.14f;
        /// <summary>How long a hit rocks whoever takes it.</summary>
        public const float Rocked = 0.35f;

        /// <summary>
        /// The passive block (RSB-T122): a fist in its ready position is in front of the face and takes some of what comes at it, for nothing.
        /// One that's out on a punch or down over the ribs isn't there. The active block is the trigger, and has to be pressed in time.
        /// </summary>
        static float Passive(Posture p, int side) => p.Home(side) && !p.Low(side) ? 0.8f : 1.12f;

        /// <param name="side">The side of the defender's own view the fist comes from.</param>
        /// <param name="off">How far the defender has moved from where the punch was aimed.</param>
        /// <param name="mult">How much harder it lands, if it does.</param>
        /// <param name="how">What to call an evasion.</param>
        public static DefenseResult Judge(AttackKind kind, int side, Posture p, float range, float reach, float off, out float mult, out string how)
        {
            mult = p.OffBalance ? 1.25f : 1f;
            how = "EVADE";
            if (range > reach) { how = "OUT OF REACH"; return DefenseResult.Evaded; }
            if (off > (kind == AttackKind.Hook ? 0.75f : 0.42f)) { how = "STEPPED OFF"; return DefenseResult.Evaded; }
            switch (kind)
            {
                case AttackKind.Jab:
                    if (p.Slipped || p.Ducked) return DefenseResult.Evaded;
                    if (p.High(side)) return DefenseResult.Blocked;
                    mult *= Passive(p, side);
                    break;
                case AttackKind.Hook:
                    if (p.Ducked)
                    {
                        if (p.Rolling) how = "ROLLED UNDER";
                        return DefenseResult.Evaded;
                    }
                    if (p.High(side)) return DefenseResult.Blocked;
                    mult *= Passive(p, side);
                    if (p.Slipped) mult *= 1.2f;   // a hook follows a slip
                    break;
                case AttackKind.Upper:
                    if (p.Slipped) return DefenseResult.Evaded;
                    if (p.Ducked) mult *= 1.5f;
                    else if (p.High0 && p.High1) return DefenseResult.Blocked;
                    else if (p.High0 || p.High1) mult *= 0.5f;
                    break;
                case AttackKind.Body:
                    if (p.Slipped) return DefenseResult.Evaded;
                    if (p.Low(side)) return DefenseResult.Blocked;
                    break;
            }
            return DefenseResult.Hit;
        }
    }
}
