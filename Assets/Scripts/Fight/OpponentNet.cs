using UnityEngine;

namespace ScrapJockey
{
    /// <summary>Where a robot the server is moving should be this frame.</summary>
    public struct NetView
    {
        public Vector3 At, Other;          // on the canvas: it, and whoever it's boxing
        public FighterView View;
        public NetPunch Punch;             // what it's throwing, or null
        public float Into, Wind;           // seconds into it, and how long until it lands from its start
        public Spot Open, Beside;
        public float OpenLeft, OpenLong;
        public int Chain;
    }

    /// <summary>
    /// The robot across the ring when a person is in it (RSB-T56): the server says where it is and what it's doing, and this
    /// acts it out on the same rig, with none of the thinking.
    /// </summary>
    public sealed partial class Opponent
    {
        /// <summary>Moved by the server; the AI is off.</summary>
        public bool Driven { get; private set; }
        NetView net;
        NetPunch thrown;
        bool shown;

        public void Drive(RobotDef def)
        {
            Setup(def);
            Driven = true;
            shown = false;
            thrown = null;
            MaxHp = Hp = Fighter.MaxHp;
        }

        /// <summary>Which cameras see it: from its own eyes, a robot isn't in the picture.</summary>
        public void Layer(int layer)
        {
            foreach (Part p in parts) p.Go.layer = layer;
        }

        public void LetGo()
        {
            Layer(0);
            Driven = false;
            thrown = null;
        }

        public void Follow(NetView v)
        {
            net = v;
            if (shown) return;
            shown = true;
            Place(1000f);
            ComputeRig(0f, true);
        }

        // Its own right hand is on the left of whoever faces it, so the rig's side is the other one of its pilot's.
        bool NetHigh(int s) => s == 1 ? net.View.High0 : net.View.High1;
        bool NetLow(int s) => s == 1 ? net.View.Low0 : net.View.Low1;

        void Place(float dt)
        {
            if (State == St.Down || State == St.KO || State == St.Rising) return;
            transform.position = net.At;
            Vector3 to = net.Other - net.At;
            if (to.sqrMagnitude < 1e-4f) return;
            Quaternion face = Quaternion.Euler(0f, Mathf.Atan2(-to.x, -to.z) * Mathf.Rad2Deg, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, face, 420f * dt);
        }

        void NetTick(float dt)
        {
            if (!shown) return;
            FighterView v = net.View;
            Hp = v.Hp;
            Charge.Show(v.Charge);
            Place(dt);
            slipLeft = 0f;
            slipTarget = -v.Lean * 0.42f;
            if (State == St.KO || State == St.Victory) return;
            if (v.Down)
            {
                if (State != St.Down) KnockDown();
                return;
            }
            if (State == St.Down) { Rise(0f); return; }
            if (State == St.Assembling || State == St.Rising)
            {
                foreach (Part p in parts) if (!p.Lost && p.Mode != 0) return;
                SetState(St.Idle);
            }

            Chain = net.Chain;
            NetPunch a = net.Punch;
            if (a != null)
            {
                float strike = Mathf.Min(a.Strike, net.Wind), windup = net.Wind - strike;
                if (thrown != a)
                {
                    thrown = a;
                    Current = new Attack
                    {
                        Kind = a.Type == PunchType.Straight ? AttackKind.Jab : a.Type == PunchType.Hook ? AttackKind.Hook : AttackKind.Body,
                        Side = 1 - a.Side, Windup = windup, StrikeTime = strike
                    };
                    SetState(St.Windup);
                }
                if (net.Into < windup)
                {
                    if (State != St.Windup) SetState(St.Windup);
                    StateTime = Mathf.Max(0f, net.Into);
                }
                else if (net.Into < net.Wind)
                {
                    if (State != St.Strike)
                    {
                        strikeFrom = rig.Fist[Current.Side];
                        strikeFromOther = rig.Fist[1 - Current.Side];
                        strikeAim = net.Other + Vector3.up * PlayerRig.CamBase.y;
                        SetState(St.Strike);
                        AudioHub.I.Play(Sfx.Whoosh, 0.45f);
                    }
                    StateTime = net.Into - windup;
                }
                else if (State != St.Recover) SetState(St.Recover);
                return;
            }
            thrown = null;
            if (net.Open != Spot.None)
            {
                open = net.Open;
                beside = net.Beside;
                armOut = Openings.ArmOut(open, beside);
                openLeft = net.OpenLeft;
                openLen = Mathf.Max(net.OpenLong, 0.1f);
                if (State != St.Opened) SetState(St.Opened);
            }
            else if (v.Stunned) { if (State != St.Stagger) SetState(St.Stagger); }
            else if (State != St.Idle) SetState(St.Idle);
        }

        /// <summary>A punch has arrived at it: how it takes it, nothing more.</summary>
        public void Struck(BoutEvent e, bool high)
        {
            float side = e.Side == 0 ? 1f : -1f;
            switch (e.Result)
            {
                case PunchResult.Blocked:
                    Flash(Anchor.Fist0, 0.8f);
                    Flash(Anchor.Fist1, 0.8f);
                    kickTorsoVel += new Vector3(0f, 0f, 0.3f);
                    return;
                case PunchResult.Hit:
                case PunchResult.Counter:
                case PunchResult.Opening:
                    break;
                default: return;
            }
            float k = Mathf.Clamp(0.5f + e.Damage * 0.12f, 0.5f, 1.8f);
            if (e.Type == PunchType.Hook) kickHeadVel += new Vector3(side * 1.3f, 0.15f, 0.7f) * k;
            else if (high) kickHeadVel += new Vector3(side * 0.5f, 0.35f, 1.6f) * k;
            else kickTorsoVel += new Vector3(side * 0.2f, 0.25f, 1f) * k;
            Flash(high ? Anchor.Head : Anchor.Torso, 1.6f);
            if (!high) Flash(Anchor.Pelvis, 1f);
            if (e.Broke) kickTorsoVel += new Vector3(0f, 0.3f, 2.2f);
        }
    }
}
