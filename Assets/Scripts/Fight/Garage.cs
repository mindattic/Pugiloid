using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The pilot's own robot and the parts won for it (RSB-T34). It starts as ARC-9, built of RIVET's parts, which are always
    /// to hand. Beating a fighter on the circuit wins some of its parts: a part is a left and right pair where there are
    /// two, and none is won twice. Bouts dent it and pay a fee in scrap, which repairs it, and it can be given a role (RSB-T84).
    /// It's all kept in PlayerPrefs as JSON, unless this session is one that saves nothing.
    /// </summary>
    public static class Garage
    {
        public const string Stock = "RIVET", StockName = "ARC-9";
        public const int FirstWin = 3, Rematch = 1, NameLength = 12;
        const string Key = "scrapjockey.garage";

        [Serializable]
        sealed class Kept
        {
            public string schema = "scrapjockey.garage/1";
            public RobotPlan robot;
            public List<string> owned = new List<string>();     // "Fist/FURNACE"
            public List<string> beaten = new List<string>();    // whose first-win parts have been handed over
            // Older saves have none of these (RSB-T84).
            public string role = Roles.AllRounder;
            public int scrap;
            public List<WornPart> worn = new List<WornPart>();
            public int[] tune = new int[Tuning.Count];      // RSB-T85
        }

        static Kept kept = Fresh();
        static bool saves;
        static readonly HashSet<string> news = new HashSet<string>();

        /// <summary>Every part is to hand for this session (-workshop).</summary>
        public static bool Unlocked { get; private set; }
        public static RobotPlan Robot => kept.robot;
        public static string Name => kept.robot.name;
        public static int Owned => kept.owned.Count;
        /// <summary>How many parts there are to win.</summary>
        public static int Winnable
        {
            get
            {
                int n = 0;
                foreach (RobotDef d in Roster.All) if (d.Name != Stock) n += StemsOf(d).Count;
                return n;
            }
        }
        /// <summary>Parts have been won that nobody has looked at yet.</summary>
        public static bool HasNews => news.Count > 0;

        static Kept Fresh() => new Kept { robot = StockRobot(StockName) };

        public static RobotPlan StockRobot(string name) => new RobotPlan { name = name, @base = Stock };

        // The ladder as it stood before there were parts to win: older saves count their wins along it.
        static readonly string[] OldLadder = { "RIVET", "FURNACE", "STILETTO", "CYCLONE", "BULWARK", "SOVEREIGN" };

        /// <summary>
        /// Reads what's saved. The first time, every fighter an older save says was beaten (wasBeaten, by its place on the
        /// old ladder) hands over its first-win parts, once. With save off nothing is written this session.
        /// </summary>
        /// <param name="fresh">Starts from nothing whatever is saved, for a campaign played through by itself (RSB-T89).</param>
        public static void Open(bool save, bool unlocked, Func<int, bool> wasBeaten, bool fresh = false)
        {
            saves = save;
            Unlocked = unlocked;
            news.Clear();
            if (fresh) { saves = false; kept = Fresh(); return; }
            try
            {
                string json = PlayerPrefs.GetString(Key, "");
                kept = json == "" ? Fresh() : JsonUtility.FromJson<Kept>(json) ?? Fresh();
            }
            catch (Exception e)
            {
                Debug.LogError("[ScrapJockey] can't read the workshop's save: " + e.Message);
                kept = Fresh();
            }
            Tidy();
            if (PlayerPrefs.HasKey(Key)) return;
            for (int i = 0; i < OldLadder.Length; i++)
            {
                RobotDef d = Workshop.Fighter(OldLadder[i]);
                if (d != null && wasBeaten(i)) Win(d);
            }
            Write();
        }

        /// <summary>Drops anything a hand-edited or older save has that the robot couldn't be wearing.</summary>
        static void Tidy()
        {
            if (kept.owned == null) kept.owned = new List<string>();
            if (kept.beaten == null) kept.beaten = new List<string>();
            if (kept.robot == null) kept.robot = StockRobot(StockName);
            kept.role = Roles.Clean(kept.role);
            kept.scrap = Mathf.Max(0, kept.scrap);
            if (kept.worn == null) kept.worn = new List<WornPart>();
            Condition.Tidy(kept.worn);
            kept.tune = Tuning.Tidy(kept.tune);
            kept.robot.@base = Stock;
            kept.robot.name = CleanName(kept.robot.name);
            if (kept.robot.parts == null) kept.robot.parts = new List<SlotChoice>();
            kept.robot.parts.RemoveAll(c => c == null || string.IsNullOrEmpty(c.slot) || string.IsNullOrEmpty(c.from) || !Owns(c.slot, c.from));
        }

        static void Write()
        {
            if (!saves) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(kept));
            PlayerPrefs.Save();
        }

        // ---------------------------------------------------------------- the parts

        static string Id(string slot, string fighter) => PartStats.StemOf(slot) + "/" + fighter;

        /// <summary>The slots a fighter has a part for, without their sides.</summary>
        static List<string> StemsOf(RobotDef d)
        {
            var stems = new List<string>();
            foreach (var g in Slots.Groups)
                foreach (string stem in g.Stems)
                    if (Slots.Makes(d.Name, stem)) stems.Add(stem);
            return stems;
        }

        /// <summary>RIVET's parts are always to hand; the rest have to be won.</summary>
        public static bool Owns(string slot, string fighter)
        {
            if (fighter == "") return PartStats.StemOf(slot) == Workshop.Plate;
            return fighter == Stock || Unlocked || kept.owned.Contains(Id(slot, fighter));
        }

        public static bool IsNew(string slot, string fighter) => news.Contains(Id(slot, fighter));
        public static void Seen(string slot, string fighter) => news.Remove(Id(slot, fighter));

        /// <summary>
        /// A circuit win: some of the beaten robot's parts, never one that's owned already. The first win hands over three,
        /// from different ends of the robot where it can; after that it's one at a time. The answer is what was won.
        /// </summary>
        public static List<string> Win(RobotDef beaten)
        {
            bool first = !kept.beaten.Contains(beaten.Name);
            if (first) kept.beaten.Add(beaten.Name);
            var won = new List<string>();
            var groups = new List<int>();
            for (int n = first ? FirstWin : Rematch; n > 0; n--)
            {
                var left = new List<(string stem, int group)>();
                var apart = new List<(string stem, int group)>();
                for (int g = 0; g < Slots.Groups.Length; g++)
                    foreach (string stem in Slots.Groups[g].Stems)
                    {
                        if (beaten.Name == Stock || !Slots.Makes(beaten.Name, stem) || kept.owned.Contains(Id(stem, beaten.Name))) continue;
                        left.Add((stem, g));
                        if (!groups.Contains(g)) apart.Add((stem, g));
                    }
                if (left.Count == 0) break;
                List<(string stem, int group)> from = apart.Count > 0 ? apart : left;
                var pick = from[UnityEngine.Random.Range(0, from.Count)];
                kept.owned.Add(Id(pick.stem, beaten.Name));
                news.Add(Id(pick.stem, beaten.Name));
                groups.Add(pick.group);
                won.Add(Slots.LabelOf(pick.stem));
            }
            Write();
            return won;
        }

        // ---------------------------------------------------------------- keeping it (RSB-T84)

        static readonly List<WornPart> asNew = new List<WornPart>();

        public static string Role => kept.role;
        public static int Scrap => kept.scrap;
        /// <summary>The scrap it takes to put everything right.</summary>
        public static int RepairCost => Condition.CostOf(kept.worn);
        public static int DentsOn(string slot) => Condition.DentsOn(kept.worn, slot);

        /// <summary>What the robot comes to in its role and the state it's in.</summary>
        public static RobotStats Stats => StatsOf(Robot, Role);

        /// <summary>What a plan would come to in a role, in the state the robot is in, or as it would be repaired.</summary>
        public static RobotStats StatsOf(RobotPlan plan, string role, bool repaired = false) =>
            Condition.On(repaired ? asNew : kept.worn, Tuning.On(kept.tune, Roles.On(role, PartStats.Of(plan))));

        /// <summary>The same with only one slot put right.</summary>
        public static RobotStats StatsWithout(string slot)
        {
            string stem = PartStats.StemOf(slot);
            return Condition.On(kept.worn.FindAll(w => w.slot != stem), Tuning.On(kept.tune, Roles.On(Role, PartStats.Of(Robot))));
        }

        // Tuning (RSB-T85).
        public static int LevelOf(int stat) => kept.tune[stat];
        /// <summary>The scrap the next level of a stat costs; 0 when it's as good as it gets.</summary>
        public static int TuneCost(int stat) => Tuning.CostOf(kept.tune[stat]);

        /// <summary>What the robot would come to with one more level.</summary>
        public static RobotStats StatsTuned(int stat)
        {
            var t = (int[])kept.tune.Clone();
            t[stat] = Math.Min(Tuning.MostLevel, t[stat] + 1);
            return Condition.On(kept.worn, Tuning.On(t, Roles.On(Role, PartStats.Of(Robot))));
        }

        public static bool Tune(int stat)
        {
            int cost = TuneCost(stat);
            if (cost == 0 || cost > kept.scrap) return false;
            kept.scrap -= cost;
            kept.tune[stat]++;
            Write();
            return true;
        }

        public static void Assign(string role)
        {
            kept.role = Roles.Clean(role);
            Write();
        }

        /// <summary>Repairs a slot, or everything for null, as far as the scrap goes; the answer is what it cost.</summary>
        public static int Repair(string slot)
        {
            int cost = Condition.Repair(kept.worn, slot, kept.scrap);
            kept.scrap -= cost;
            if (cost > 0) Write();
            return cost;
        }

        /// <summary>A bout is paid for: the purse, what the slate came to on top (RSB-T86), and the dents it left.</summary>
        public static void Settle(int purse, int bets, float high, float low, out int dents)
        {
            kept.scrap = Math.Max(0, kept.scrap + purse + bets);
            dents = Condition.Wear(kept.worn, high, low, Slots.On(Robot, Workshop.Plate) != "", n => UnityEngine.Random.Range(0, n));
            Write();
        }

        // ---------------------------------------------------------------- the robot

        /// <summary>Puts a part on if it's owned.</summary>
        public static bool Fit(string slot, bool both, string fighter)
        {
            if (!Owns(slot, fighter)) return false;
            Use(Slots.With(Robot, slot, both, fighter));
            return true;
        }

        public static void Use(RobotPlan plan)
        {
            kept.robot = plan;
            Tidy();
            Write();
        }

        /// <summary>A robot thrown together from the parts that are owned.</summary>
        public static void Randomise(bool pairs)
        {
            Use(Designs.Mix(StockRobot(Name), pairs, n => UnityEngine.Random.Range(0, n), slot => Slots.DonorsFor(slot).FindAll(d => Owns(slot, d))));
        }

        public static void Rename(string name)
        {
            kept.robot.name = CleanName(name);
            Write();
        }

        static string CleanName(string name)
        {
            name = (name ?? "").Trim().ToUpperInvariant();
            if (name.Length > NameLength) name = name.Substring(0, NameLength).Trim();
            return name == "" ? StockName : name;
        }
    }
}
