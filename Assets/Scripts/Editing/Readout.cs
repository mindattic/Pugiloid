using System;

namespace ScrapFighter
{
    /// <summary>What a robot comes to: its parts' stats, how hard it is to fight and who on the ladder that's like. Both editors show these numbers (RSB-T74).</summary>
    public sealed class Readout
    {
        public RobotDef Def;
        public RobotStats Stats;
        public float Difficulty;
        /// <summary>"LIKE FURNACE".</summary>
        public string About;

        /// <summary>Null when the plan's base isn't a fighter.</summary>
        public static Readout Of(RobotPlan plan)
        {
            RobotDef d = Designs.Make(plan);
            if (d == null) return null;
            return new Readout { Def = d, Stats = PartStats.Of(plan), Difficulty = Designs.Difficulty(d), About = Designs.About(d) };
        }

        public static string Grade(float difficulty) => (int)Math.Round(difficulty) + " / 10";
    }
}
