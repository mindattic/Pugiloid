namespace ScrapFighter
{
    /// <summary>
    /// A fighter's battery (RSB-T39). Every punch spends it; standing off, defending and landing in an opening win it
    /// back, and a body blow or a punch that's blocked or slipped costs its owner more. Run it flat and punches still go
    /// out, but with nothing behind them. The pilot and every robot carry the same battery under the same rules.
    /// </summary>
    public sealed class Charge
    {
        public const float Max = 100f, LowAt = 25f;
        const float Rest = 0.55f, Recharge = 20f, Guarding = 11f, Busy = 3f;     // a second

        public float Level { get; private set; } = Max;
        /// <summary>How much this battery holds: Max, unless its robot's parts say otherwise (RSB-T34).</summary>
        public float Top { get; private set; } = Max;
        public float Fraction => Level / Top;
        public bool Low => Level < LowAt;
        float idle, thrift = 1f;           // thrift: how fast it fills, and how far a punch's cost goes

        public static float CostOf(AttackKind k) => k == AttackKind.Jab ? 8f : k == AttackKind.Upper ? 14f : k == AttackKind.Hook ? 13f : 12f;

        public static float CostOf(int side, PunchType t) =>
            t == PunchType.Straight ? (side == 0 ? 8f : 12f) : t == PunchType.Hook ? 13f : 14f;

        /// <summary>Fits a robot's battery, 1 = a stock one. All of the difference is in its size, half in filling it and half in what a punch costs.</summary>
        public void Fit(float charge)
        {
            Top = Max * charge;
            thrift = 0.5f + 0.5f * charge;
            Level = Num.Min(Level, Top);
        }

        public void Reset()
        {
            Level = Top;
            idle = Rest;
        }

        /// <summary>
        /// Pays for a punch. Thrown off balance it costs up to 60% more. The answer is how much is behind it: 1, or less
        /// when the battery can't cover it.
        /// </summary>
        public float Spend(float cost, float balance = 1f)
        {
            cost *= (1.6f - 0.6f * Num.Clamp01(balance)) / thrift;
            float behind = Level >= cost ? 1f : Num.Lerp(0.35f, 1f, Level / cost);
            Level = Num.Max(0f, Level - cost);
            idle = 0f;
            return behind;
        }

        /// <summary>A battery somebody else is keeping, for a screen to show (RSB-T56).</summary>
        public void Show(float fraction) => Level = Top * Num.Clamp01(fraction);

        public void Gain(float amount) => Level = Num.Min(Top, Level + amount);
        public void Drain(float amount) => Level = Num.Max(0f, Level - amount);

        public void Tick(float dt, bool guarding)
        {
            idle += dt;
            Gain(dt * thrift * (idle < Rest ? Busy : guarding ? Guarding : Recharge));
        }

        // What each side of an exchange is worth.
        public const float Evaded = 14f, Blocked = 8f, Perfect = 16f, Opening = 11f;    // to the one who did it
        public const float Foiled = 10f, BodyBlow = 7f, HeadBlow = 3f;                   // from the one it was done to
    }
}
