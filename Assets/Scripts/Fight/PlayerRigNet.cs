using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The pilot's side of an online bout (RSB-T56). Feet and leans answer at once, on the rules the server has, and are drawn
    /// back to where it says they are; health, battery and what a punch did are only ever the server's. At ringside
    /// (RSB-T57) there's no pilot, and the camera watches both robots.
    /// </summary>
    public sealed partial class PlayerRig
    {
        /// <summary>The server is keeping this bout.</summary>
        public bool Driven { get; private set; }
        /// <summary>A menu is up: hands off the controls.</summary>
        public bool Idle { get; set; }
        bool ringside;
        Action<PilotInput> send;
        FighterView netView;
        Vector3 netAt, lookA, lookB;
        Opponent eyes;                     // whose view it is from ringside, or null for the apron
        const int OwnLayer = 30;
        List<NetPunch> netPunches;
        double netNow;
        readonly NetPunch[] netHand = new NetPunch[2];
        readonly float[] pressed = new float[2];       // a hand drawn back before the server has said so

        public void Drive(Action<PilotInput> hands)
        {
            Driven = true;
            ringside = false;
            send = hands;
            netPunches = null;
            netAt = stance;
            netHand[0] = netHand[1] = null;
            netView = new FighterView { Hp = MaxHp, Charge = 1f, Balance = 1f };
        }

        public void Ringside()
        {
            Driven = ringside = true;
            send = null;
            lookA = new Vector3(-1.35f, 0f, -0.35f);
            lookB = new Vector3(1.35f, 0f, -0.35f);
            ShowPilot(false);
        }

        public void LetGo()
        {
            if (ringside) ShowPilot(true);
            See(null);
            Driven = ringside = Idle = false;
            Controls = false;
            send = null;
            rushOn = false;
            foreach (Fist f in fists) f.Cock = 0f;
        }

        public void Follow(FighterView v, Vector3 at, List<NetPunch> punches, double now)
        {
            netView = v;
            netAt = new Vector3(at.x, stance.y, at.z);
            netPunches = punches;
            netNow = now;
        }

        /// <summary>From ringside: where the two of them are.</summary>
        public void Look(Vector3 a, Vector3 b)
        {
            lookA = a;
            lookB = b;
        }

        /// <summary>Looks out of one robot's head, or null for the ringside camera.</summary>
        public void See(Opponent from)
        {
            if (eyes != null) eyes.Layer(0);
            eyes = from;
            if (eyes != null) eyes.Layer(OwnLayer);
            Cam.cullingMask = eyes != null ? ~(1 << OwnLayer) : ~0;
        }

        void NetTick(float dt)
        {
            if (ringside) { RingsideCamera(dt); return; }
            PilotInput raw = Idle ? default : Autoplay ? Bot.Next(dt, this) : GameInput.I != null ? GameInput.I.Pilot : default;
            MashPressed = raw.AnyPunch;
            bool live = Controls && !Down;
            if (live) feet.Fill(ref raw, Range, dt);
            send?.Invoke(raw);
            PilotInput inp = live ? raw : default;

            if (netView.Down != Down)
            {
                if (netView.Down) KnockDown();
                else GetUp(0f);
            }
            Hp = netView.Hp;
            Rush = netView.Rush;
            rushOn = netView.Rushing;
            Charge.Show(netView.Charge);
            BestCombo = Mathf.Max(BestCombo, Combo);
            if (stun > 0f) stun -= dt;
            daze = Mathf.MoveTowards(daze, 0f, dt * 0.09f * Stats.Clear);

            body.Tick(dt);
            Footwork(inp, dt);
            Body(inp, dt);
            Feet.Tick(dt, inp.Move.sqrMagnitude > 0.04f);
            Vector3 off = netAt - stance;
            stance = off.magnitude > 0.9f ? netAt : stance + off * (1f - Mathf.Exp(-dt * (inp.Move.sqrMagnitude > 0.01f ? 3f : 9f)));

            arms.Begin();
            for (int s = 0; s < 2; s++)
            {
                Fist f = fists[s];
                bool busy = NetFist(s, f, live, inp, dt);
                bool can = live && stun <= 0f && !busy && f.S == FS.Idle;
                Cover(f, s, can, inp, dt);
                TickFist(s, f, dt);
            }
            PoseArms();
            CameraBits(dt);
        }

        /// <summary>Winds the hand up and lets it go so it lands on the server's tick. True while it's committed.</summary>
        bool NetFist(int s, Fist f, bool live, PilotInput inp, float dt)
        {
            NetPunch p = null;
            if (netPunches != null)
                foreach (NetPunch any in netPunches)
                    if (any.Side == s && any.Lands > netNow && any.Start <= netNow + 1 && (p == null || any.Lands < p.Lands)) p = any;
            bool asks = live && stun <= 0f && (inp.Straight(s) || inp.Hook(s) || inp.Upper(s));
            if (asks && p == null && f.S == FS.Idle) pressed[s] = 0.35f;
            pressed[s] = p != null || !live || stun > 0f ? 0f : Mathf.Max(0f, pressed[s] - dt);

            if (p == null)
            {
                netHand[s] = null;
                // It answers the button now; the news that it counts is still on its way.
                f.Cock = Mathf.MoveTowards(f.Cock, pressed[s] > 0f ? 0.6f : 0f, dt * (pressed[s] > 0f ? 5f : 8f));
                return pressed[s] > 0f;
            }
            if (netHand[s] != p)
            {
                netHand[s] = p;
                Thrown++;
                if (!p.Rush)
                {
                    f.Load = body.LoadFor(s, p.Type, DuckAmount, Lean);
                    body.Recoil(s, p.Type);
                    Feet.Turn(s, p.Type);
                }
                f.Type = p.Type;
                f.Result = PunchResult.Ignored;
                if (f.S != FS.Out) f.S = FS.Idle;
            }
            float left = (float)((p.Lands - netNow) / 60.0), wind = (float)((p.Lands - p.Start) / 60.0);
            if (left > p.Strike)
            {
                f.S = FS.Idle;
                f.Cock = Mathf.Max(f.Cock, Mathf.Clamp01(1f - (left - p.Strike) / Mathf.Max(0.05f, wind - p.Strike)));
                return true;
            }
            if (f.S != FS.Out) AudioHub.I.Play(Sfx.Whoosh, 0.6f, p.Type == PunchType.Straight ? 1.15f : p.Type == PunchType.Hook ? 0.9f : 1f);
            f.S = FS.Out;
            f.OutTime = p.Strike;
            f.T0 = Mathf.Max(0f, p.Strike - left - dt);
            f.Cock = Mathf.MoveTowards(f.Cock, 0f, dt * 8f);
            return true;
        }

        /// <summary>What the server says a punch of the pilot's came to.</summary>
        public void NetLanded(BoutEvent e, Opponent op)
        {
            Fist f = fists[e.Side];
            f.Result = e.Result;
            bool high = e.Type != PunchType.Upper || e.Spot == Spot.Chin;
            Vector3 at = op == null ? f.T.position + f.T.forward * 0.12f : Vector3.MoveTowards(high ? op.HeadPos : op.TorsoPos, Cam.transform.position, 0.3f);
            switch (e.Result)
            {
                case PunchResult.Hit:
                case PunchResult.Counter:
                case PunchResult.Opening:
                    Landed++;
                    if (e.Result == PunchResult.Opening) { Feet.Plant(); Hud.Popup(Openings.NameOf(e.Spot) + (e.Chain > 1 ? "  X" + e.Chain : "") + "!"); }
                    if (e.Result == PunchResult.Counter) Hud.Popup("COUNTER!");
                    if (!string.IsNullOrEmpty(e.Text)) { Hud.Popup(e.Text + "!"); AudioHub.I.Play(Sfx.Ready, 0.55f, 1.2f); }
                    else if (e.Heavy && e.Result == PunchResult.Hit) Hud.Popup("POWER " + Punches.NameOf(e.Side, e.Type) + "!");
                    AudioHub.I.Play(e.Heavy ? Sfx.HeavyHit : Sfx.Hit, 1f, e.Rush ? 1.25f : 1f + 0.035f * Mathf.Min(Combo, 8));
                    Juice.I.Rumble(e.Heavy ? 0.6f : 0.2f, e.Heavy ? 0.7f : 0.45f, e.Heavy ? 0.16f : 0.08f);
                    Juice.I.Shake(e.Heavy ? 0.05f : 0.025f);
                    Effects.I.Burst(at, e.Heavy ? 26 : 12, e.Heavy ? 4f : 2.6f);
                    AudioHub.I.Crowd(0.75f);
                    if (e.Heavy && !e.Rush) Arena.I.React(e.Result == PunchResult.Counter ? 0.8f : 0.6f, 0.6f);
                    break;
                case PunchResult.Blocked:
                    if (e.Text == Openings.InTheWay) Hud.Popup(e.Text);
                    AudioHub.I.Play(Sfx.Block, 0.8f, 0.85f);
                    Juice.I.Shake(0.012f);
                    Effects.I.Burst(at, 5, 1.4f);
                    if (!e.Rush) Hud.Popup("BLOCKED");
                    break;
                case PunchResult.Missed: if (!e.Rush) Hud.Popup("SLIPPED"); break;
                case PunchResult.Short: if (!e.Rush) Hud.Popup("SHORT"); break;
            }
        }

        /// <summary>What the server says became of a punch at the pilot.</summary>
        public void NetTaken(BoutEvent e)
        {
            int side = 1 - e.Side;             // their left comes from the right of this view
            switch (e.Result)
            {
                case PunchResult.Blocked:
                    Blocks++;
                    AudioHub.I.Play(Sfx.Block, 1f, e.Perfect ? 1.3f : 1f);
                    if (e.Perfect) Hud.Popup("PERFECT BLOCK");
                    Juice.I.Shake(0.025f);
                    Juice.I.Rumble(0.15f, 0.4f, 0.1f);
                    fists[side].Flash = 1.5f;
                    Effects.I.Burst(fists[side].T.position + Cam.transform.forward * 0.1f, 10, 2f);
                    kickZVel -= 0.6f;
                    body.Caught(side);
                    break;
                case PunchResult.Missed:
                    Evades++;
                    AudioHub.I.Play(Sfx.Dodge, 0.9f, 1.2f);
                    Hud.Popup(string.IsNullOrEmpty(e.Text) ? "EVADE" : e.Text);
                    break;
                case PunchResult.Hit:
                case PunchResult.Counter:
                case PunchResult.Opening:
                    TakenHits++;
                    daze = Mathf.Min(0.6f, daze + 0.12f + e.Damage * 0.012f);
                    if (PixelView.I != null) PixelView.I.Knock(Mathf.Clamp01(0.4f + e.Damage * 0.03f));
                    AudioHub.I.Play(Sfx.Hurt);
                    Juice.I.Shake(0.09f + e.Damage * 0.004f);
                    Juice.I.Flash(0.55f);
                    Juice.I.Rumble(0.9f, 0.5f, 0.25f);
                    Feet.Shake(0.5f);
                    kickZVel -= 2.2f;
                    if (!e.Rush) stun = Defence.Rocked;
                    body.Rocked();
                    Effects.I.Burst(Cam.transform.position + Cam.transform.forward * 0.5f + Cam.transform.right * Sx(side) * 0.12f, 24, 3f);
                    if (e.Result == PunchResult.Counter) Hud.Popup("COUNTERED");
                    break;
            }
        }

        void RingsideCamera(float dt)
        {
            if (eyes != null)
            {
                Vector3 to = (eyes.transform.position - lookA).sqrMagnitude < 0.01f ? lookB : lookA, head = eyes.HeadPos;
                Quaternion turn = Quaternion.LookRotation(to + Vector3.up * 1.4f - head, Vector3.up);
                Cam.transform.localPosition = head;
                Cam.transform.localRotation = Quaternion.Slerp(Cam.transform.localRotation, turn, 1f - Mathf.Exp(-dt * 12f));
                return;
            }
            Vector3 mid = (lookA + lookB) * 0.5f, across = Flat(lookB - lookA);
            float apart = across.magnitude;
            Vector3 side = apart > 0.1f ? Vector3.Cross(across / apart, Vector3.up) : Vector3.back;
            if (side.z > 0f) side = -side;
            // Slowly along the apron and back, and far enough off to have both in the picture.
            Quaternion round = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.13f) * 14f, 0f);
            Vector3 want = mid + round * side * (1.35f + apart * 0.72f) + Vector3.up * 1.55f;
            Vector3 was = Cam.transform.localPosition;
            Vector3 pos = (was - want).magnitude > 3f ? want : Vector3.Lerp(was, want, 1f - Mathf.Exp(-dt * 2.5f));
            Cam.transform.localPosition = pos;
            Cam.transform.localRotation = Quaternion.LookRotation(mid + Vector3.up * 1.12f - pos, Vector3.up);
        }
    }
}
