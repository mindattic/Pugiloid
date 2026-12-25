using System;
using System.Collections.Generic;

namespace ScrapFighter
{
    /// <summary>
    /// Opponents people design (RSB-T46). A plan says whose parts it wears and, if it likes, whose moves, special and quirk it
    /// fights with and what its temper is. Its numbers start from its base fighter's, its parts move them (PartStats, against
    /// the base's own parts, so an unchanged BULWARK is BULWARK), then its temper does, and they're held to what can be beaten.
    /// </summary>
    public static class Designs
    {
        /// <summary>The temper's settings run from -Steps to Steps; 0 is the base fighter's own.</summary>
        public const int Steps = 2;
        const int MostParts = 64;

        public const float MostHp = 185f, MostDamage = 16f, QuickestWindup = 0.4f, ShortestWait = 0.9f;

        static readonly float[] Tough = { 0.7f, 0.85f, 1f, 1.2f, 1.4f }, Slow = { 1.25f, 1.12f, 1f, 0.9f, 0.82f },
                                Patient = { 1.5f, 1.25f, 1f, 0.82f, 0.68f }, Rare = { 2f, 1.4f, 1f, 0.75f, 0.55f };

        static float Step(float[] scale, int at) => scale[Hold(at) + Steps];
        static int Hold(int v) => Math.Max(-Steps, Math.Min(Steps, v));
        static float Hold(float v, float least, float most) => Math.Max(least, Math.Min(most, v));

        /// <summary>
        /// A plan fit to use, whoever wrote it: unknown slots, fighters and moves are dropped, so the base's own stand in, and
        /// the temper is held to its range. Null when the base isn't a fighter.
        /// </summary>
        public static RobotPlan Clean(RobotPlan p)
        {
            RobotDef home = p == null ? null : Workshop.Fighter(p.@base);
            if (home == null) return null;
            var c = new RobotPlan
            {
                name = p.name ?? "", @base = home.Name, moves = Known(p.moves, home), special = Known(p.special, home), quirk = Known(p.quirk, home),
                toughness = Hold(p.toughness), speed = Hold(p.speed), aggression = Hold(p.aggression), specials = Hold(p.specials)
            };
            var from = new Dictionary<string, string>();
            if (p.parts != null)
                for (int i = 0; i < p.parts.Count && i < MostParts; i++)
                {
                    SlotChoice s = p.parts[i];
                    if (s == null || s.slot == null) continue;
                    from[s.slot] = string.IsNullOrEmpty(s.from) ? "" : Workshop.Fighter(s.from)?.Name ?? home.Name;
                }
            return Slots.Rebuilt(c, slot => from.TryGetValue(slot, out string who) ? who : home.Name);
        }

        /// <summary>A fighter's name as the roster has it. Empty stands for the base.</summary>
        static string Known(string fighter, RobotDef home)
        {
            RobotDef d = string.IsNullOrEmpty(fighter) ? home : Workshop.Fighter(fighter) ?? home;
            return d == home ? "" : d.Name;
        }

        public static RobotPlan Copy(RobotPlan p)
        {
            var c = new RobotPlan
            {
                name = p.name, @base = p.@base, moves = p.moves, special = p.special, quirk = p.quirk,
                toughness = p.toughness, speed = p.speed, aggression = p.aggression, specials = p.specials
            };
            if (p.parts != null) c.parts.AddRange(p.parts);
            return c;
        }

        public static string MovesOf(RobotPlan p) => string.IsNullOrEmpty(p.moves) ? p.@base : p.moves;
        public static string SpecialOf(RobotPlan p) => string.IsNullOrEmpty(p.special) ? p.@base : p.special;
        public static string QuirkOf(RobotPlan p) => string.IsNullOrEmpty(p.quirk) ? p.@base : p.quirk;

