using System;
using System.Collections.Generic;

namespace ScrapFighter
{
    /// <summary>
    /// The places a part can go, and whose parts there are for them. The game's workshop and Robot Studio both list, fit and
    /// name them through this (RSB-T74).
    /// </summary>
    public static class Slots
    {
        /// <summary>Head to foot, without their sides.</summary>
        public static readonly (string Name, string[] Stems)[] Groups = Grouped();

        /// <summary>Every slot head to foot. The robot's own left is 1, and comes first, as people say it.</summary>
        public static readonly string[] All = Listed();

        static readonly HashSet<string> made = Made();

        static (string Name, string[] Stems)[] Grouped()
        {
            var groups = new List<(string Name, string[] Stems)>
            {
                ("Head and neck", new[] { "Head", Workshop.Plate, "Neck" }),
                ("Torso", new[] { "Torso", "Waist", "Pelvis" }),
                ("Arms", new[] { "Shoulder", "Bicep", "Tricep", "Fore", "Fist" }),
                ("Legs", new[] { "Thigh", "Knee", "Shin", "Ankle", "Foot" }),
            };
            // An anchor the game gains later still shows, under its own heading.
            var other = new List<string>();
            foreach (string anchor in Enum.GetNames(typeof(Anchor)))
            {
                string stem = PartStats.StemOf(anchor);
                if (!other.Contains(stem) && !groups.Exists(g => Array.IndexOf(g.Stems, stem) >= 0)) other.Add(stem);
            }
            if (other.Count > 0) groups.Add(("Other", other.ToArray()));
            return groups.ToArray();
        }

        static string[] Listed()
        {
            var all = new List<string>();
            foreach (var g in Groups)
                foreach (string stem in g.Stems)
                    if (Paired(stem)) { all.Add(stem + "1"); all.Add(stem + "0"); }
                    else all.Add(stem);
            return all.ToArray();
        }

        static HashSet<string> Made()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (RobotDef d in Roster.All)
                foreach (PartSpec p in d.Parts) set.Add(PartStats.StemOf(Workshop.SlotOf(p)) + "/" + d.Name);
            return set;
        }

        /// <summary>Whether a slot without its side stands for a left and a right.</summary>
        public static bool Paired(string stem) => stem != Workshop.Plate && !Enum.IsDefined(typeof(Anchor), stem);

        /// <summary>The same slot on the other side, or null.</summary>
        public static string TwinOf(string slot)
        {
            string stem = PartStats.StemOf(slot);
            return stem == slot ? null : stem + (slot[slot.Length - 1] == '0' ? '1' : '0');
        }

        /// <summary>What a slot is called with its left and right taken together: "Fists", "Upper torso".</summary>
        public static string LabelOf(string stem)
        {
            if (!Paired(stem)) return Workshop.LabelOf(stem);
            return stem == "Foot" ? "Feet" : stem == "Fore" ? "Forearms" : stem + "s";
        }

        /// <summary>Whether a fighter has a part for a slot.</summary>
        public static bool Makes(string fighter, string slot) => made.Contains(PartStats.StemOf(slot) + "/" + fighter);

        /// <summary>Whose parts there are for a slot, in the circuit's order.</summary>
        public static List<string> MakersOf(string slot)
        {
            var list = new List<string>();
            foreach (RobotDef d in Roster.All) if (Makes(d.Name, slot)) list.Add(d.Name);
            return list;
        }

        /// <summary>What a robot thrown together can have in a slot: anyone's part, and for the face plate none ("").</summary>
        public static List<string> DonorsFor(string slot)
        {
            List<string> list = MakersOf(slot);
            if (slot == Workshop.Plate) list.Insert(0, "");
            return list;
        }

        /// <summary>What a fighter has in a slot: its own name, or "" for nothing.</summary>
        public static string Own(string fighter, string slot) => Makes(fighter, slot) ? fighter : "";

        /// <summary>What a robot has in a slot now: the fighter it came off, or "" for nothing.</summary>
        public static string On(RobotPlan plan, string slot) => Own(PartStats.DonorOf(plan, slot), slot);

        /// <summary>
        /// A copy of a robot with one slot, or that and its twin, changed. Only slots that differ from the base are written down,
        /// head to foot, so the same robot is always the same file.
        /// </summary>
        public static RobotPlan With(RobotPlan plan, string slot, bool both, string fighter)
        {
            string stem = PartStats.StemOf(slot);
            return Rebuilt(plan, s => s == slot || (both && PartStats.StemOf(s) == stem) ? fighter : On(plan, s));
        }

        /// <summary>A copy of a robot with every slot filled anew.</summary>
        public static RobotPlan Rebuilt(RobotPlan plan, Func<string, string> from)
        {
            RobotPlan p = Designs.Copy(plan);
            p.parts.Clear();
            foreach (string s in All)
            {
                string who = Own(from(s), s);
                if (who != Own(plan.@base, s)) p.parts.Add(new SlotChoice { slot = s, from = who });
            }
            return p;
        }
    }
}
