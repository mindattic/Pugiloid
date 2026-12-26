using System;
using System.Collections.Generic;

namespace ScrapJockey
{
    /// <summary>How many dents a slot, or a left and right pair, has taken. No side: "Fist".</summary>
    [Serializable]
    public sealed class WornPart
    {
        public string slot;
        public int dents;
    }

    /// <summary>
    /// What bouts do to a robot and what putting it right costs (RSB-T84). A dent is one scrap to beat out. A bout's purse is always
    /// more than the most dents it can leave, win or lose, so a jockey who lays off the slate can always afford to repair. Wear stays with the slot when
    /// another part goes in. Like the role, it's the jockey's: never in a robot's file or on the wire.
    /// </summary>
    public static class Condition
    {
        public const int MostDents = 25, WinFee = 45, LossFee = 30;
        /// <summary>What a robot dented all over gives up of each stat.</summary>
        const float Worst = 0.12f;
        const int LeastBout = 5, HardBout = 15;     // dents from a clean win, and more for each whole bar of health lost
        const float MostHurt = 1.5f;
        const int WinRise = 8, LossRise = 2;        // for each place up the docket (RSB-T86)

        /// <summary>What a bout pays: place is how far up the docket or the ladder it is, from 0.</summary>
        public static int PurseFor(int place, bool won) => won ? WinFee + WinRise * Math.Max(0, place) : LossFee + LossRise * Math.Max(0, place);

        /// <summary>The most dents one bout can leave.</summary>
        public static int MostABout => DentsFor(MostHurt);

        public static int DentsOn(List<WornPart> worn, string slot)
        {
            string stem = PartStats.StemOf(slot);
            foreach (WornPart w in worn) if (w.slot == stem) return w.dents;
            return 0;
        }

        /// <summary>100 is as good as new.</summary>
        public static int PercentOf(int dents) => 100 - dents * 100 / MostDents;

        /// <summary>The scrap it takes to put everything right.</summary>
        public static int CostOf(List<WornPart> worn)
        {
            int n = 0;
            foreach (WornPart w in worn) n += w.dents;
            return n;
        }

        /// <summary>The stats of a robot in this state: a part gives up its share of each stat by how dented it is.</summary>
        public static RobotStats On(List<WornPart> worn, RobotStats s)
        {
            var lost = new float[6];
            foreach (WornPart w in worn)
                for (int i = 0; i < lost.Length; i++) lost[i] += PartStats.ShareOf(w.slot, i) * Worst * w.dents / MostDents;
            s.Power = Left(s.Power, lost[0]);
            s.Speed = Left(s.Speed, lost[1]);
            s.Armour = Left(s.Armour, lost[2]);
            s.Charge = Left(s.Charge, lost[3]);
            s.Balance = Left(s.Balance, lost[4]);
            s.Clear = Left(s.Clear, lost[5]);
            return s;
        }

        static float Left(float v, float lost) => Math.Max(PartStats.Least, v * (1f - Math.Min(Worst, lost)));

        static int DentsFor(float hurt) => LeastBout + (int)Math.Round(HardBout * Math.Max(0f, Math.Min(MostHurt, hurt)));

        /// <summary>
        /// Dents a robot for a bout. head and body are what it took there, in whole bars of health; its arms wear whatever happens.
        /// roll(n) is 0 to n-1. The answer is how many dents went in.
        /// </summary>
        public static int Wear(List<WornPart> worn, float head, float body, bool plated, Func<int, int> roll)
        {
            int dents = DentsFor(head + body), done = 0;
            int h = (int)(Math.Min(3f, head) * 100f), b = (int)(Math.Min(3f, body) * 100f);
            for (int n = 0; n < dents; n++)
            {
                var stems = new List<string>();
                var weights = new List<int>();
                int all = 0;
                foreach (var g in Slots.Groups)
                    foreach (string stem in g.Stems)
                    {
                        if (stem == PartStats.Plate && !plated) continue;
                        if (DentsOn(worn, stem) >= MostDents) continue;
                        int w = WeightOf(stem, h, b);
                        if (w <= 0) continue;
                        stems.Add(stem);
                        weights.Add(w);
                        all += w;
                    }
                if (all == 0) break;
                int at = roll(all), i = 0;
                while (at >= weights[i]) at -= weights[i++];
                Dent(worn, stems[i]);
                done++;
            }
            return done;
        }

        static int WeightOf(string stem, int head, int body)
        {
            switch (stem)
            {
                case "Head": return head * 3 / 6;
                case "Neck": return head / 6;
                case PartStats.Plate: return head * 2 / 6;
                case "Torso": return body * 3 / 6;
                case "Waist": return body * 2 / 6;
                case "Pelvis": return body / 6;
                case "Fist":
                case "Fore": return 15;
                case "Shoulder":
                case "Bicep":
                case "Tricep": return 5;
                default: return 3;
            }
        }

        static void Dent(List<WornPart> worn, string stem)
        {
            WornPart w = worn.Find(p => p.slot == stem);
            if (w == null) worn.Add(w = new WornPart { slot = stem });
            w.dents++;
        }

        /// <summary>Puts one slot right, or everything for null, as far as the scrap goes; the answer is what it cost.</summary>
        public static int Repair(List<WornPart> worn, string slot, int scrap)
        {
            string stem = slot == null ? null : PartStats.StemOf(slot);
            int spent = 0;
            foreach (WornPart w in worn)
            {
                if (stem != null && w.slot != stem) continue;
                int n = Math.Min(w.dents, scrap - spent);
                w.dents -= n;
                spent += n;
            }
            worn.RemoveAll(w => w.dents <= 0);
            return spent;
        }

        /// <summary>Drops what a hand-edited save can't mean, and holds the rest to its limits.</summary>
        public static void Tidy(List<WornPart> worn)
        {
            var seen = new HashSet<string>();
            worn.RemoveAll(w => w == null || string.IsNullOrEmpty(w.slot) || w.slot != PartStats.StemOf(w.slot) || PartStats.ShareOf(w.slot) <= 0f || w.dents <= 0 || !seen.Add(w.slot));
            foreach (WornPart w in worn) w.dents = Math.Min(MostDents, w.dents);
        }
    }
}