        /// <summary>The opponent a plan describes, ready to fight; null when its base isn't a fighter.</summary>
        public static RobotDef Make(RobotPlan plan)
        {
            plan = Clean(plan);
            if (plan == null) return null;
            RobotDef d = Workshop.Make(plan);
            RobotStats its = PartStats.Of(plan), own = PartStats.Of(new RobotPlan { @base = plan.@base });
            float Against(float a, float b) => Hold(a / b, PartStats.Least, PartStats.Most);

            if (plan.moves != "") d.Style = plan.moves;
            string special = SpecialOf(plan), quirk = QuirkOf(plan);
            d.SpecialStyle = special == d.Style ? null : special;
            d.QuirkStyle = quirk == d.Style ? null : quirk;
            d.SpecialWait = Step(Rare, plan.specials);

            d.Hp = Hold(d.Hp * Against(its.Armour, own.Armour) * Step(Tough, plan.toughness), 50f, MostHp);
            d.Damage = Hold(d.Damage * Against(its.Power, own.Power), 6f, MostDamage);
            d.Windup = Hold(d.Windup / Against(its.Speed, own.Speed) * Step(Slow, plan.speed), QuickestWindup, 1.1f);
            float wait = Step(Patient, plan.aggression);
            d.AttackMin = Hold(d.AttackMin * wait, ShortestWait, 4f);
            d.AttackMax = Hold(d.AttackMax * wait, d.AttackMin, 5.5f);
            d.ChargeSize = Against(its.Charge, own.Charge);
            // Better feet: it's out of a gap sooner.
            d.OpenTime = Hold(d.OpenTime / Against(its.Balance, own.Balance), 0.95f, 1.9f);
            // An answer to a punch it swayed off needs it to sway.
            if (quirk == "STILETTO") d.Slip = Math.Max(d.Slip, 0.15f);

            Moveset moves = Movesets.Of(d);
            if (plan.moves != "" || plan.special != "" || plan.quirk != "" || plan.parts.Count > 0)
            {
                d.Tagline = moves.Summary;
                d.Tip = moves.Special.Advice + ".";
            }
            return d;
        }

        // ---------------------------------------------------------------- how hard it is

        /// <summary>From 1, about RIVET, to 10, about SOVEREIGN: what it deals out, what it can take, and how clever it is.</summary>
        public static float Difficulty(RobotDef d) => Hold(1f + (Rate(d) - 5.3f) / 2.75f * 9f, 1f, 10f);

        static float Rate(RobotDef d)
        {
            Moveset m = Movesets.Of(d);
            bool plate = false;
            foreach (PartSpec p in d.Parts) plate |= Workshop.SlotOf(p) == Workshop.Plate;
            double deals = d.Damage / ((d.AttackMin + d.AttackMax) * 0.5 + d.Windup) * (1.0 + 0.12 * (m.Longest - 1)) * Math.Sqrt(0.8 / d.Windup)
                           + d.Damage * m.Special.Power * Math.Min(2, m.Special.Hits) / ((m.Special.Every + m.Special.EveryMax) * 0.5);
            double takes = d.Hp / Math.Pow(d.OpenTime, 0.7) * (1.0 + 0.5 * d.Slip + 0.3 * d.Counter + (plate ? 0.1 : 0.0)) * Math.Pow(d.ChargeSize, 0.3);
            return (float)(Math.Log(deals * takes) + 0.4 * d.Feint + (d.Smart ? 0.3 : 0.0));
        }

        /// <summary>The fighter on the ladder that's about as hard: "LIKE FURNACE".</summary>
        public static string About(RobotDef d)
        {
            if (Rate(d) > Rate(Roster.All[Roster.All.Length - 1]) + 0.3f) return "HARDER THAN " + Roster.All[Roster.All.Length - 1].Name;
            float mine = Rate(d), near = float.MaxValue;
            string who = "";
            foreach (RobotDef r in Roster.All)
            {
                float off = Math.Abs(Rate(r) - mine);
                if (off >= near) continue;
                near = off;
                who = r.Name;
            }
            return "LIKE " + who;
        }

        // ---------------------------------------------------------------- in words

        /// <summary>The one defence that answers a special.</summary>
        public static string AnswerOf(SpecialMove s)
        {
            switch (s.Right)
            {
                case Answer.BlockHigh: return "block high with both hands";
                case Answer.BlockLow: return "block low with both hands";
                case Answer.BlockLate: return "block high, at the last moment";
                case Answer.Lean: return "lean to either side";
                case Answer.LeanAway: return "lean away from that fist";
                case Answer.Duck: return "duck";
                case Answer.Step: return "step out of its way";
                case Answer.HitBody: return "uppercut its body first";
                case Answer.HoldStill: return "don't punch";
                default: return "defend as usual";
            }
        }

