using System;
using System.Collections.Generic;

namespace ServoBout
{
    /// <summary>One slot of a reassembled robot: which fighter its part comes off. An empty From leaves the slot bare.</summary>
    [Serializable]
    public sealed class SlotChoice
    {
        public string slot;
        public string from;
    }

    /// <summary>
    /// A robot put together in Robot Studio (RSB-T23), as saved to disk. It fights like its base fighter; slots that aren't
    /// listed keep the base's own part. Plain public fields, so Unity's JsonUtility and .NET read the same file.
    /// </summary>
    [Serializable]
    public sealed class RobotPlan
    {
        public string schema = "servobout.robot/1";
        public string name;
        public string @base;
        public List<SlotChoice> parts = new List<SlotChoice>();
    }

    /// <summary>
    /// Builds robots out of other robots' parts. A part brings its own proportions with it: a chest sets where the shoulders
    /// and neck sit, a pelvis how wide the hips are, legs how tall the robot stands.
    /// </summary>
    public static class Workshop
    {
        /// <summary>The slot that only a face-plated fighter can fill.</summary>
        public const string Plate = "Plate";

        /// <summary>A part's slot name: its anchor, or "Plate" for the face plate.</summary>
        public static string SlotOf(PartSpec p) => p.Tag == "plate" ? Plate : p.Anchor.ToString();

        /// <summary>What people call a slot: "Left bicep", "Upper torso". Left and right are the robot's own.</summary>
        public static string LabelOf(string slot)
        {
            switch (slot)
            {
                case "Torso": return "Upper torso";
                case "Waist": return "Lower torso";
                case Plate: return "Face plate";
            }
            char last = slot[slot.Length - 1];
            if (last != '0' && last != '1') return slot;
            string part = slot.Substring(0, slot.Length - 1);
            return (last == '0' ? "Right " : "Left ") + (part == "Fore" ? "forearm" : part.ToLowerInvariant());
        }

        public static RobotDef Fighter(string name)
        {
            foreach (RobotDef d in Roster.All)
                if (string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase)) return d;
            return null;
        }

        /// <summary>The robot a plan describes, or null when its base isn't a fighter. Unknown slots and donors are ignored.</summary>
        public static RobotDef Make(RobotPlan plan)
        {
            RobotDef home = plan == null ? null : Fighter(plan.@base);
            if (home == null) return null;
            RobotDef d = home.Bare();
            if (!string.IsNullOrWhiteSpace(plan.name)) d.Name = plan.name.Trim().ToUpperInvariant();

            var from = new Dictionary<string, string>();
            if (plan.parts != null)
                foreach (SlotChoice c in plan.parts)
                    if (c != null && c.slot != null) from[c.slot] = c.from;

            RobotDef Donor(string slot)
            {
                if (!from.TryGetValue(slot, out string who)) return home;
                return string.IsNullOrEmpty(who) ? null : Fighter(who) ?? home;
            }

            var slots = new List<string>(Enum.GetNames(typeof(Anchor))) { Plate };
            foreach (string slot in slots)
            {
                RobotDef donor = Donor(slot);
                if (donor == null) continue;
                foreach (PartSpec p in donor.Parts)
                {
                    if (SlotOf(p) != slot) continue;
                    d.Parts.Add(p);
                    int a = (int)p.Anchor;
                    d.Lengths[a] = donor.Lengths[a];
                    if (p.Anchor == Anchor.Fist0 || p.Anchor == Anchor.Fist1) d.FistSize[a - (int)Anchor.Fist0] = donor.FistSize[0];
                }
            }

            Frame f = d.Frame;
            Frame chest = (Donor("Torso") ?? home).Frame, waist = (Donor("Waist") ?? home).Frame, hips = (Donor("Pelvis") ?? home).Frame;
            f.ShoulderW = chest.ShoulderW;
            f.ShoulderY = chest.ShoulderY;
            f.Neck = chest.Neck;
            f.TorsoLift = (chest.TorsoLift + waist.TorsoLift) * 0.5f;
            f.HipW = hips.HipW;
            // Stands as straight-legged as the base does, on whatever legs it has now.
            f.PelvisY = home.Frame.PelvisY * Legs(d) / Legs(home);
            d.Frame = f;
            return d;
        }

        static float Legs(RobotDef d)
        {
            float sum = 0f;
            for (int i = 0; i < 2; i++) sum += d.Lengths[(int)Anchor.Thigh0 + i] + d.Lengths[(int)Anchor.Shin0 + i];
            return sum * 0.5f + Rigging.Ankle;
        }
    }
}
