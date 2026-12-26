using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// A pilot that reads the opponent's telegraphs the way a person would (RSB-T2): it picks a defence for each wind-up
    /// pose, holds it through the impact, follows the openings that leaves, and probes between attacks. It plays the -shots self-test and
    /// the title screen's demo bout. Skill is the chance it reads a punch right; Passive makes it stand and take hits.
    /// </summary>
    public sealed class Bot
    {
        public float Skill = 0.85f;
        public bool Passive;
        public float Aggression = 1f;
        /// <summary>How often it goes all in when it can (RSB-T67).</summary>
        public float Greed = 0.35f;

        enum Plan { None, GuardHigh, GuardLow, GuardBoth, Dodge, Duck, GuardBothLow, DodgeAway, Step, HitBody, Still }

        Plan plan;
        bool tracking, willDefend, dodged, tryCounter;
        float react, punchCd, mashCd, lastStateTime;
        Opponent.St lastState;
        Spot seen;
        // The fundamentals (jab, cross, under, left hook, right hook, jab, jab, right uppercut), then the one-two-three-two and
        // the uppercuts (Combos.Code).
        static readonly int[] Drill = { 0, 3, Combos.Under, 1, 4, 0, 0, 5, 0, 3, 1, 3, 2, 5, 2 };
        float duckLeft, stepSide;
        int drill;
        int seenChain;
        bool misread, greedy, hasty;       // hasty: this time it won't notice bait (RSB-T69)

        public void Reset()
        {
            plan = Plan.None;
            tracking = false;
            punchCd = 0.5f;
        }

        /// <summary>For the pictures: hold just this.</summary>
        public PilotInput? Held;

        public PilotInput Next(float dt, PlayerRig rig)
        {
            if (Held.HasValue) return Held.Value;
            var p = new PilotInput();
            Opponent op = Opponent.I;
            if (op == null) return p;

            if (rig.Down)
            {
                mashCd -= dt;
                if (mashCd <= 0f)
                {
                    mashCd = Random.Range(0.06f, 0.1f);
                    if (Random.value < 0.5f) p.Straight0 = true; else p.Straight1 = true;
                }
                return p;
            }

            bool attacking = op.State == Opponent.St.Windup || op.State == Opponent.St.Strike;
            bool fresh = op.State == Opponent.St.Windup && (lastState != Opponent.St.Windup || op.StateTime < lastStateTime);
            if (fresh)
            {
                tracking = true;
                dodged = false;
                willDefend = !Passive && Random.value < Skill;
                react = Random.Range(0.14f, 0.3f);
                plan = Choose(op.Current);
                tryCounter = Random.value < 0.3f;
                stepSide = Random.value < 0.5f ? -1f : 1f;
                if (plan == Plan.Step) react = Random.Range(0.6f, 0.9f);       // feet take longer than hands
                else if (plan == Plan.Still) react = 99f;
                else if (plan == Plan.HitBody) react = Random.Range(0.5f, 0.62f);
                else if (op.Current.Move != null && plan == Plan.Duck) react = 0.45f;   // and it stays down between the swings
            }
            if (!attacking) tracking = false;
            lastState = op.State;
            lastStateTime = op.StateTime;

            Attack a = op.Current;
            if (tracking && willDefend && op.TimeToImpact < react)
            {
                switch (plan)
                {
                    case Plan.GuardHigh: if (a.Side == 0) p.GuardHigh0 = true; else p.GuardHigh1 = true; break;
                    case Plan.GuardLow: if (a.Side == 0) p.GuardLow0 = true; else p.GuardLow1 = true; break;
                    case Plan.GuardBoth: p.GuardHigh0 = p.GuardHigh1 = true; break;
                    case Plan.GuardBothLow: p.GuardLow0 = p.GuardLow1 = true; break;
                    case Plan.Duck: p.Duck = true; break;
                    case Plan.Step: p.Move = new Vector2(stepSide, -0.3f); break;
                    case Plan.HitBody:
                        if (!dodged && !rig.FistBusy(1)) { dodged = true; p.Press(1, PunchType.Upper); }
                        break;
                    case Plan.Still: break;
                    case Plan.DodgeAway:
                        // Out from the fist it's aiming: the other way from the side that's on.
                        if (!dodged && op.TimeToImpact < 0.16f)
                        {
                            dodged = true;
                            if (a.Side == 0) p.LeanRight = true; else p.LeanLeft = true;
                        }
                        break;
                    case Plan.Dodge:
                        if (!dodged && op.TimeToImpact < 0.15f)
                        {
                            dodged = true;
                            // Already leaned one way: roll under to the other (it lands wound for a hook).
                            if (rig.Lean > 0.5f) p.LeanLeft = true;
                            else if (rig.Lean < -0.5f) p.LeanRight = true;
                            else if (Random.value < 0.5f) p.LeanLeft = true; else p.LeanRight = true;
                        }
                        break;
                }
                return p;
            }

            if (Passive) return p;
            // It has seen a special coming (RSB-T37): hands to itself until it's time to answer.
            if (op.Special != null && willDefend) return p;

            // Footwork: step back in when it has drifted out of hook range.
            if (rig.Range > PlayerRig.LongRange - 0.1f) p.Move = new Vector2(0f, 1f);

            punchCd -= dt;
            duckLeft -= dt;
            if (duckLeft > 0f) p.Duck = true;
            if (op.OpenSpot != Spot.None)
            {
                // Read the gap, then hit it with the hand that fits; now and then it reads it wrong.
                if (op.OpenSpot != seen || op.Chain != seenChain)
                {
                    seen = op.OpenSpot;
                    seenChain = op.Chain;
                    punchCd = Random.Range(0.14f, 0.32f);
                    misread = Random.value > Mathf.Lerp(0.7f, 1f, Skill);
                    hasty = Random.value > Skill;
                    greedy = op.AllInSpot != Spot.None && Random.value < Greed;
                }
                if (punchCd > 0f || (op.Baiting && !hasty)) return p;
                int hand = Random.Range(0, 2);
                Spot want = greedy && op.AllInSpot != Spot.None ? op.AllInSpot : op.BesideSpot != Spot.None && Random.value < 0.4f ? op.BesideSpot : seen;
                for (int i = 0; i < 6; i++)
                {
                    int side = (hand + i) % 2;
                    var type = (PunchType)(i / 2);
                    if (Openings.Fits(want, side, type) == misread || rig.FistBusy(side) || op.OnlyHand == 1 - side && !misread) continue;
                    p.Press(side, type);
                    punchCd = 0.35f;
                    return p;
                }
                return p;
            }
            seen = Spot.None;
            if (punchCd > 0f) return p;
            bool open = op.Vulnerable && (op.State != Opponent.St.Windup || (tryCounter && op.StateTime < op.Current.Windup * 0.5f));
            if (!open && op.State != Opponent.St.Idle) return p;

            // Throw what the stance has loaded: a wound lead side gets the left hook, a wound rear side the cross
            // (or the rear hook round a high guard); from neutral, the jab that winds the next one.
            int s;
            PunchType t;
            bool highGuard = op.State == Opponent.St.Idle && op.Guard == Guard.High;
            if (op.Dummy)
            {
                // In the gym: once through every punch, hand about.
                int code = drill % Drill.Length;
                if (Drill[code] == Combos.Under)
                {
                    duckLeft = 0.2f;
                    punchCd = 0.3f;
                    drill++;
                    return p;
                }
                if (rig.FistBusy(Drill[code] / 3)) return p;
                p.Press(Drill[code] / 3, (PunchType)(Drill[code] % 3));
                drill++;
                punchCd = Random.Range(0.3f, 0.45f);
                return p;
            }
            bool toBody = op.PlateOn || (op.State != Opponent.St.Idle && Random.value < 0.3f);
            if (toBody || (highGuard && Mathf.Abs(rig.Coil) < 0.35f))
            {
                // To the body, from whichever side is wound (an uppercut comes up under a high guard).
                s = rig.Coil >= 0f ? 1 : 0;
                t = PunchType.Upper;
            }
            else if (rig.Coil < -0.35f) { s = 0; t = PunchType.Hook; }                              // round any guard
            else if (rig.Coil > 0.35f) { s = 1; t = highGuard ? PunchType.Hook : PunchType.Straight; }
            else { s = 0; t = PunchType.Straight; }                                                 // the jab
            if (rig.FistBusy(s)) return p;
            p.Press(s, t);
            punchCd = (open ? Random.Range(0.12f, 0.22f) : Random.Range(1.2f, 2.6f)) / Mathf.Max(0.2f, Aggression);
            return p;
        }

        static Plan Choose(Attack a)
        {
            float r = Random.value;
            switch (a.Right)
            {
                case Answer.BlockHigh:
                case Answer.BlockLate: return Plan.GuardBoth;
                case Answer.BlockLow: return Plan.GuardBothLow;
                case Answer.Lean: return Plan.Dodge;
                case Answer.LeanAway: return Plan.DodgeAway;
                case Answer.Duck: return Plan.Duck;
                case Answer.Step: return Plan.Step;
                case Answer.HitBody: return Plan.HitBody;
                case Answer.HoldStill: return Plan.Still;
            }
            switch (a.Kind)
            {
                case AttackKind.Jab: return r < 0.65f ? Plan.GuardHigh : Plan.Dodge;
                case AttackKind.Hook: return r < 0.6f ? Plan.GuardHigh : Plan.Duck;
                case AttackKind.Upper: return r < 0.7f ? Plan.Dodge : Plan.GuardBoth;
                default: return r < 0.65f ? Plan.GuardLow : Plan.Dodge;
            }
        }
    }
}