        public static string SpecialLine(string fighter)
        {
            switch (fighter)
            {
                case "RIVET": return "A fist raised over its head, then brought down";
                case "AUROCH": return "Two stamps, then a charge with both fists";
                case "FURNACE": return "It breathes in, then blasts your body";
                case "KESTREL": return "Wings out, then a dive from far away";
                case "STILETTO": return "One long punch between your gloves";
                case "CADENCE": return "Four clicks, then both fists come down";
                case "CYCLONE": return "Its fists wind up for four hooks in a row";
                case "BULWARK": return "Both arms go up, then slam shut";
                case "VESPER": return "Its lights go out, and it waits for a punch";
                case "SOVEREIGN": return "A blow that breaks a guard already up";
                default: return "";
            }
        }

        public static string QuirkLine(string fighter)
        {
            switch (fighter)
            {
                case "RIVET": return "Same punches, same order. It knocks its gloves together before a body blow";
                case "AUROCH": return "Three to the head running, and it drops its guard and swings";
                case "FURNACE": return "Every seventh punch, it stops to vent";
                case "KESTREL": return "Every second hit it lands, it stops to pose";
                case "STILETTO": return "It jabs straight back when it sways off a punch";
                case "CADENCE": return "A perfect block leaves it wide open";
                case "CYCLONE": return "Two misses running make it dizzy";
                case "BULWARK": return "Two clean ones to the head, and it bares its ribs";
                case "VESPER": return "It swings at the side you last punched from";
                case "SOVEREIGN": return "It throws back the punch you just landed";
                default: return "";
            }
        }

        public static readonly string[] Tempers = { "TOUGHNESS", "SPEED", "AGGRESSION", "SPECIAL RATE" };
        public static readonly string[] TemperLines =
        {
            "How much it takes to put it down", "How long you get to read a punch", "How long it waits between attacks", "How often it throws its special"
        };
        static readonly string[][] stepNames =
        {
            new[] { "FRAIL", "LIGHT", "AS BUILT", "TOUGH", "VERY TOUGH" }, new[] { "SLOW", "STEADY", "AS BUILT", "QUICK", "VERY QUICK" },
            new[] { "PATIENT", "CALM", "AS BUILT", "PUSHY", "RELENTLESS" }, new[] { "RARE", "SELDOM", "AS BUILT", "OFTEN", "ALL THE TIME" }
        };
        public static string[] StepNames(int temper) => stepNames[temper];

        public static int TemperOf(RobotPlan p, int temper) => temper == 0 ? p.toughness : temper == 1 ? p.speed : temper == 2 ? p.aggression : p.specials;

        public static void SetTemper(RobotPlan p, int temper, int v)
        {
            v = Hold(v);
            if (temper == 0) p.toughness = v;
            else if (temper == 1) p.speed = v;
            else if (temper == 2) p.aggression = v;
            else p.specials = v;
        }

        // ---------------------------------------------------------------- one at random

        static readonly string[] words = { "GANTRY", "BALLAST", "TINDER", "PISTON", "HARROW", "CINDER", "TURNPIKE", "SHACKLE", "THRESHER", "DRAWBAR", "GIMBAL", "TREADLE" };

        public static RobotPlan Random(Func<int, int> roll)
        {
            string Any() => Roster.All[roll(Roster.All.Length)].Name;
            var p = new RobotPlan { name = words[roll(words.Length)], @base = Any(), moves = Any(), special = Any(), quirk = Any() };
            for (int i = 0; i < Tempers.Length; i++) SetTemper(p, i, roll(3) - 1);
            return Mix(Clean(p), true, roll);
        }

        /// <summary>The same opponent in other robots' parts. pairs gives a left and right the same.</summary>
        public static RobotPlan Mix(RobotPlan plan, bool pairs, Func<int, int> roll, Func<string, List<string>> donorsFor = null)
        {
            var picks = new Dictionary<string, string>();
            return Slots.Rebuilt(plan, slot =>
            {
                string twin = Slots.TwinOf(slot);
                if (pairs && twin != null && picks.TryGetValue(twin, out string same)) return same;
                List<string> donors = (donorsFor ?? Slots.DonorsFor)(slot);
                return picks[slot] = donors[roll(donors.Count)];
            });
        }

        /// <summary>The same way of fighting and the same parts, whatever order they're written in and whatever it's called.</summary>
        public static bool Same(RobotPlan a, RobotPlan b)
        {
            if (a.@base != b.@base) return false;
            foreach (Trait t in Traits.All) if (Traits.On(a, t) != Traits.On(b, t)) return false;
            foreach (string slot in Slots.All) if (Slots.On(a, slot) != Slots.On(b, slot)) return false;
            return true;
        }
    }
}
