using System;
using System.Collections.Generic;

namespace ScrapJockey
{
    /// <summary>What a robot's parts add up to (RSB-T34). 1 is an all-RIVET robot; every number is better when it's higher.</summary>
    public struct RobotStats
    {
        public float Power, Speed, Armour, Charge, Balance;
        /// <summary>How fast the head clears of punch-drunkenness. Only the head, neck and face plate count.</summary>
        public float Clear;
        /// <summary>How much faster than its hands its feet are, from tuning (RSB-T85); 0 for a robot that has only its parts.</summary>
        public float Steps;

        public static readonly string[] Names = { "POWER", "SPEED", "TOUGHNESS", "STAMINA", "AGILITY" };
        public static RobotStats Even => new RobotStats { Power = 1f, Speed = 1f, Armour = 1f, Charge = 1f, Balance = 1f, Clear = 1f };

        public float this[int i] => i == 0 ? Power : i == 1 ? Speed : i == 2 ? Armour : i == 3 ? Charge : Balance;
    }

    /// <summary>
    /// The numbers behind the parts (RSB-T34). A fighter has a character (heavy, fast, hungry) and a slot has a job, and a
    /// part is worth its fighter's character times its slot's share of each stat. A whole robot is the sum, so it reads
    /// the same for the pilot's own robot, a fighter or anyone else's plan. Every character gives something up, and so
    /// does every part: none of them is simply best.
    /// </summary>
    public static class PartStats
    {
        public const float Least = 0.75f, Most = 1.35f;
        /// <summary>The slot that only a face-plated fighter can fill.</summary>
        public const string Plate = "Plate";

        // What a whole robot of one fighter's parts is worth against RIVET, in percent: power, speed, armour, charge,
        // balance, then how fast its head clears.
        static readonly Dictionary<string, float[]> Character = new Dictionary<string, float[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "RIVET",     new[] {   0f,   0f,   0f,   0f,  0f,   0f } },
            { "AUROCH",    new[] {  22f, -19f,   8f, -12f, 12f, -16f } },
            { "FURNACE",   new[] {  20f, -15f,  10f, -14f,  2f, -12f } },
            { "KESTREL",   new[] { -14f,  22f, -24f,  18f,  4f,  16f } },
            { "STILETTO",  new[] { -12f,  26f, -20f,  15f, -4f,  10f } },
            { "CADENCE",   new[] {  -6f,  -2f,  -5f,  12f,  8f,   6f } },
            { "CYCLONE",   new[] { -16f,  19f, -13f,  24f, -9f,  20f } },
            { "BULWARK",   new[] {  26f, -25f,  28f, -25f, 12f, -20f } },
            { "VESPER",    new[] {   5f,   2f, -11f,  14f, -6f,  12f } },
            { "SOVEREIGN", new[] {   8f,   5f,  12f, -20f,  5f,  14f } },
        };
        // An empty slot is worse than any part.
        static readonly float[] Missing = { -25f, -25f, -25f, -25f, -25f, -25f };
        static readonly float[] Nothing = new float[6];

        // How much of each stat hangs on a slot, in percent. A left and right pair shares its line. Each column makes 100.
        static readonly Dictionary<string, float[]> Job = new Dictionary<string, float[]>
        {
            //                         power speed armour charge balance clear
            { "Head",     new[] {  0f,  1f, 14f,  4f,  0f, 60f } },
            { "Plate",    new[] {  0f,  1f,  8f,  3f,  0f, 10f } },
            { "Neck",     new[] {  0f,  1f,  6f,  3f,  0f, 30f } },
            { "Torso",    new[] {  6f,  0f, 16f, 24f,  0f,  0f } },
            { "Waist",    new[] {  0f,  0f, 10f, 12f,  6f,  0f } },
            { "Pelvis",   new[] {  0f,  1f,  8f, 12f, 10f,  0f } },
            { "Shoulder", new[] { 16f,  9f, 12f,  5f,  0f,  0f } },
            { "Bicep",    new[] { 20f, 14f,  2f,  6f,  0f,  0f } },
            { "Tricep",   new[] { 18f, 18f,  2f,  6f,  0f,  0f } },
            { "Fore",     new[] { 16f, 18f,  6f,  5f,  0f,  0f } },
            { "Fist",     new[] { 24f, 16f,  2f,  6f,  0f,  0f } },
            { "Thigh",    new[] {  0f,  6f,  4f,  4f, 18f,  0f } },
            { "Knee",     new[] {  0f,  4f,  2f,  2f, 15f,  0f } },
            { "Shin",     new[] {  0f,  4f,  4f,  2f, 15f,  0f } },
            { "Ankle",    new[] {  0f,  3f,  2f,  2f, 16f,  0f } },
            { "Foot",     new[] {  0f,  4f,  2f,  4f, 20f,  0f } },
        };

        static readonly string[] Slots = AllSlots();

