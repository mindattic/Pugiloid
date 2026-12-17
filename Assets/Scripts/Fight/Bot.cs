using UnityEngine;

namespace ServoBout
{
    /// <summary>
    /// A pilot that reads the opponent's telegraphs the way a person would (RSB-T2): it picks a defence for each wind-up
    /// pose, holds it through the impact, and punches the open zone between attacks. It plays the -shots self-test and
    /// the title screen's demo bout. Skill is the chance it reads a punch right; Passive makes it stand and take hits.
    /// </summary>
    public sealed class Bot
    {
        public float Skill = 0.85f;
        public bool Passive;
        public float Aggression = 1f;

        enum Plan { None, GuardHigh, GuardLow, GuardBoth, Dodge, Duck }

        Plan plan;
        bool tracking, willDefend, dodged, tryCounter;
        float react, punchCd, mashCd, lastStateTime;
        Opponent.St lastState;
        int side;

        public void Reset()
        {
            plan = Plan.None;
            tracking = false;
            punchCd = 0.5f;
        }

        public PilotInput Next(float dt, PlayerRig rig)
        {
            var p = new PilotInput();
            Opponent op = Opponent.I;
            if (op == null) return p;

            if (rig.Down)
            {
                mashCd -= dt;
                if (mashCd <= 0f)
                {
                    mashCd = Random.Range(0.06f, 0.1f);
                    if (Random.value < 0.5f) p.PunchHigh0 = true; else p.PunchHigh1 = true;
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
                    case Plan.Duck: p.Duck = true; break;
                    case Plan.Dodge:
                        if (!dodged && op.TimeToImpact < 0.15f)
                        {
                            dodged = true;
                            if (Random.value < 0.5f) p.DodgeLeft = true; else p.DodgeRight = true;
                        }
                        break;
                }
                return p;
            }

            if (Passive) return p;
            punchCd -= dt;
            if (punchCd > 0f || rig.FistBusy(side)) return p;
            bool open = op.Vulnerable && (op.State != Opponent.St.Windup || (tryCounter && op.StateTime < op.Current.Windup * 0.5f));
            if (!open && op.State != Opponent.St.Idle) return p;

            bool high;
            if (op.PlateOn) high = false;
            else if (op.State == Opponent.St.Idle) high = op.Guard != Guard.High;
            else high = Random.value < 0.6f;
            if (side == 0) { if (high) p.PunchHigh0 = true; else p.PunchLow0 = true; }
            else { if (high) p.PunchHigh1 = true; else p.PunchLow1 = true; }
            side = 1 - side;
            punchCd = (open ? Random.Range(0.12f, 0.22f) : Random.Range(0.35f, 0.75f)) / Mathf.Max(0.2f, Aggression);
            return p;
        }

        static Plan Choose(Attack a)
        {
            float r = Random.value;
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
