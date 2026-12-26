using System.Collections.Generic;

namespace ScrapJockey
{
    /// <summary>What one of the pilot's punches came to, for whoever is keeping score of them (the gym).</summary>
    public struct PunchReport
    {
        public int Side;
        public PunchType Type;
        public PunchResult Result;
        public float Balance;
        public bool Caught;             // the answer to a hook caught on the phone
        public string Combination;      // the named combination it finished, or null
        public bool Landed => Result == PunchResult.Hit || Result == PunchResult.Counter || Result == PunchResult.Opening;
    }

    /// <summary>
    /// A run of landed punches (RSB-T18), each within reach of the last: what it adds to the next one, and what it could
    /// be on the way to spelling.
    /// </summary>
    public sealed class ComboRun
    {
        const float Window = 1.1f, Step = 0.08f;
        const int Cap = 6;
        readonly List<int> landed = new List<int>();
        float left;

        /// <summary>Punches landed in a row.</summary>
        public int Count { get; private set; }
        /// <summary>What the run adds to the next punch on that balance (0.32 = +32%).</summary>
        public float Bonus(float balance) => BonusFor(Count, balance);
        public static float BonusFor(int count, float balance) => Step * Num.Min(count, Cap) * balance;
        public Combination Finishing(int code) => Combos.Finishing(landed, code);

        public void End()
        {
            Count = 0;
            left = 0f;
            landed.Clear();
        }

        public void Tick(float dt)
        {
            if (left <= 0f) return;
            left -= dt;
            if (left <= 0f) End();
        }

        /// <summary>Another punch is on its way: the run waits for it.</summary>
        public void Hold()
        {
            if (Count > 0) left = Window;
        }

        public void Landed(int code)
        {
            Count++;
            left = Window;
            landed.Add(code);
        }

        /// <summary>Ducked or rolled under: a step of the combination, once between punches, and it holds the run open.</summary>
        public void WentUnder()
        {
            if (landed.Count == 0 || landed[landed.Count - 1] == Combos.Under) return;
            landed.Add(Combos.Under);
            Hold();
        }
    }

    /// <summary>
    /// What a jockey's combinations are worth to the crowd (RSB-T129): a multiplier that starts at 1.00, goes up with every named
    /// combination landed, and is worked into the purse. The longer the combination the more it adds, and less each time it's seen again,
    /// so a jockey who knows several earns more than one who knows one.
    /// </summary>
    public sealed class ComboPay
    {
        const float Share = 0.1f, Most = 1.5f;
        readonly Dictionary<string, int> seen = new Dictionary<string, int>();

        public float Multiplier { get; private set; } = 1f;
        /// <summary>How many named combinations have been landed.</summary>
        public int Count { get; private set; }

        public void Reset()
        {
            seen.Clear();
            Multiplier = 1f;
            Count = 0;
        }

        /// <summary>One more landed. The answer is what it added.</summary>
        public float Landed(Combination c)
        {
            seen.TryGetValue(c.Name, out int before);
            seen[c.Name] = before + 1;
            Count++;
            float was = Multiplier;
            Multiplier = Num.Min(Most, Multiplier + c.Bonus * Share / (before + 1));
            return Multiplier - was;
        }

        /// <summary>The purse with the combinations worked in. Any at all are worth at least one scrap.</summary>
        public int Of(int purse) => (int)System.Math.Ceiling(purse * Multiplier - 0.001f);
        public string Label => "X" + Multiplier.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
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
        /// <summary>Not a punch: ducking or rolling under, where a combination asks for it (RSB-T30).</summary>
        public const int Under = 6;

        /// <summary>A hook caught on the phone and answered at once (RSB-T134). It isn't a run of punches, so it's not in the list.</summary>
        public static readonly Combination CatchAndCounter = new Combination("CATCH AND COUNTER", 0.25f);

        // Longest first: the first match is the one that counts.
        public static readonly Combination[] All =
        {
            new Combination("FUNDAMENTALS", 0.8f, Jab, Cross, Under, LeftHook, RightHook, Jab, Jab, RightUpper),
            new Combination("UNDER, HOOK, HOOK", 0.5f, Jab, Cross, Under, LeftHook, RightHook),
            new Combination("ONE-TWO, UNDER, HOOK", 0.4f, Jab, Cross, Under, LeftHook),
            new Combination("ONE-TWO-THREE-TWO", 0.4f, Jab, Cross, LeftHook, Cross),
            new Combination("FOUR CORNERS", 0.4f, LeftHook, RightHook, LeftUpper, RightUpper),
            new Combination("ONE-TWO-THREE", 0.25f, Jab, Cross, LeftHook),
            new Combination("DOUBLE JAB, CROSS", 0.25f, Jab, Jab, Cross),
            new Combination("DOUBLE JAB, DIG", 0.25f, Jab, Jab, RightUpper),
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
                if (c.Punches[n - 1] != last) continue;
                // Back through what was done; a dodge the combination doesn't ask for is no interruption.
                int want = n - 2;
                for (int at = landed.Count - 1; at >= 0 && want >= 0; at--)
                {
                    if (landed[at] == c.Punches[want]) want--;
                    else if (landed[at] != Under) break;
                }
                if (want < 0) return c;
            }
            return null;
        }
    }
}
