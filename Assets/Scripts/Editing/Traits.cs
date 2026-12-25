using System;
using System.Collections.Generic;

namespace ScrapFighter
{
    /// <summary>The ways an opponent can be told to fight. The last four are its temper, in Designs' order.</summary>
    public enum Trait { None, Moves, Special, Quirk, Toughness, Speed, Aggression, SpecialRate }

    /// <summary>
    /// How an opponent fights, a row at a time, for both editors (RSB-T74): what can be chosen, what's chosen now and what each
    /// choice means. A choice is a fighter's name, or for a temper its step as a number.
    /// </summary>
    public static class Traits
    {
        public static readonly Trait[] All = { Trait.Moves, Trait.Special, Trait.Quirk, Trait.Toughness, Trait.Speed, Trait.Aggression, Trait.SpecialRate };

        public static bool IsTemper(Trait t) => t >= Trait.Toughness;
        static int Temper(Trait t) => t - Trait.Toughness;

        public static string LabelOf(Trait t) => IsTemper(t) ? Designs.Tempers[Temper(t)] : t.ToString().ToUpperInvariant();

        /// <summary>What it changes, in a few words.</summary>
        public static string JobOf(Trait t)
        {
            switch (t)
            {
                case Trait.Moves: return "What it throws, and to what rhythm";
                case Trait.Special: return "Its big punch, with one right answer";
                case Trait.Quirk: return "The habit that gives it away";
                default: return IsTemper(t) ? Designs.TemperLines[Temper(t)] : "";
            }
        }

        public static List<string> ChoicesFor(Trait t)
        {
            var list = new List<string>();
            if (IsTemper(t)) for (int i = -Designs.Steps; i <= Designs.Steps; i++) list.Add(i.ToString());
            else if (t != Trait.None) foreach (RobotDef d in Roster.All) list.Add(d.Name);
            return list;
        }

        public static string On(RobotPlan p, Trait t)
        {
            switch (t)
            {
                case Trait.None: return null;
                case Trait.Moves: return Designs.MovesOf(p);
                case Trait.Special: return Designs.SpecialOf(p);
                case Trait.Quirk: return Designs.QuirkOf(p);
                default: return Designs.TemperOf(p, Temper(t)).ToString();
            }
        }

        /// <summary>What it is when nobody has changed it.</summary>
        public static string Own(RobotPlan p, Trait t) => IsTemper(t) ? "0" : p.@base;

        /// <summary>A copy of a robot with one of them changed.</summary>
        public static RobotPlan With(RobotPlan plan, Trait t, string choice)
        {
            RobotPlan p = Designs.Copy(plan);
            string who = choice == p.@base ? "" : choice;
            if (t == Trait.Moves) p.moves = who;
            else if (t == Trait.Special) p.special = who;
            else if (t == Trait.Quirk) p.quirk = who;
            else if (IsTemper(t)) Designs.SetTemper(p, Temper(t), int.Parse(choice));
            return p;
        }

        /// <summary>What a choice is called.</summary>
        public static string NameOf(Trait t, string choice)
        {
            if (IsTemper(t)) return Designs.StepNames(Temper(t))[int.Parse(choice) + Designs.Steps];
            if (t == Trait.Special) return Movesets.For(choice).Special.Name;
            if (t == Trait.Quirk) return Movesets.For(choice).Quirk.Name;
            return choice;
        }

        /// <summary>What a choice does.</summary>
        public static string LineOf(Trait t, string choice)
        {
            if (t == Trait.Moves) return Movesets.For(choice).Summary;
            return t == Trait.Special ? Designs.SpecialLine(choice) : t == Trait.Quirk ? Designs.QuirkLine(choice) : "";
        }

        /// <summary>The defence that answers it; only a special has one.</summary>
        public static string AnswerTo(Trait t, string choice) => t == Trait.Special ? Designs.AnswerOf(Movesets.For(choice).Special) : "";
    }
}
