using System;

namespace ScrapJockey
{
    /// <summary>
    /// What a jockey's scrap buys a Scrapper besides repairs (RSB-T85): the things a boxer has, each tuned up a level at a time and
    /// kept for good. Parts say what sort of machine it is, the role says how it's boxed, and this is the work put into it. Like the
    /// role it's the jockey's: never in a robot's file or on the wire, so nobody brings it to an online bout.
    /// </summary>
    public static class Tuning
    {
        /// <summary>In the order of RobotStats, with recovery last.</summary>
        public const int Power = 0, Speed = 1, Toughness = 2, Stamina = 3, Agility = 4, Recovery = 5, Count = 6;
        public const int MostLevel = 5;
        const float ALevel = 0.025f;
        static readonly int[] costs = { 25, 40, 60, 90, 130 };

        public static string NameOf(int stat) => stat < RobotStats.Names.Length ? RobotStats.Names[stat] : "RECOVERY";

        public static string LineOf(int stat)
        {
            switch (stat)
            {
                case Power: return "What every punch is worth when it lands.";
                case Speed: return "How fast a hand goes out and comes home.";
                case Toughness: return "How little of a punch gets through.";
                case Stamina: return "How long it can keep punching.";
                case Agility: return "Balance, and how fast the feet are.";
                default: return "How soon its head clears after a hit.";
            }
        }

        /// <summary>The scrap the next level costs; 0 when there isn't one.</summary>
        public static int CostOf(int level) => level < 0 || level >= MostLevel ? 0 : costs[level];

        /// <summary>A save's levels, put right: six of them, each one there is.</summary>
        public static int[] Tidy(int[] levels)
        {
            var t = new int[Count];
            for (int i = 0; levels != null && i < Math.Min(Count, levels.Length); i++) t[i] = Math.Max(0, Math.Min(MostLevel, levels[i]));
            return t;
        }

        /// <summary>What a robot comes to with this much work in it, held to what any robot can be.</summary>
        public static RobotStats On(int[] levels, RobotStats s)
        {
            s.Power = Up(s.Power, levels[Power]);
            s.Speed = Up(s.Speed, levels[Speed]);
            s.Armour = Up(s.Armour, levels[Toughness]);
            s.Charge = Up(s.Charge, levels[Stamina]);
            s.Balance = Up(s.Balance, levels[Agility]);
            s.Clear = Up(s.Clear, levels[Recovery]);
            s.Steps = levels[Agility] * ALevel;
            return s;
        }

        static float Up(float v, int level) => Math.Max(PartStats.Least, Math.Min(PartStats.Most, v + level * ALevel));
    }
}
