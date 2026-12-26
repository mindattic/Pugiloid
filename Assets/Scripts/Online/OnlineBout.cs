using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>A punch the server has announced, on this screen's clock (server ticks).</summary>
    public sealed class NetPunch
    {
        public int Id, Side;
        public PunchType Type;
        public double Start, Lands;
        public bool Rush;
        /// <summary>How long the fist is on its way, once it leaves.</summary>
        public float Strike => Rush ? 0.06f : 0.12f;
    }

    /// <summary>
    /// A bout the server is refereeing, as this screen shows it (RSB-T56). For a fighter it's the ring out of their own robot's
    /// eyes; for somebody watching (RSB-T57) both robots from ringside, a second late. Nothing is decided here: snapshots say
    /// where everyone is, events say what happened, and each punch is drawn to land on the tick the server gave for this
    /// screen. Only the pilot's own feet and leans go ahead of the server, and are brought back to where it has them.
    /// </summary>
    public sealed class OnlineBout
    {
        struct Snap
        {
            public int K, Clock, Round;
            public BoutPhase Phase;
            public FighterView A, B;
            public FighterView Of(int seat) => seat == 0 ? A : B;
        }

        const float Middle = -0.35f;           // the ring's centre, down its length
        const int Blows = 10;                  // in a rush, a tenth of a second apart
        const float RushGap = 6f;
        const float ResultFor = 9f;

        public readonly bool Watching;
        public bool Over { get; private set; }
        public bool Finished { get; private set; }

        NetClient net;
        readonly int me;
        readonly string[] names, robots;
        readonly Opponent[] rigs = new Opponent[2];
        readonly Opponent second;              // the other robot at ringside
        readonly List<Snap> snaps = new List<Snap>();
        readonly List<BoutEvent> due = new List<BoutEvent>();
        readonly List<NetPunch>[] punches = { new List<NetPunch>(), new List<NetPunch>() };
        readonly Spot[] open = new Spot[2], beside = new Spot[2];
        readonly double[] openFrom = new double[2], openUntil = new double[2];
        readonly int[] chain = new int[2];
        double late = 6, now;
        int count, shownRound, winner = -1;
        string how = "";
        float overAt, heldAt, started;
        BoutPhase phase = BoutPhase.Intro;

        public OnlineBout(NetClient line, RobotPlan a, RobotPlan b, string nameA, string nameB, int seat)
        {
            net = line;
            me = seat;
            Watching = seat < 0;
            names = new[] { nameA, nameB };
            robots = new[] { a.name, b.name };
            started = Time.unscaledTime;

            Gym.I.Stop();
            Match.I.Stop();
            Effects.I.Clear();
            Hud.ClearTransient();
            RobotPlan[] plans = { a, b };
            PlayerRig pl = PlayerRig.I;
            pl.Autoplay = Game.I.Autoplays;
            pl.Bot.Skill = 0.8f;
            pl.PowerScale = 1f;
            pl.ResetForBout();
            if (Watching)
            {
                second = new GameObject("Opponent2").AddComponent<Opponent>();
                second.transform.SetParent(Opponent.I.transform.parent, false);
                rigs[0] = Opponent.I;
                rigs[1] = second;
                pl.Ringside();
            }
            else
            {
                rigs[1 - me] = Opponent.I;
                pl.Equip(plans[me]);
                pl.Drive(p => { if (net != null) NetHands.Send(net, p); });
            }
            for (int s = 0; s < 2; s++)
            {
                if (rigs[s] == null) continue;
                RobotDef d = Workshop.Make(plans[s]);
                rigs[s].Drive(d);
                float mark = s == 0 ? -Bout.Mark : Bout.Mark;
                rigs[s].Follow(new NetView { At = World(0f, mark), Other = World(0f, -mark), View = new FighterView { Hp = Fighter.MaxHp, Charge = 1f, Balance = 1f } });
                rigs[s].Assemble();
            }
            Match.I.Follow(Match.Ph.Intro, 1, Bout.RoundLength, 0, 0f, 0, 0);
            AudioHub.I.House = 1f;
            Arena.I.Fill(0.8f, 0);
            Ringside.I.Open("");
            int left = Watching ? 0 : me;
            Hud.Names(Title(left), Title(1 - left));
            Hud.Banner(names[left] + "  V  " + names[1 - left], robots[left] + "  AGAINST  " + robots[1 - left], 2.8f);
            AudioHub.I.PlayMusic(rigs[Watching ? 1 : 1 - me].Def.Music);
            AudioHub.I.Crowd(0.55f);
        }

        public Opponent Rig(int seat) => rigs[seat];

        string Title(int s) => names[s] + "  " + robots[s];

        /// <summary>The line dropped and this is the new one (RSB-T58).</summary>
        public void Use(NetClient line) => net = line;

        public void Close()
        {
            Hud.Names(null, null);
            Hud.ClearTransient();
            Match.I.Stop();
            PlayerRig.I.LetGo();
            PlayerRig.I.ResetForBout();
            foreach (Opponent o in rigs)
            {
                if (o == null) continue;
                o.LetGo();
                o.Hide();
            }
            if (second != null) UnityEngine.Object.Destroy(second.gameObject);
            Effects.I.Clear();
            AudioHub.I.PlayMusic(3);
        }

        int view = -1;
        /// <summary>From ringside: round the apron, the left corner's eyes and the right's.</summary>
        public void Switch(int by)
        {
            view = (view + 1 + by + 3) % 3 - 1;
            PlayerRig.I.See(view < 0 ? null : rigs[view]);
        }

        public void Skip()
        {
            if (Over && Time.unscaledTime - overAt > 1.2f) Finished = true;
        }

        // ---------------------------------------------------------------- what the server says

        public void Snapshot(Message m)
        {
            Message[] f = m.List("f");
            if (f.Length < 2 || !FighterView.Read(f[0], out FighterView a) || !FighterView.Read(f[1], out FighterView b)) return;
            var s = new Snap { K = m.Int("k"), Clock = m.Int("c"), Round = m.Int("r", 1), Phase = (BoutPhase)m.Int("p"), A = a, B = b };
            if (snaps.Count > 0 && s.K <= snaps[snaps.Count - 1].K) return;
            snaps.Add(s);
            if (snaps.Count > 120) snaps.RemoveAt(0);
            if (!Watching || !net.ClockReady) return;
            // How far behind the news reaches ringside: up at once, down slowly.
            double behind = net.ServerTick - s.K + 3;
            late = behind > late ? behind : late + (behind - late) * 0.01;
        }

        public void Event(Message m)
        {
            BoutEvent e = Protocol.ReadEvent(m);
            if (e.What != BoutNews.Throw) { due.Add(e); return; }
            if (e.By < 0 || e.By > 1) return;
            for (int i = 0; i < (e.Rush ? Blows : 1); i++)
                punches[e.By].Add(new NetPunch
                {
                    Id = e.Id, Side = i % 2 == 0 ? e.Side : 1 - e.Side, Type = e.Type, Rush = e.Rush, Start = e.OnBy, Lands = e.OnBy + e.Wind + i * RushGap
                });
            if (e.Rush) AudioHub.I.Play(Sfx.Rush);
            else if (e.By != me) AudioHub.I.Play(Sfx.Chirp, 0.7f, e.Type == PunchType.Straight ? 1.2f : e.Type == PunchType.Hook ? 0.95f : 0.75f);
            if (e.Rush) Hud.Callout(e.By == me ? "RUSH!" : Watching ? names[e.By] + " RUSHES!" : "COVER UP!");
        }

        // ---------------------------------------------------------------- per frame

        public void Tick(bool menu)
        {
            PlayerRig.I.Controls = !menu && phase == BoutPhase.Fight && !Over;
            PlayerRig.I.Idle = menu;
            if (Over && Time.unscaledTime - overAt > ResultFor) Finished = true;
            if (net == null || !net.ClockReady || net.State != NetClient.Line.Open) return;
            double tick = net.ServerTick;
            now = Watching ? tick - late : tick;
            due.Sort((a, b) => a.OnBy.CompareTo(b.OnBy));
            while (due.Count > 0 && due[0].OnBy <= now)
            {
                BoutEvent e = due[0];
                due.RemoveAt(0);
                Happen(e);
            }
            if (snaps.Count == 0) return;
            double seen = Watching ? now : tick - Mathf.Max(net.View, 4);
            while (snaps.Count > 2 && snaps[1].K <= seen) snaps.RemoveAt(0);
            Snap from = snaps[0], to = snaps.Count > 1 && from.K <= seen ? snaps[1] : from;
            float u = to.K > from.K ? Mathf.Clamp01((float)((seen - from.K) / (to.K - from.K))) : 0f;
            // The clock and the pilot's own state are the newest there is.
            Snap late_ = snaps[snaps.Count - 1], at = Watching ? to : late_;
            if (at.Phase != phase) Turn(at.Phase, at.Round);

            foreach (List<NetPunch> all in punches) all.RemoveAll(p => p.Lands + 16 < now);
            for (int s = 0; s < 2; s++)
            {
                if (rigs[s] == null) continue;
                FighterView a = from.Of(s), b = to.Of(s), oa = from.Of(1 - s), ob = to.Of(1 - s);
                Vector3 other = Watching ? World(Mathf.Lerp(oa.X, ob.X, u), Mathf.Lerp(oa.Z, ob.Z, u)) : Flat(PlayerRig.I.HeadBase);
                b.Lean = Mathf.Lerp(a.Lean, b.Lean, u);
                b.Duck = Mathf.Lerp(a.Duck, b.Duck, u);
                b.Tall = Mathf.Lerp(a.Tall, b.Tall, u);
                NetPunch p = Next(s);
                float left = open[s] == Spot.None ? 0f : (float)((openUntil[s] - now) / 60.0);
                rigs[s].Follow(new NetView
                {
                    At = World(Mathf.Lerp(a.X, b.X, u), Mathf.Lerp(a.Z, b.Z, u)), Other = other, View = b,
                    Punch = p, Into = p != null ? (float)((now - p.Start) / 60.0) : 0f, Wind = p != null ? (float)((p.Lands - p.Start) / 60.0) : 0f,
                    Open = left > 0f ? open[s] : Spot.None, Beside = left > 0f ? beside[s] : Spot.None, OpenLeft = left, OpenLong = (float)((openUntil[s] - openFrom[s]) / 60.0), Chain = chain[s]
                });
            }
            if (Watching) PlayerRig.I.Look(rigs[0].transform.position, rigs[1].transform.position);
            else PlayerRig.I.Follow(late_.Of(me), World(late_.Of(me).X, late_.Of(me).Z), punches[me], now);

            int left_ = Watching ? 0 : me;
            FighterView mineV = at.Of(left_), theirs = at.Of(1 - left_);
            Match.Ph ph = at.Phase == BoutPhase.Intro ? Match.Ph.Intro : at.Phase == BoutPhase.Fight ? Match.Ph.Fight : at.Phase == BoutPhase.Down ? (mineV.Down ? Match.Ph.PlayerDown : Match.Ph.OppDown)
                          : at.Phase == BoutPhase.RoundEnd ? Match.Ph.RoundEnd : at.Phase == BoutPhase.Result ? Match.Ph.Result : Match.Ph.RoundCall;
            Match.I.Follow(ph, at.Round, at.Clock / 60f, count, mineV.Rising, mineV.Knockdowns, theirs.Knockdowns);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>The server's ring in ours. A fighter is always at the near end; from ringside the corners are left and right.</summary>
        Vector3 World(float x, float z) => Watching ? new Vector3(z, 0f, Middle - x) : me == 0 ? new Vector3(x, 0f, z + Middle) : new Vector3(-x, 0f, Middle - z);

        /// <summary>The punch a fighter is busy with: the first that hasn't landed and come home.</summary>
        NetPunch Next(int s)
        {
            NetPunch best = null;
            foreach (NetPunch p in punches[s])
                if (p.Lands + (p.Rush ? 1 : 10) > now && p.Start <= now && (best == null || p.Lands < best.Lands)) best = p;
            return best;
        }

        void Turn(BoutPhase p, int round)
        {
            BoutPhase was = phase;
            phase = p;
            heldAt = Time.unscaledTime;
            switch (p)
            {
                case BoutPhase.Ready:
                    count = 0;
                    if (round != shownRound) Hud.Banner("ROUND " + round, round == Bout.Rounds ? "FINAL ROUND" : "", 1.3f);
                    shownRound = round;
                    break;
                case BoutPhase.Fight:
                    AudioHub.I.Play(Sfx.Bell);
                    if (was != BoutPhase.Held) Hud.Callout("BOX!");
                    break;
                case BoutPhase.RoundEnd:
                    AudioHub.I.Play(Sfx.Bell);
                    Hud.Banner("END OF ROUND " + round, "", 2.4f);
                    break;
            }
            if (p == BoutPhase.Fight || p == BoutPhase.Down || p == BoutPhase.Held) return;
            punches[0].Clear();
            punches[1].Clear();
            open[0] = open[1] = Spot.None;
        }

        void Happen(BoutEvent e)
        {
            if (e.By > 1 || e.By < -1) return;
            switch (e.What)
            {
                case BoutNews.Cut:
                    if (e.By >= 0) punches[e.By].RemoveAll(p => p.Id == e.Id && p.Lands > now);
                    break;
                case BoutNews.Blow: Landed(e); break;
                case BoutNews.Open:
                    if (e.By < 0) break;
                    open[e.By] = e.Spot;
                    beside[e.By] = e.Beside;
                    openFrom[e.By] = Math.Max(e.OnBy, now - 6);
                    openUntil[e.By] = e.Until;
                    chain[e.By] = e.Chain;
                    if (e.By == me) Hud.Popup("YOU'RE OPEN!");
                    break;
                case BoutNews.Cover:
                    if (e.By >= 0) { open[e.By] = Spot.None; chain[e.By] = 0; }
                    break;
                case BoutNews.RushReady:
                    if (e.By == me) { AudioHub.I.Play(Sfx.Ready); Hud.Popup("RUSH READY"); }
                    break;
                case BoutNews.Down:
                    AudioHub.I.Crowd(1f);
                    Hud.Callout(e.By == me ? "DOWN!" : "KNOCKDOWN!");
                    count = 0;
                    break;
                case BoutNews.Count:
                    count = e.Number;
                    AudioHub.I.Play(Sfx.Count);
                    break;
                case BoutNews.Up: count = 0; break;
                case BoutNews.End: End(e); break;
            }
        }

        void Landed(BoutEvent e)
        {
            if (e.By < 0) return;
            Opponent at = rigs[1 - e.By], by = rigs[e.By];
            bool high = e.Type != PunchType.Upper || e.Spot == Spot.Chin && e.Result == PunchResult.Opening;
            if (at != null) at.Struck(e, high);
            if (e.By == me) PlayerRig.I.NetLanded(e, at);
            else if (1 - e.By == me) PlayerRig.I.NetTaken(e);
            else
            {
                // At ringside every blow is heard the same.
                bool hit = e.Result == PunchResult.Hit || e.Result == PunchResult.Counter || e.Result == PunchResult.Opening;
                if (hit) AudioHub.I.Play(e.Heavy ? Sfx.HeavyHit : Sfx.Hit, 0.9f);
                else if (e.Result == PunchResult.Blocked) AudioHub.I.Play(Sfx.Block, 0.8f);
                else if (e.Result == PunchResult.Missed) AudioHub.I.Play(Sfx.Dodge, 0.7f);
                if (hit) Effects.I.Burst(high ? at.HeadPos : at.TorsoPos, e.Heavy ? 26 : 12, e.Heavy ? 4f : 2.6f);
                if (hit && e.Heavy) { AudioHub.I.Crowd(0.9f); Arena.I.React(0.7f, 0.5f); }
                if (hit && !e.Rush) Hud.Popup(names[e.By] + ": " + (e.Result == PunchResult.Counter ? "COUNTER " : "") + (string.IsNullOrEmpty(e.Text) ? Punches.NameOf(e.Side, e.Type) : e.Text));
            }
            if (e.Broke) { Hud.Callout("BREAK!"); AudioHub.I.Play(Sfx.Armor, 0.9f, 0.6f); }
        }

        void End(BoutEvent e)
        {
            if (Over) return;
            Over = true;
            Hud.ClearTransient();
            overAt = Time.unscaledTime;
            winner = e.Number;
            how = e.Text ?? "";
            bool out_ = how.Contains("K.O.");
            for (int s = 0; s < 2; s++)
            {
                if (rigs[s] == null || winner < 0) continue;
                if (s == winner) rigs[s].Celebrate();
                else if (out_) rigs[s].KnockOut();
            }
            AudioHub.I.Crowd(1f);
            AudioHub.I.Play(!Watching && winner == 1 - me ? Sfx.Lose : Sfx.Fanfare);
        }

        // ---------------------------------------------------------------- over the HUD

        static bool Blink(float rate) => Mathf.Repeat(Time.unscaledTime * rate, 1f) < 0.6f;

        public void Draw()
        {
            float W = Ui.Width;
            if (Over)
            {
                Ui.Band(190f, 230f, 0.82f);
                Ui.Text(new Rect(0f, 200f, W, 90f), winner < 0 ? "A DRAW" : how, 78, Pal.Bright);
                string who = winner < 0 ? "NOBODY COULD SPLIT THEM" : Watching ? names[winner] + " WINS" : winner == me ? "YOU WIN" : "YOU LOSE";
                Ui.Text(new Rect(0f, 294f, W, 50f), who, 40, Blink(3f) ? Pal.Bright : Pal.Mid);
                PlayerRig pl = PlayerRig.I;
                if (!Watching)
                    Ui.Text(new Rect(0f, 346f, W, 28f), "LANDED " + pl.Landed + "/" + pl.Thrown + "    BLOCKS " + pl.Blocks + "    EVADES " + pl.Evades + "    BEST COMBO " + pl.BestCombo, 19, Pal.Mid);
                if (Time.unscaledTime - overAt > 1.2f) Ui.Text(new Rect(0f, 382f, W, 28f), "ENTER  BACK TO THE ROOM", 18, Blink(2.5f) ? Pal.Bright : Pal.Dark);
                return;
            }
            if (phase == BoutPhase.Held && snaps.Count > 0)
            {
                int gone = Mathf.Max(0, Mathf.CeilToInt(Bout.HeldAtOnce - (Time.unscaledTime - heldAt)));
                Ui.Band(250f, 130f, 0.85f);
                Ui.Text(new Rect(0f, 262f, W, 50f), Watching ? "A LINE HAS DROPPED" : names[1 - me] + "'S LINE DROPPED", 36, Pal.Bright);
                Ui.Text(new Rect(0f, 318f, W, 40f), "THE BOUT WAITS   " + gone, 26, Pal.Mid);
            }
            else if (Watching && Time.unscaledTime - started > 3f) Ui.Text(new Rect(0f, 690f, W, 24f), (view < 0 ? "RINGSIDE" : names[view] + "'S VIEW") + "   LEFT / RIGHT  CHANGE VIEW   ESC  LEAVE", 15, Pal.Mid);
            if (!Watching && net != null && net.Slow) Ui.Text(new Rect(W - 324f, 104f, 300f, 24f), "SLOW LINE", 16, Blink(2f) ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
        }
    }
}
