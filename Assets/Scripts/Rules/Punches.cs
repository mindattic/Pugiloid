namespace ScrapFighter
{
    /// <summary>What a punch is, whoever throws it (RSB-T42): its reach, its weight and its timing.</summary>
    public static class Punches
    {
        public const float Close = 2.4f, Long = 2.98f;

        /// <summary>How long a thrown fist is on its way: a punch is aimed where the other one stands when it sets off.</summary>
        public static float StrikeTime(AttackKind k) => k == AttackKind.Hook ? 0.17f : k == AttackKind.Upper ? 0.16f : 0.13f;

        /// <summary>How far a robot's punch reaches; past it, it falls short.</summary>
        public static float Reach(AttackKind k) => k == AttackKind.Jab ? 3.3f : k == AttackKind.Upper ? 2.88f : 2.95f;

        public static float Reach(int side, PunchType t) =>
            t == PunchType.Straight ? (side == 0 ? 3.3f : 3.15f) : t == PunchType.Hook ? 2.95f : 2.88f;

        /// <summary>A pilot's punch before the stance, the range and the combo have their say.</summary>
        public static float Damage(int side, PunchType t) =>
            t == PunchType.Straight ? (side == 0 ? 3.4f : 5f) : t == PunchType.Hook ? 4.8f : 4.6f;

        /// <summary>In close a straight is jammed, and the bent-arm punches bite.</summary>
        public static float RangeMul(float range, PunchType t) => range < Close ? (t == PunchType.Straight ? 0.75f : 1.15f) : 1f;

        /// <summary>How long the fist stays out, and how long it takes to come home, before SPEED.</summary>
        public const float Hold = 0.05f, Back = 0.16f;

        public static string NameOf(int side, PunchType t) =>
            t == PunchType.Straight ? (side == 0 ? "JAB" : "CROSS") : t == PunchType.Hook ? (side == 0 ? "LEFT HOOK" : "RIGHT HOOK") : "UPPERCUT";
    }
}
