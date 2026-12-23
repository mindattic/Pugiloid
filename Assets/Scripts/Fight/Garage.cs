using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// The pilot's own robot and the parts won for it (RSB-T34). It starts as ARC-9, built of RIVET's parts, which are always
    /// to hand. Beating a fighter on the circuit wins some of its parts: a part is a left and right pair where there are
    /// two, and none is won twice. It's all kept in PlayerPrefs as JSON, unless this session is one that saves nothing.
    /// </summary>
    public static class Garage
    {
        public const string Stock = "RIVET", StockName = "ARC-9";
        public const int FirstWin = 3, Rematch = 1, NameLength = 12;
        const string Key = "scrapfighter.garage";

        [Serializable]
        sealed class Kept
        {
            public string schema = "scrapfighter.garage/1";
            public RobotPlan robot;
            public List<string> owned = new List<string>();     // "Fist/FURNACE"
            public List<string> beaten = new List<string>();    // whose first-win parts have been handed over
        }

        /// <summary>The slots head to foot, as Robot Studio groups them, without their sides.</summary>
        public static readonly (string Name, string[] Stems)[] Groups =
        {
            ("HEAD AND NECK", new[] { "Head", Workshop.Plate, "Neck" }),
            ("TORSO", new[] { "Torso", "Waist", "Pelvis" }),
            ("ARMS", new[] { "Shoulder", "Bicep", "Tricep", "Fore", "Fist" }),
            ("LEGS", new[] { "Thigh", "Knee", "Shin", "Ankle", "Foot" }),
        };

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
        public static void Open(bool save, bool unlocked, Func<int, bool> wasBeaten)
        {
            saves = save;
            Unlocked = unlocked;
            news.Clear();
            try
            {
                string json = PlayerPrefs.GetString(Key, "");
                kept = json == "" ? Fresh() : JsonUtility.FromJson<Kept>(json) ?? Fresh();
            }
            catch (Exception e)
            {
                Debug.LogError("[ScrapFighter] can't read the workshop's save: " + e.Message);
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
            foreach (var g in Groups)
                foreach (string stem in g.Stems)
                    if (Makes(d, stem)) stems.Add(stem);
            return stems;
        }

        static bool Makes(RobotDef d, string stem)
        {
            foreach (PartSpec p in d.Parts) if (PartStats.StemOf(Workshop.SlotOf(p)) == stem) return true;
            return false;
        }

        /// <summary>Whose parts could go in a slot, in the circuit's order. The face plate can also be left off ("").</summary>
        public static List<string> DonorsFor(string slot)
        {
            string stem = PartStats.StemOf(slot);
            var list = new List<string>();
            if (stem == Workshop.Plate) list.Add("");
            foreach (RobotDef d in Roster.All) if (Makes(d, stem)) list.Add(d.Name);
            return list;
        }

        /// <summary>RIVET's parts are always to hand; the rest have to be won.</summary>
        public static bool Owns(string slot, string fighter)
        {
            if (fighter == "") return PartStats.StemOf(slot) == Workshop.Plate;
            return fighter == Stock || Unlocked || kept.owned.Contains(Id(slot, fighter));
        }

        public static bool IsNew(string slot, string fighter) => news.Contains(Id(slot, fighter));
        public static void Seen(string slot, string fighter) => news.Remove(Id(slot, fighter));

        /// <summary>What a slot is called with its left and right taken together: "Fists", "Upper torso".</summary>
        public static string LabelOf(string stem)
        {
            if (stem == Workshop.Plate || Enum.IsDefined(typeof(Anchor), stem)) return Workshop.LabelOf(stem);
            return stem == "Foot" ? "Feet" : stem == "Fore" ? "Forearms" : stem + "s";
        }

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
                for (int g = 0; g < Groups.Length; g++)
                    foreach (string stem in Groups[g].Stems)
                    {
                        if (beaten.Name == Stock || !Makes(beaten, stem) || kept.owned.Contains(Id(stem, beaten.Name))) continue;
                        left.Add((stem, g));
                        if (!groups.Contains(g)) apart.Add((stem, g));
                    }
                if (left.Count == 0) break;
                List<(string stem, int group)> from = apart.Count > 0 ? apart : left;
                var pick = from[UnityEngine.Random.Range(0, from.Count)];
                kept.owned.Add(Id(pick.stem, beaten.Name));
                news.Add(Id(pick.stem, beaten.Name));
                groups.Add(pick.group);
                won.Add(LabelOf(pick.stem));
            }
            Write();
            return won;
        }

        // ---------------------------------------------------------------- the robot

        /// <summary>A copy of a robot with one part changed, on both sides if asked.</summary>
        public static RobotPlan With(RobotPlan plan, string slot, bool both, string fighter)
        {
            RobotPlan p = Designs.Copy(plan);
            p.parts.Clear();
            string stem = PartStats.StemOf(slot);
            foreach (SlotChoice c in plan.parts)
                if (c.slot != slot && !(both && PartStats.StemOf(c.slot) == stem)) p.parts.Add(c);
            // The base's own part is what a slot has when it isn't listed.
            if (fighter == plan.@base || (fighter == "" && stem == Workshop.Plate && !HasPlate(plan.@base))) return p;
            if (both && stem != slot)
            {
                p.parts.Add(new SlotChoice { slot = stem + "0", from = fighter });
                p.parts.Add(new SlotChoice { slot = stem + "1", from = fighter });
            }
            else p.parts.Add(new SlotChoice { slot = slot, from = fighter });
            return p;
        }

        /// <summary>What's in a slot now: the fighter it came off, or "" for no face plate.</summary>
        public static string Fitted(string slot) => FittedOn(Robot, slot);

        public static string FittedOn(RobotPlan plan, string slot)
        {
            string who = PartStats.DonorOf(plan, slot);
            return slot == Workshop.Plate && !HasPlate(who) ? "" : who;
        }

        static bool HasPlate(string fighter)
        {
            RobotDef d = Workshop.Fighter(fighter);
            return d != null && Makes(d, Workshop.Plate);
        }

        /// <summary>Puts a part on if it's owned.</summary>
        public static bool Fit(string slot, bool both, string fighter)
        {
            if (!Owns(slot, fighter)) return false;
            Use(With(Robot, slot, both, fighter));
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
            RobotPlan p = StockRobot(Name);
            foreach (var g in Groups)
                foreach (string stem in g.Stems)
                {
                    bool paired = stem != Workshop.Plate && !Enum.IsDefined(typeof(Anchor), stem);
                    for (int s = 0; s < (paired && !pairs ? 2 : 1); s++)
                    {
                        string slot = paired ? stem + s : stem;
                        List<string> donors = DonorsFor(slot);
                        donors.RemoveAll(d => !Owns(slot, d));
                        p = With(p, slot, pairs, donors[UnityEngine.Random.Range(0, donors.Count)]);
                    }
                }
            Use(p);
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
