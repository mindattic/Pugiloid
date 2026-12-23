using System.Collections.Generic;

namespace ServoBout
{
    /// <summary>What one of the pilot's punches came to, for whoever is keeping score of them (the gym).</summary>
    public struct PunchReport
    {
        public int Side;
        public PunchType Type;
        public PunchResult Result;
        public float Balance;
        public string Combination;      // the named combination it finished, or null
        public bool Landed => Result == PunchResult.Hit || Result == PunchResult.Counter || Result == PunchResult.Opening;
    }

    public sealed class Combination
    {
        public readonly string Name;
        public readonly float Bonus;
        public readonly int[] Punches;

        public Combination(string name, float bonus, params int[] punches)
        {
            Name = name;
            Bonus = bonus;
            Punches = punches;
        }
    }

    /// <summary>
    /// The named combinations (RSB-T18). Each one cycles the hands, so it's thrown on good balance by design. Landing
    /// every punch of one adds its bonus to the last punch, and the longer ones rock the robot.
    /// </summary>
    public static class Combos
    {
        public static int Code(int side, PunchType t) => side * 3 + (int)t;

        const int Jab = 0, LeftHook = 1, LeftUpper = 2, Cross = 3, RightHook = 4, RightUpper = 5;

        // Longest first: the first match is the one that counts.
        public static readonly Combination[] All =
        {
            new Combination("ONE-TWO-THREE-TWO", 0.4f, Jab, Cross, LeftHook, Cross),
            new Combination("FOUR CORNERS", 0.4f, LeftHook, RightHook, LeftUpper, RightUpper),
            new Combination("ONE-TWO-THREE", 0.25f, Jab, Cross, LeftHook),
            new Combination("DOUBLE JAB, CROSS", 0.25f, Jab, Jab, Cross),
            new Combination("JAB, DIG, HOOK", 0.25f, Jab, RightUpper, LeftHook),
            new Combination("DIG, HOOK, CROSS", 0.25f, RightUpper, LeftHook, Cross),
            new Combination("TWO-THREE-TWO", 0.25f, Cross, LeftHook, Cross),
            new Combination("ONE-TWO", 0.1f, Jab, Cross),
            new Combination("DIG AND HOOK", 0.1f, RightUpper, LeftHook),
            new Combination("DIG AND HOOK", 0.1f, LeftUpper, RightHook),
        };

        /// <summary>The combination that <paramref name="last"/> would finish after the punches already landed.</summary>
        public static Combination Finishing(List<int> landed, int last)
        {
            foreach (Combination c in All)
            {
                int n = c.Punches.Length;
                if (landed.Count < n - 1 || c.Punches[n - 1] != last) continue;
                bool match = true;
                for (int i = 0; i < n - 1 && match; i++)
                    match = landed[landed.Count - (n - 1) + i] == c.Punches[i];
                if (match) return c;
            }
            return null;
        }
    }
}
