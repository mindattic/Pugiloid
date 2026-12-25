using System.Collections.Generic;

namespace ScrapFighter
{
    /// <summary>
    /// What a loss came down to (RSB-T71): every punch that got through is added up by what it was, and the corner names the one that
    /// did the most and what stops it.
    /// </summary>
    public sealed class Postmortem
    {
        sealed class Tally { public string Name, Answer; public int Hits; public float Damage; }

        readonly Dictionary<string, Tally> all = new Dictionary<string, Tally>();

        public void Reset() => all.Clear();

        public void Took(Attack a, float damage)
        {
            string name = a.Move != null ? a.Move.Name : NameOf(a.Kind);
            if (!all.TryGetValue(name, out Tally t))
                all[name] = t = new Tally { Name = name, Answer = a.Move != null ? Designs.AnswerOf(a.Move) : AnswerTo(a.Kind) };
            t.Hits++;
            t.Damage += damage;
        }

        /// <summary>"WHAT DID IT:  HOOKS  (6 LANDED, 71 DAMAGE)", and the answer. Both empty when nothing got through.</summary>
        public void Say(out string what, out string answer)
        {
            what = answer = "";
            Tally worst = null;
            foreach (Tally t in all.Values) if (worst == null || t.Damage > worst.Damage) worst = t;
            if (worst == null) return;
            what = "WHAT DID IT:  " + worst.Name + "  (" + worst.Hits + " LANDED, " + UnityEngine.Mathf.RoundToInt(worst.Damage) + " DAMAGE)";
            answer = "NEXT TIME:  " + worst.Answer.ToUpperInvariant();
        }

        static string NameOf(AttackKind k) => k == AttackKind.Jab ? "JABS" : k == AttackKind.Hook ? "HOOKS" : k == AttackKind.Upper ? "UPPERCUTS" : "BODY BLOWS";

        /// <summary>What stops an ordinary punch, in the words the controls screen uses.</summary>
        static string AnswerTo(AttackKind k)
        {
            switch (k)
            {
                case AttackKind.Jab: return "fist pulled straight back: block high on that side, or lean";
                case AttackKind.Hook: return "fist swung wide: duck, or block high on that side";
                case AttackKind.Upper: return "fist at its hip: lean, or block high with both hands";
                default: return "fist cocked low: block low on that side, or lean";
            }
        }
    }
}
