using System;
using System.Collections.Generic;

namespace ScrapFighter
{
    /// <summary>
    /// One robot being changed (RSB-T74): what it is now, the steps that made it, and the file it lives in. The game's workshop
    /// saves after every step and Robot Studio when it's told to; everything else about a change is decided here, once. Plans
    /// handed in or out are never altered, only replaced. Not thread-safe.
    /// </summary>
    public sealed class EditSession
    {
        public enum Outcome { Saved, Exists, Failed }

        const int MostSteps = 200;

        struct Done
        {
            public string Label;
            public RobotPlan Before;
        }

        readonly RobotStore store;
        readonly List<Done> undo = new List<Done>(), redo = new List<Done>();
        RobotPlan saved;

        public EditSession(RobotStore store)
        {
            this.store = store;
            Open(StartOf(Roster.All[0].Name), null);
        }

        public RobotPlan Plan { get; private set; }
        /// <summary>The name it was opened or last saved under; null when it has no file.</summary>
        public string File { get; private set; }
        public bool Dirty => saved == null || Plan.name != saved.name || !Designs.Same(Plan, saved);
        /// <summary>What undoing would take back, such as "FURNACE's fists"; null when there's nothing.</summary>
        public string UndoLabel => undo.Count > 0 ? undo[undo.Count - 1].Label : null;
        public string RedoLabel => redo.Count > 0 ? redo[redo.Count - 1].Label : null;

        // ---------------------------------------------------------------- which robot

        /// <summary>A fighter as it stands, under a free name.</summary>
        public RobotPlan StartOf(string fighter) => new RobotPlan { name = store.FreeName(fighter), @base = fighter };

        /// <summary>A random one, under a free name.</summary>
        public RobotPlan StartOf(Func<int, int> roll)
        {
            RobotPlan p = Designs.Random(roll);
            p.name = store.FreeName(p.name);
            return p;
        }

        /// <summary>Puts a robot on the bench, with nothing to undo.</summary>
        public void Open(RobotPlan plan, string file)
        {
            Plan = saved = plan;
            File = file;
            undo.Clear();
            redo.Clear();
        }

        /// <summary>Its file is gone: what's here is the only copy, so it counts as unsaved.</summary>
        public void Orphan()
        {
            File = null;
            saved = null;
        }

        // ---------------------------------------------------------------- changing it. Each is one step, and false when it changes nothing

        /// <summary>Fits a fighter's part, or takes the part off (""). Nothing happens when the fighter has none for the slot.</summary>
        public bool SetPart(string slot, bool both, string fighter)
        {
            if (Array.IndexOf(Slots.All, slot) < 0 || (fighter != "" && !Slots.Makes(fighter, slot))) return false;
            string what = NameOf(slot, both);
            return Do(fighter == "" ? "removing the " + what : fighter + "'s " + what, Slots.With(Plan, slot, both, fighter));
        }

        public bool ResetPart(string slot, bool both) =>
            Array.IndexOf(Slots.All, slot) >= 0 && Do("the original " + NameOf(slot, both), Slots.With(Plan, slot, both, Slots.Own(Plan.@base, slot)));

        public bool SetTrait(Trait t, string choice) =>
            Traits.ChoicesFor(t).Contains(choice) && Do("the " + Traits.LabelOf(t).ToLowerInvariant() + " change", Traits.With(Plan, t, choice));

        /// <summary>Everything the base's own again: its parts, or how it fights.</summary>
        public bool ResetParts() => Do("the reassembly", Stock(Plan));

        public bool ResetTraits()
        {
            RobotPlan p = Plan;
            foreach (Trait t in Traits.All) p = Traits.With(p, t, Traits.Own(p, t));
            return Do("its own way of fighting", p);
        }

        public bool Strip() => Do("stripping it", Slots.Rebuilt(Plan, _ => ""));
        public bool Mix(bool pairs, Func<int, int> roll) => Do("the random parts", Designs.Mix(Plan, pairs, roll));

        /// <summary>The answer is why the name won't do, or null. The file follows when it's next saved.</summary>
        public string Rename(string name)
        {
            name = RobotStore.Tidy(name);
            string problem = RobotStore.NameProblem(name);
            if (problem != null) return problem;
            RobotPlan p = Designs.Copy(Plan);
            p.name = name;
            Do("the rename", p);
            return null;
        }

        /// <summary>A robot back in its base's own parts.</summary>
        public static RobotPlan Stock(RobotPlan plan) => Slots.Rebuilt(plan, slot => Slots.Own(plan.@base, slot));

        /// <summary>"left bicep", or "biceps" for the pair.</summary>
        static string NameOf(string slot, bool both) => (both ? Slots.LabelOf(PartStats.StemOf(slot)) : Workshop.LabelOf(slot)).ToLowerInvariant();

        bool Do(string label, RobotPlan next)
        {
            if (next.name == Plan.name && Designs.Same(next, Plan)) return false;
            undo.Add(new Done { Label = label, Before = Plan });
            if (undo.Count > MostSteps) undo.RemoveAt(0);
            redo.Clear();
            Plan = next;
            return true;
        }

        /// <summary>Takes a step back; the answer is which, or null when there is none.</summary>
        public string Undo() => Step(undo, redo);
        public string Redo() => Step(redo, undo);

        string Step(List<Done> from, List<Done> to)
        {
            if (from.Count == 0) return null;
            Done d = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            to.Add(new Done { Label = d.Label, Before = Plan });
            Plan = d.Before;
            return d.Label;
        }

        // ---------------------------------------------------------------- saving

        /// <summary>
        /// Saves it under its name. Another robot already there is only replaced when asked. After a rename the file under the old
        /// name goes, once the new one is safely written. problem says what went wrong, and is null when nothing did.
        /// </summary>
        public Outcome Save(bool overwrite, out string problem)
        {
            string name = Plan.name, old = File;
            problem = RobotStore.NameProblem(name);
            if (problem != null) return Outcome.Failed;
            if (name != old && !overwrite && store.Taken(name))
            {
                problem = "You already have a " + name;
                return Outcome.Exists;
            }
            problem = store.Save(Plan);
            if (problem != null) return Outcome.Failed;
            File = name;
            saved = Plan;
            RobotFile before = old == null || old == name ? null : store.Find(old);
            if (before != null && store.Delete(before) != null) problem = "The old file, " + old + ", couldn't be deleted";
            return Outcome.Saved;
        }
    }
}
