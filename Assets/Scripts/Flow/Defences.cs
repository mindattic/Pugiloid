using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// Title defences (RSB-T72): once every fighter on the ladder is beaten, challengers come one after another, each put together out of
    /// the ten and each a little harder than the last. The run ends with the first loss; the longest is kept.
    /// </summary>
    public static class Defences
    {
        const string BestKey = "scrapfighter.defences";
        const float From = 4f, Rise = 0.7f;
        const int Tries = 24;

        /// <summary>Won in a row so far, and the most there have ever been.</summary>
        public static int Run { get; private set; }
        public static int Best => Mathf.Max(best, PlayerPrefs.GetInt(BestKey, 0));
        static int best;
        /// <summary>This run has beaten the old best.</summary>
        public static bool Record { get; private set; }
        public static RobotDef Challenger { get; private set; }
        public static float Hardness { get; private set; }

        public static bool Open => Career.NextFrom(0) >= Roster.All.Length;

        public static void Begin()
        {
            Run = 0;
            Record = false;
            Next();
        }

        /// <param name="save">False for the bot's and the scripted sessions: the best lasts until the game closes.</param>
        public static void Won(bool save)
        {
            Run++;
            if (Run > Best)
            {
                best = Run;
                Record = true;
                if (save)
                {
                    PlayerPrefs.SetInt(BestKey, Run);
                    PlayerPrefs.Save();
                }
            }
            Next();
        }

        /// <summary>Of a couple of dozen put together at random, the one nearest to how hard this defence should be.</summary>
        static void Next()
        {
            float want = Mathf.Min(10f, From + Run * Rise);
            RobotDef last = Challenger, pick = null;
            float off = float.MaxValue;
            for (int i = 0; i < Tries; i++)
            {
                RobotDef d = Designs.Make(Designs.Random(n => Random.Range(0, n)));
                if (d == null || last != null && d.Name == last.Name) continue;
                float o = Mathf.Abs(Designs.Difficulty(d) - want);
                if (o >= off) continue;
                off = o;
                pick = d;
            }
            Challenger = pick ?? Designs.Make(new RobotPlan { @base = "SOVEREIGN", name = "THE LAST" });
            Hardness = Designs.Difficulty(Challenger);
            // A champion's challengers have all seen you box: no markers, and every one of them has a trick or two.
            Challenger.Prompt = Run < 2 ? PromptLevel.Marks : PromptLevel.Pose;
            Challenger.Breaks = Mathf.Max(Challenger.Breaks, 0.1f + 0.02f * Mathf.Min(Run, 8));
            Challenger.Baits = Mathf.Max(Challenger.Baits, 0.02f * Mathf.Min(Run, 8));
        }
    }
}