        static string[] AllSlots()
        {
            var all = new List<string>(Enum.GetNames(typeof(Anchor))) { Plate };
            return all.ToArray();
        }

        /// <summary>A slot without its side: Bicep0 is Bicep.</summary>
        public static string StemOf(string slot) => slot.TrimEnd('0', '1');

        /// <summary>Whose part is in a slot, by the same rules Workshop.Make builds it by. Empty when the slot is bare.</summary>
        public static string DonorOf(RobotPlan plan, string slot)
        {
            string who = plan.@base;
            if (plan.parts != null)
                foreach (SlotChoice c in plan.parts)
                    if (c != null && c.slot == slot) who = string.IsNullOrEmpty(c.from) ? "" : IsFighter(c.from) ? c.from : plan.@base;
            return who ?? "";
        }

        /// <summary>What any plan's parts add up to. No plan, or one whose base isn't a fighter, is an even robot.</summary>
        public static RobotStats Of(RobotPlan plan)
        {
            var sum = new float[6];
            if (plan != null && IsFighter(plan.@base))
                foreach (string slot in Slots) Add(sum, slot, DonorOf(plan, slot));
            return new RobotStats
            {
                Power = Total(sum[0]), Speed = Total(sum[1]), Armour = Total(sum[2]), Charge = Total(sum[3]), Balance = Total(sum[4]), Clear = Total(sum[5])
            };
        }

        static void Add(float[] sum, string slot, string donor)
        {
            string stem = StemOf(slot);
            if (!Job.TryGetValue(stem, out float[] job)) return;
            float share = stem == slot ? 0.01f : 0.005f;     // one of a pair does half the job
            float[] who;
            if (slot == Plate) who = HasPlate(donor) ? CharacterOf(donor) : Nothing;     // most robots never had one
            else who = donor == "" ? Missing : CharacterOf(donor);
            for (int i = 0; i < sum.Length; i++) sum[i] += who[i] * job[i] * share;
        }

        static float[] CharacterOf(string fighter) => Character.TryGetValue(fighter, out float[] c) ? c : Nothing;

        /// <summary>Only BULWARK is built with a face plate (Roster).</summary>
        static bool HasPlate(string fighter) => string.Equals(fighter, "BULWARK", StringComparison.OrdinalIgnoreCase);

        /// <summary>One of the ten on the roster. Every one of them has a character above.</summary>
        public static bool IsFighter(string name) => name != null && Character.ContainsKey(name);

        /// <summary>How much of a stat hangs on a slot or a pair, 0 to 1: power, speed, armour, charge, balance, then clearing.</summary>
        public static float ShareOf(string stem, int stat) => Job.TryGetValue(stem, out float[] job) ? job[stat] * 0.01f : 0f;

        /// <summary>The same over every stat; 0 for something that isn't a slot.</summary>
        public static float ShareOf(string stem)
        {
            float sum = 0f;
            for (int i = 0; i < 6; i++) sum += ShareOf(stem, i);
            return sum;
        }

        /// <summary>Whether a plan can name this slot.</summary>
        public static bool IsSlot(string slot) => Array.IndexOf(Slots, slot) >= 0;
        public static int SlotCount => Slots.Length;

        static float Total(float percent) => Math.Max(Least, Math.Min(Most, 1f + percent * 0.01f));

        /// <summary>What a slot is for, in a few words.</summary>
        public static string JobOf(string stem)
        {
            switch (stem)
            {
                case "Head": return "Toughness, and recovery";
                case "Neck": return "Toughness, and recovery";
                case Plate: return "Extra toughness";
                case "Torso": return "The battery: stamina. And toughness";
                case "Waist": return "Stamina, toughness and agility";
                case "Pelvis": return "Stamina, agility and toughness";
                case "Shoulder": return "Power, toughness and speed";
                case "Fist": return "Power, then speed";
                case "Bicep": return "Power and speed";
                case "Tricep": return "Speed and power";
                case "Fore": return "Speed and power";
                default: return "Agility: balance and footwork";
            }
        }

        /// <summary>A fighter's parts in a few words.</summary>
        public static string CharacterLine(string fighter)
        {
            switch (fighter)
            {
                case "RIVET": return "Even all round";
                case "AUROCH": return "Strong and rooted, slow hands";
                case "FURNACE": return "Hits hard, runs hot, a bit slow";
                case "KESTREL": return "Quick and easy to run, paper armour";
                case "STILETTO": return "Fastest there is, thin plate";
                case "CADENCE": return "Steady feet, deep battery, no punch";
                case "CYCLONE": return "Fast, big battery, light touch";
                case "BULWARK": return "Heavy and solid, slow and hungry";
                case "VESPER": return "Sips its charge, thin on armour";
                case "SOVEREIGN": return "Good at most things, and hungry";
                default: return "";
            }
        }
    }
}
