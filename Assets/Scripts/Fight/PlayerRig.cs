using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The pilot's side of the ring (RSB-T2, RSB-T10). The camera is the robot's head; in front of it are its two
    /// arms, each built from separate pieces (fist, forearm, upper arm) on one skeleton from the hips up, with a strip of
    /// chest plate below. Each hand throws a straight (jab / cross), a hook and an uppercut to the body, or blocks.
    ///
    /// Power comes from stance, not from the button. The body carries two numbers: coil (the hips and shoulders
    /// turned, +1 rear hand loaded, -1 lead hand loaded) and weight (-1 back on the rear foot, +1 forward over the
    /// lead). Every punch is powered by the coil and weight it starts from, and leaves the body somewhere new:
    /// a jab turns the shoulders and loads the cross; a cross unwinds through, loads the left hook and carries the
    /// weight forward, off centre; a left hook pivots back onto the rear foot and loads a twisting cross. Leaning
    /// or shifting weight onto a side loads that side; leaning the other way from a lean rolls under, and a roll
    /// lands fully loaded on the side it ends on. Footwork sets the range: a straight reaches furthest, a hook or an
    /// uppercut needs to be close, and in close a straight is jammed. Blocks and evasions charge the Rush meter;
    /// full, the next punch becomes a ten-hit flurry.
    ///
    /// On top of that sits balance (RSB-T18, see Feet): the average of how far each punch turned the feet. Punches
    /// landed in a row build a combo, and its bonus is worth as much as the balance it's thrown on. A punch pressed
    /// early waits for the feet to plant, so a combination can be played ahead of the hands.
    /// </summary>
    public sealed partial class PlayerRig : MonoBehaviour
    {
        public static PlayerRig I { get; private set; }

        /// <summary>The head's starting point, facing the opponent at the centre of the ring.</summary>
        public static readonly Vector3 CamBase = new Vector3(0f, 1.72f, -2.7f);

        const float QueueTime = 0.3f;
        public const float CloseRange = Punches.Close, LongRange = Punches.Long;

        public Camera Cam { get; private set; }
        public float Hp { get; private set; } = 100f;
        public float MaxHp => 100f;
        public float Rush { get; private set; }
        public bool RushReady => Rush >= 1f;
        public bool Rushing => rushOn;
        public bool Down { get; private set; }
        /// <summary>Set by the match: false between rounds, in menus and during counts.</summary>
        public bool Controls { get; set; }
        public bool Autoplay { get; set; }
        public Bot Bot { get; } = new Bot();
        /// <summary>What this bout's combinations have made the purse worth (RSB-T129).</summary>
        public ComboPay Pay { get; } = new ComboPay();
        readonly AutoFeet feet = new AutoFeet();
        public bool MashPressed { get; private set; }
        /// <summary>Punch damage multiplier; the self-test raises it to keep the run short.</summary>
        public float PowerScale { get; set; } = 1f;

        public int Thrown { get; private set; }
        public int Landed { get; private set; }
        public int Blocks { get; private set; }
        /// <summary>Blocks caught at the last moment (RSB-T86).</summary>
        public int Perfects { get; private set; }
        public int Evades { get; private set; }
        public int TakenHits { get; private set; }
        /// <summary>What has got through this bout, for the corner after a loss (RSB-T71).</summary>
        public Postmortem Post { get; } = new Postmortem();

        /// <summary>What it took this bout to the head and to the body, in whole bars of health (RSB-T84).</summary>
        public float TakenHigh { get; private set; }
        public float TakenLow { get; private set; }

        /// <summary>What the parts on the pilot's robot are worth (RSB-T34).</summary>
        public RobotStats Stats { get; private set; } = RobotStats.Even;
        public Feet Feet { get; } = new Feet();
        public Charge Charge { get; } = new Charge();
        /// <summary>How punch drunk the pilot is, 0..1 (RSB-T40): the wear so far, and the last few hits still ringing.
        /// Not at all with half the health or more left (RSB-T100).</summary>
        public float Drunk => Hp >= MaxHp * 0.5f ? 0f : Mathf.Clamp01(0.85f * Mathf.Pow(1f - 2f * Hp / MaxHp, 0.9f) + daze);
        float daze;
        public float Balance => Feet.Balance;
        /// <summary>Punches landed in a row, each within reach of the last.</summary>
        public int Combo => Driven ? netView.Combo : run.Count;
        public int BestCombo { get; private set; }
        /// <summary>What the combo adds to the next punch at the balance held now (0.32 = +32%).</summary>
        public float ComboBonus => Driven ? ComboRun.BonusFor(netView.Combo, Balance) : run.Bonus(Balance);
        /// <summary>The balance held over every punch thrown this bout.</summary>
        public float AverageBalance => balanceCount > 0 ? balanceSum / balanceCount : 1f;
        /// <summary>The gym keeps the Rush meter out of its lessons.</summary>
        public bool NoRush { get; set; }
        /// <summary>Raised as each punch arrives, whatever it did.</summary>
        public event Action<PunchReport> Punched;

        /// <summary>-1 lead (left) hand loaded .. +1 rear (right) hand loaded.</summary>
        public float Coil => body.Coil;
        /// <summary>-1 back on the rear foot .. +1 forward over the lead foot.</summary>
        public float Weight => body.Weight;
        public float Lean => sway.Lean;
        public bool OffBalance => Feet.OffBalance;
        public bool Loaded(int side) => body.Loaded(side);
        public bool Ducking => sway.Ducking;
        /// <summary>Slipped off the line: the head is well out to one side (and not mid-roll, which counts as ducking).</summary>
        public bool Evading => sway.Evading;
        public float DuckAmount => sway.DuckAmount;
        /// <summary>The head's resting point in the world (no lean, crouch or knock): where a punch is aimed.</summary>
        public Vector3 HeadBase => stance;
        public float Range => Opponent.I != null ? Flat(Opponent.I.transform.position - stance).magnitude : 2.7f;
        public string RangeName => Range < CloseRange ? "CLOSE" : Range > LongRange ? "LONG" : "MID";

        enum FS { Idle, Out, Hold, Back }

        sealed class Fist
        {
            public Transform T, Fore, Upper;
            public MetalPart R, RFore, RUpper;
            public float GuardFor;         // how long this hand has been up
            public string From = Garage.Stock, ForeFrom = Garage.Stock;     // whose fist and forearm these are
            public float Size = 1f, Thick = 1f;
            public FS S;
            public float T0, Cock, OutTime;    // Cock: how far an online wind-up has drawn it back; OutTime: how long that punch flies
            public PunchType Type;
            public float Load, Balance, Combo, Behind;
            public bool Resolved;
            public PunchResult Result;
            public Vector3 Pos;
            public Quaternion Rot;
            public bool GuardHigh, GuardLow;
            public bool Caught;           // the answer to a hook caught on the phone (RSB-T134)
            public bool Outside;          // a hook off a roll under to its own side (RSB-T123)
            public float Aside;           // knocked aside: how much longer it takes to come home (RSB-T120)
            public bool Phone;                    // the block is the quick one, glove to the ear (RSB-T130)
            public float ToEar;                   // how far the glove has gone from the guard to there
            public float Asked, Deep, Level;      // its block: how deep is asked for, how deep it has got, and how high (RSB-T106)
            public float Flash, Out;       // Out: how far into its punch it is, 0..1
        }

        readonly Fist[] fists = new Fist[2];
        Vector3 stance = CamBase;
        // The rules every fighter shares (RSB-T42): the coil and weight, the leans and the run of landed punches.
        readonly Stance body = new Stance();
        readonly Sway sway = new Sway();
        readonly ComboRun run = new ComboRun();
        readonly HeadMotion head = new HeadMotion();
        float stepPhase;
        float stun, kickZ, kickZVel, downBlend;
        int rushLeft;
        bool rushOn;
        PunchType rushType;
        float rushNext;
        int rushSide;
        float balanceSum;
        int balanceCount, queuedSide;
        PunchType queuedType;
        float queueLeft;

        static float Sx(int s) => s == 0 ? -1f : 1f;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Awake()
        {
            I = this;
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(transform, false);
            Cam = camGo.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Color.black;
            Cam.fieldOfView = 58f;
            Cam.nearClipPlane = 0.05f;
            Cam.farClipPlane = 60f;
            Cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();

            for (int s = 0; s < 2; s++)
            {
                string n = s == 0 ? "Left" : "Right";
                GameObject go = Piece(n + "Fist", camGo.transform);
                go.transform.localScale = Vector3.one * GloveScale;
                GameObject fore = Piece(n + "Forearm", camGo.transform);
                GameObject upper = Piece(n + "UpperArm", camGo.transform);
                float side = Sx(s);
                fists[s] = new Fist
                {
                    T = go.transform, R = MetalPart.Add(go, Shape(m => Gauntlet.Fist(m, side))),
                    Fore = fore.transform, RFore = MetalPart.Add(fore, Shape(m => Gauntlet.Forearm(m, side, PilotArms.ForeLength))),
                    Upper = upper.transform, RUpper = MetalPart.Add(upper, Shape(m => Gauntlet.UpperArm(m, side, PilotArms.UpperLength)))
                };
                fists[s].Pos = RestPose(s, fists[s], out fists[s].Rot);
            }
            PoseArms();
            PlaceCamera(0f);
        }

        static GameObject Piece(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        const float GloveScale = 0.86f;
        readonly PilotArms arms = new PilotArms();

        /// <summary>
        /// Puts the pilot in a robot (RSB-T34): its parts' stats, and its own fists and forearms in the view. No plan is the
        /// stock machine, which the title's demo and the filmed runs use. stats is what it comes to in its role and the state it's
        /// in (RSB-T84); left out, as online, only its parts count.
        /// </summary>
        public void Equip(RobotPlan robot, RobotStats? stats = null)
        {
            Stats = stats ?? PartStats.Of(robot);
            Charge.Fit(Stats.Charge);
            Feet.Forgiveness = Stats.Balance;
            Feet.Quickness = Stats.Speed;
            for (int s = 0; s < 2; s++)
            {
                Fist f = fists[s];
                float side = Sx(s);
                // The robot's own left is side 1; the pilot's left hand is 0.
                string fist = robot != null ? PartStats.DonorOf(robot, "Fist" + (1 - s)) : Garage.Stock;
                string fore = robot != null ? PartStats.DonorOf(robot, "Fore" + (1 - s)) : Garage.Stock;
                Build b = Workshop.Fighter(fist)?.Build, a = Workshop.Fighter(fore)?.Build;
                // Half as big a difference as across the ring: a siege fist this close would fill the view.
                f.Size = b != null ? 1f + (b.Fist - 1f) * 0.45f : 1f;
                f.Thick = a != null ? 1f + (a.Arm - 1f) * 0.45f : 1f;
                f.T.localScale = Vector3.one * (GloveScale * f.Size);
                if (f.From != fist) f.R.Show(Worn("fist", fist, s, b, m => Gauntlet.Fist(m, side)));
                if (f.ForeFrom != fore) {
                    // The upper arm is painted to go with the forearm.
                    f.RFore.Show(Worn("fore", fore, s, a, m => Gauntlet.Forearm(m, side, PilotArms.ForeLength)));
                    f.RUpper.Show(Worn("upper", fore, s, a, m => Gauntlet.UpperArm(m, side, PilotArms.UpperLength)));
                }
                f.From = fist;
                f.ForeFrom = fore;
            }
        }

        // Each fighter's gauntlets are built the first time they're worn.
        static readonly Dictionary<string, MetalBuilder> worn = new Dictionary<string, MetalBuilder>();

        static MetalBuilder Worn(string piece, string from, int s, Build paint, System.Action<MetalBuilder> build)
        {
            string key = piece + s + from;
            if (worn.TryGetValue(key, out MetalBuilder m)) return m;
            Gauntlet.Paint(from == Garage.Stock ? null : paint);
            m = worn[key] = Shape(build);
            Gauntlet.Paint(null);
            return m;
        }

        static MetalBuilder Shape(System.Action<MetalBuilder> build)
        {
            var m = new MetalBuilder();
            build(m);
            return m;
        }

        // ---------------------------------------------------------------- the match calls these

        public void ResetForBout()
        {
            Pay.Reset();
            Hp = MaxHp;
            Rush = 0f;
            daze = 0f;
            Charge.Reset();
            Down = false;
            downBlend = 0f;
            rushLeft = 0;
            rushOn = false;
            stun = 0f;
            Thrown = Landed = Blocks = Perfects = Evades = TakenHits = BestCombo = balanceCount = 0;
            balanceSum = 0f;
            TakenHigh = TakenLow = 0f;
            NoRush = false;
            Post.Reset();
            ResetPosition();
            Bot.Reset();
        }

        /// <summary>Back to the starting mark and a neutral stance (each round starts from the centre).</summary>
        public void ResetPosition()
        {
            stance = CamBase;
            body.Reset();
            sway.Reset();
            for (int s = 0; s < 2; s++) fists[s].S = FS.Idle;
            Feet.Reset();
            head.Reset();
            run.End();
            queueLeft = 0f;
        }

        /// <summary>For the pictures: that much health left.</summary>
        public void ShowHealth(float share) => Hp = MaxHp * share;
        public void HealBetweenRounds(float fraction) => Hp = Mathf.Min(MaxHp, Hp + (MaxHp - Hp) * fraction);

        /// <summary>Damage wears off, painfully slowly (RSB-T103).</summary>
        public void Mend(float dt) => Hp = Mathf.Min(MaxHp, Hp + MaxHp * Fighter.Mend * dt);

        public void KnockDown()
        {
            Down = true;
            rushLeft = 0;
            rushOn = false;
            sway.LetGo();
            run.End();
            queueLeft = 0f;
            Juice.I.Shake(0.12f);
            Juice.I.Rumble(1f, 0.6f, 0.6f);
            AudioHub.I.Play(Sfx.Crash, 0.8f, 1.2f);
        }

        public void GetUp(float hpFraction)
        {
            Down = false;
            Hp = Mathf.Max(Hp, MaxHp * hpFraction);
            stun = 0.4f;
            Feet.Reset();
        }

        /// <summary>Shows or hides the pilot's arms (the boxer gallery, RSB-T13, pictures the robot alone).</summary>
        public void ShowPilot(bool on)
        {
            foreach (Fist f in fists)
            {
                f.T.gameObject.SetActive(on);
                f.Fore.gameObject.SetActive(on);
                f.Upper.gameObject.SetActive(on);
            }
        }

        public bool GuardHigh(int side) => fists[side].GuardHigh;
        public bool GuardLow(int side) => fists[side].GuardLow;
        public bool FistBusy(int side) => fists[side].S != FS.Idle;

        // ---------------------------------------------------------------- incoming

        /// <param name="aimedAt">Where the punch was aimed when it was thrown: stepping well off that line dodges it.</param>
        public DefenseResult ResolveIncoming(Attack a, Vector3 aimedAt)
        {
            if (Down) return DefenseResult.Evaded;
            if (a.Move != null) return ResolveSpecial(a, aimedAt);
            // What stops which punch is the same for everyone (RSB-T42).
            var p = new Posture
            {
                High0 = GuardHigh(0), High1 = GuardHigh(1), Low0 = GuardLow(0), Low1 = GuardLow(1),
                Slipped = Evading, Ducked = Ducking, Rolling = sway.Rolling, OffBalance = OffBalance,
                Home0 = fists[0].S == FS.Idle && stun <= 0f, Home1 = fists[1].S == FS.Idle && stun <= 0f
            };
            switch (Defence.Judge(a.Kind, a.Side, p, Range, Punches.Reach(a.Kind), Flat(stance - aimedAt).magnitude, out float mult, out string how))
            {
                case DefenseResult.Evaded: return Evade(how);
                case DefenseResult.Blocked: return Block(a);
            }
            // A lean that was only mistimed says so (RSB-T121). A hook follows one whenever it's made.
            if (a.Kind != AttackKind.Hook && sway.Since < 0.8f) Hud.Popup(sway.Since < 0.06f ? "LEANED TOO LATE" : "LEANED TOO EARLY");
            TakeHit(a.Damage * mult, a);
            return DefenseResult.Hit;
        }

        /// <summary>A special has one right answer (RSB-T37), and nothing else helps.</summary>
        DefenseResult ResolveSpecial(Attack a, Vector3 aimedAt)
        {
            if (Did(a.Right, a, aimedAt))
                return a.Right == Answer.BlockHigh || a.Right == Answer.BlockLow || a.Right == Answer.BlockLate ? Block(a) : Evade();
            float mult = OffBalance ? 1.25f : 1f;
            if (a.Right != Answer.None && Did(a.Move.Worst, a, aimedAt)) mult *= 1.33f;
            TakeHit(a.Damage * mult, a);
            return DefenseResult.Hit;
        }

        /// <summary>Whether the pilot is giving that answer as the punch arrives.</summary>
        bool Did(Answer answer, Attack a, Vector3 aimedAt)
        {
            bool high = GuardHigh(0) && GuardHigh(1);
            switch (answer)
            {
                case Answer.BlockHigh: return high;
                case Answer.BlockLow: return GuardLow(0) && GuardLow(1);
                case Answer.BlockLate: return high && Mathf.Max(fists[0].GuardFor, fists[1].GuardFor) < SpecialMove.Fresh;
                case Answer.Lean: return Evading;
                case Answer.LeanAway: return Evading && Lean * Sx(a.Side) < 0f;      // away from the fist that's coming
                case Answer.Duck: return Ducking;
                case Answer.Step: return Flat(stance - aimedAt).magnitude > 0.42f || Range > a.Move.Reach;
                default: return false;
            }
        }

        public bool Perfect { get; private set; }

        DefenseResult Evade(string text = "EVADE")
        {
            Perfect = false;
            Evades++;
            AddRush(Defence.RushEvade);
            Charge.Gain(Charge.Evaded);
            AudioHub.I.Play(Sfx.Dodge, 0.9f, 1.2f);
            Hud.Popup(text);
            if (Match.I != null) Match.I.Note(evaded: true);
            return DefenseResult.Evaded;
        }

        DefenseResult Block(Attack a)
        {
            Blocks++;
            Perfect = fists[a.Side].GuardFor < Defence.PerfectWindow;
            if (Perfect) Perfects++;
            Blocked = Strength(a);
            Hp = Mathf.Min(Hp, Mathf.Max(1f, Hp - a.Damage * Defence.Through(Blocked, Perfect) / Stats.Armour));
            if (Blocked < 0.4f && !Perfect) Hud.Popup("WEAK BLOCK");
            AddRush(Perfect ? Defence.RushPerfect : Defence.RushBlock);
            Charge.Gain(Perfect ? Charge.Perfect : Charge.Blocked);
            AudioHub.I.Play(Sfx.Block, 1f, Perfect ? 1.3f : 1f);
            if (Perfect) Hud.Popup("PERFECT BLOCK");
            Juice.I.Shake(0.025f);
            Juice.I.Rumble(0.15f, 0.4f, 0.1f);
            fists[a.Side].Flash = 1.5f;
            if (a.Kind == AttackKind.Upper) fists[1 - a.Side].Flash = 1.5f;
            if (Effects.I != null) Effects.I.Burst(fists[a.Side].T.position + Cam.transform.forward * 0.1f, 10, 2f);
            kickZVel -= 0.6f;
            // Its arm is still round your glove: the punch thrown now is the one it can't stop (RSB-T134).
            if (a.Move == null && a.Kind == AttackKind.Hook && fists[a.Side].Phone)
            {
                caughtAt = Time.time;
                Catches++;
                Hud.Popup("CAUGHT!  COUNTER");
            }
            // Catch and shoot: the free hand is cocked to answer.
            body.Caught(a.Side);
            return DefenseResult.Blocked;
        }

        void TakeHit(float dmg, Attack a)
        {
            TakenHits++;
            dmg /= Stats.Armour;
            Post.Took(a, Mathf.Min(dmg, Hp));
            if (a.Kind == AttackKind.Body) TakenLow += Mathf.Min(dmg, Hp) / MaxHp;
            else TakenHigh += Mathf.Min(dmg, Hp) / MaxHp;
            bool wasHealthy = Hp > MaxHp * 0.25f;
            Hp = Mathf.Max(0f, Hp - dmg);
            Charge.Drain(a.Kind == AttackKind.Body ? Charge.BodyBlow : Charge.HeadBlow);
            daze = Mathf.Min(0.6f, daze + 0.12f + dmg * 0.012f);
            if (PixelView.I != null) PixelView.I.Knock(Mathf.Clamp01(0.4f + dmg * 0.03f));
            AudioHub.I.Play(Sfx.Hurt);
            // They came to see somebody hit, but it's mostly a wince when it's you.
            float hard = dmg / MaxHp * 7f;
            if (hard >= 0.4f && Arena.I != null) Arena.I.React(hard, 0.25f);
            if (wasHealthy && Hp > 0f && Hp <= MaxHp * 0.25f) AudioHub.I.Play(Sfx.Danger, 0.8f);
            Juice.I.Shake(0.09f + dmg * 0.004f);
            Juice.I.Flash(0.55f);
            Juice.I.HitStop(0.07f);
            Juice.I.Rumble(0.9f, 0.5f, 0.25f);
            run.End();
            Feet.Shake(0.5f);
            queueLeft = 0f;
            kickZVel -= 2.2f;
            stun = Defence.Rocked;
            rushLeft = 0;
            rushOn = false;
            body.Rocked();
            if (Effects.I != null)
                Effects.I.Burst(Cam.transform.position + Cam.transform.forward * 0.5f + Cam.transform.right * Sx(a.Side) * 0.12f, 24, 3f);
            if (Match.I != null) Match.I.Note(playerHit: dmg);
        }

        void AddRush(float amount)
        {
            if (NoRush) return;
            bool was = RushReady;
            Rush = Mathf.Min(1f, Rush + amount);
            if (!was && RushReady) { AudioHub.I.Play(Sfx.Ready); Hud.Popup("RUSH READY"); }
        }

        // ---------------------------------------------------------------- per frame

        void Update()
        {
            float dt = Time.deltaTime;
            if (Driven) { NetTick(dt); return; }
            PilotInput raw = Autoplay ? Bot.Next(dt, this) : (GameInput.I != null ? GameInput.I.Pilot : default);
            MashPressed = raw.AnyPunch;
            // Gate on the pause only: a hit-stop also zeroes timeScale, and presses made during one must not be lost.
            bool live = Controls && !Down && !(Juice.I != null && Juice.I.Paused);
            if (live && !rushOn) feet.Fill(ref raw, Range, dt);
            PilotInput inp = live ? raw : default;

            if (stun > 0f) stun -= dt;
            daze = Mathf.MoveTowards(daze, 0f, dt * 0.09f * Stats.Clear);
            Charge.Tick(dt, fists[0].GuardHigh || fists[0].GuardLow || fists[1].GuardHigh || fists[1].GuardLow);
            body.Tick(dt);

            Footwork(inp, dt);
            Body(inp, dt);
            Feet.Tick(dt, !rushOn && !inp.AutoMove && inp.Move.sqrMagnitude > 0.04f);
            run.Tick(dt);
            if (live && !rushOn) Queue(inp);
            else queueLeft = 0f;

            arms.Begin();
            for (int s = 0; s < 2; s++)
            {
                Fist f = fists[s];
                bool canAct = live && stun <= 0f && !rushOn;
                Cover(f, s, canAct && f.S == FS.Idle && !(queueLeft > 0f && queuedSide == s), inp, dt);

                // The queued punch goes the moment its hand is home and the feet have planted.
                if (canAct && queueLeft > 0f && queuedSide == s && f.S == FS.Idle && f.Deep <= Defence.Out && Feet.Planted)
                {
                    queueLeft = 0f;
                    Throw(s, queuedType);
                }
                TickFist(s, f, dt);
            }
            PoseArms();

            if (rushLeft > 0) TickRush(dt);
            else if (rushOn && fists[0].S == FS.Idle && fists[1].S == FS.Idle) rushOn = false;

            if (queueLeft > 0f) queueLeft -= dt;
            CameraBits(dt);
        }

        /// <summary>
        /// A hand's block. How far the trigger is down is how strong it is and how deep the hand goes; the deeper it is, the longer it
        /// takes to come out and throw, whatever the other hand is doing (RSB-T106).
        /// </summary>
        void Cover(Fist f, int s, bool can, PilotInput inp, float dt)
        {
            f.GuardHigh = can && inp.GuardHigh(s);
            f.GuardLow = can && !f.GuardHigh && inp.GuardLow(s);
            bool up = f.GuardHigh || f.GuardLow;
            f.GuardFor = up ? f.GuardFor + dt : 0f;
            f.Phone = up && (s == 0 ? inp.Phone0 : inp.Phone1);
            // Coming back from the ear it goes the way it went, so it only changes while a block is up.
            if (up) f.ToEar = f.Deep < 0.05f ? (f.Phone ? 1f : 0f) : Mathf.MoveTowards(f.ToEar, f.Phone ? 1f : 0f, dt * 8f);
            f.Asked = up ? inp.Depth(s) : 0f;
            if (up) f.Level = Mathf.Lerp(f.Level, f.GuardLow ? Mathf.Min(inp.Block(s), -0.4f) : inp.Block(s), f.Deep < 0.05f ? 1f : 1f - Mathf.Exp(-dt * 16f));
            f.Deep = Defence.Deeper(f.Deep, f.Asked, dt * Stats.Speed);
        }

        /// <summary>
        /// How strong the block is against that punch: an uppercut splits the hands, so the weaker one counts. Holding the phone is made
        /// for hooks: one of those meets the whole forearm, however quickly the glove went up.
        /// </summary>
        float Strength(Attack a) => a.Kind == AttackKind.Upper || a.Move != null ? Mathf.Min(fists[0].Asked, fists[1].Asked)
                                  : a.Kind == AttackKind.Hook && fists[a.Side].Phone ? 1f : fists[a.Side].Asked;
        /// <summary>How strong the last block was, 0..1.</summary>
        public float Blocked { get; private set; }
        /// <summary>That hand's punch is a hook from outside the other one's shoulder.</summary>
        public bool FromOutside(int side) => fists[side].Outside;

        void CameraBits(float dt)
        {
            float kd = Down ? 1f : 0f;
            downBlend = Mathf.MoveTowards(downBlend, kd, dt * (Down ? 2.2f : 1.4f));
            kickZVel += (-120f * kickZ - 14f * kickZVel) * dt;
            kickZ += kickZVel * dt;
            head.Tick(dt);
            PlaceCamera(dt);
        }

        Vector3 Facing()
        {
            Vector3 to = Opponent.I != null ? Flat(Opponent.I.transform.position - stance) : Vector3.forward;
            return to.sqrMagnitude > 1e-4f ? to.normalized : Vector3.forward;
        }

        /// <summary>The left stick: always in a boxer's step, square to the opponent, inside the ropes.</summary>
        void Footwork(PilotInput inp, float dt)
        {
            Vector2 m = Vector2.ClampMagnitude(inp.Move, 1f);
            if (m.sqrMagnitude < 0.0025f || rushOn) return;
            Vector3 f = Facing(), right = new Vector3(f.z, 0f, -f.x);
            float speed = Fighter.StepSpeed * Stats.Speed * (1f + Stats.Steps) * (OffBalance ? 0.6f : 1f) * (Ducking ? 0.5f : 1f);
            stance += (right * m.x + f * m.y) * speed * dt;
            stance.x = Mathf.Clamp(stance.x, -2.6f, 2.6f);
            stance.z = Mathf.Clamp(stance.z, -3.3f, 2.4f);
            if (Opponent.I != null)
            {
                Vector3 o = Opponent.I.transform.position;
                Vector3 d = Flat(stance - o);
                if (d.magnitude < 1.9f) { d = d.normalized * 1.9f; stance = new Vector3(o.x + d.x, stance.y, o.z + d.z); }
            }
            stepPhase += dt * m.magnitude * 9f;
            body.Step(m.y, dt);
        }

        /// <summary>Leans, rolls, crouch and the stance's drift back to rest.</summary>
        void Body(PilotInput inp, float dt)
        {
            Swayed did = sway.Tick(new SwayInput
            {
                LeanLeft = inp.LeanLeft, LeanRight = inp.LeanRight, LeanLeftHeld = inp.LeanLeftHeld, LeanRightHeld = inp.LeanRightHeld,
                Crouch = Mathf.Max(inp.Duck ? 1f : 0f, Mathf.Clamp01(-inp.Height)), Tall = Mathf.Clamp01(inp.Height),
                Push = inp.Weight, Stepping = inp.Move.sqrMagnitude >= 0.0025f
            }, rushOn, body, Feet, dt);
            if ((did & Swayed.Rolled) != 0) AudioHub.I.Play(Sfx.Dodge, 0.75f, 0.8f);
            if ((did & Swayed.Leaned) != 0) AudioHub.I.Play(Sfx.Dodge, 0.5f);
            if ((did & Swayed.RolledOut) != 0) AudioHub.I.Play(Sfx.Clink, 0.5f, 0.7f);
            if ((did & Swayed.WentUnder) != 0) run.WentUnder();
        }

        // ---------------------------------------------------------------- punching

        /// <summary>
        /// Holds one punch pressed ahead of the hands, so a combination flows without frame-perfect timing. Hammering
        /// punches over one that's still waiting outruns the feet and costs balance.
        /// </summary>
        void Queue(PilotInput inp)
        {
            for (int s = 0; s < 2; s++)
            {
                PunchType t;
                if (inp.Straight(s)) t = PunchType.Straight;
                else if (inp.Hook(s)) t = PunchType.Hook;
                else if (inp.Upper(s)) t = PunchType.Upper;
                else continue;
                if (queueLeft > 0f) Feet.Shake(0.12f);
                queuedSide = s;
                queuedType = t;
                queueLeft = QueueTime;
            }
        }

        /// <summary>How long after catching a hook on the phone a punch still counts as the answer to it, and what it's worth.</summary>
        const float CatchFor = 0.9f, CatchWorth = 1.5f;
        float caughtAt = -9f;
        /// <summary>Hooks caught on the phone.</summary>
        public int Catches { get; private set; }

        void Throw(int s, PunchType t)
        {
            if (RushReady) StartRush(t, s);
            else StartPunch(fists[s], s, t);
        }

        void StartPunch(Fist f, int s, PunchType t)
        {
            f.S = FS.Out;
            f.T0 = 0f;
            f.Type = t;
            f.Outside = t == PunchType.Hook && body.Outside(s);
            f.Caught = Time.time - caughtAt < CatchFor;
            caughtAt = -9f;
            f.Load = body.LoadFor(s, t, DuckAmount, Lean);
            f.Resolved = false;
            body.Recoil(s, t);
            // The turn counts from this punch on: repeating a side costs the repeat, not the punch after it.
            Feet.Turn(s, t);
            f.Balance = Balance;
            f.Behind = Charge.Spend(Charge.CostOf(s, t), f.Balance);
            f.Combo = Mathf.Lerp(0.7f, 1f, f.Balance) * (1f + ComboBonus) * f.Behind;
            balanceSum += f.Balance;
            balanceCount++;
            run.Hold();
            Thrown++;
            AudioHub.I.Play(Sfx.Whoosh, 0.5f + f.Load * 0.2f, t == PunchType.Straight ? 1.15f : t == PunchType.Hook ? 0.9f : 1f);
        }

        void StartRush(PunchType t, int side)
        {
            Rush = 0f;
            run.End();
            rushLeft = 10;
            rushOn = true;
            rushType = t;
            rushSide = side;
            rushNext = 0f;
            AudioHub.I.Play(Sfx.Rush);
            Hud.Callout("RUSH!");
        }

        void TickRush(float dt)
        {
            rushNext -= dt;
            if (rushNext > 0f) return;
            Fist f = fists[rushSide];
            if (f.S != FS.Idle) { rushNext = 0.01f; return; }
            f.S = FS.Out;
            f.T0 = 0f;
            f.Type = rushType;
            f.Load = 1f;
            f.Outside = f.Caught = false;
            f.Resolved = false;
            Thrown++;
            rushLeft--;
            rushSide = 1 - rushSide;
            rushNext = 0.055f;
            AudioHub.I.Play(Sfx.Whoosh, 0.4f, 1.3f);
        }

        void TickFist(int s, Fist f, float dt)
        {
            bool rushing = rushOn;
            const float Swept = 0.38f;
            float outT = rushing ? 0.05f : f.Type == PunchType.Hook ? 0.11f : f.Type == PunchType.Upper ? 0.1f : s == 0 ? 0.075f : 0.09f;
            float holdT = rushing ? 0.01f : Punches.Hold, backT = rushing ? 0.06f : Punches.Back;
            if (!rushing) { outT /= Stats.Speed; holdT /= Stats.Speed; backT /= Stats.Speed; }
            if (Driven) outT = f.OutTime;
            if (f.Aside > 0f && !rushing) backT += Swept;
            Vector3 rest = RestPose(s, f, out Quaternion restRot);
            if (f.Cock > 0f) rest += new Vector3(Sx(s) * (f.Type == PunchType.Hook ? 0.09f : 0.03f), f.Type == PunchType.Upper ? -0.12f : -0.02f, -0.15f) * f.Cock;
            if (stun > 0f) rest += new Vector3(Sx(s) * 0.05f, -0.12f, -0.05f);
            if (Down) rest += new Vector3(Sx(s) * 0.15f, -0.5f, 0f);

            Vector3 target = rest;
            Quaternion rot = restRot;
            f.Out = 0f;
            if (f.S != FS.Idle)
            {
                f.T0 += dt;
                Vector3 hitLocal = PunchTargetLocal(s, f.Type);
                Vector3 ctrl = Vector3.Lerp(rest, hitLocal, 0.5f);
                if (f.Type == PunchType.Hook) ctrl += new Vector3(Sx(s) * 0.35f, 0.05f, -0.05f);
                else if (f.Type == PunchType.Upper) ctrl += new Vector3(0f, -0.3f, -0.05f);
                Quaternion punchRot = PilotArms.Landing(s, f.Type, hitLocal);
                float shape;
                bool going = f.S == FS.Out, coming = f.S == FS.Back;
                switch (f.S)
                {
                    case FS.Out:
                    {
                        float u = Mathf.Clamp01(f.T0 / outT);
                        float e = 1f - (1f - u) * (1f - u);
                        target = Bezier(rest, ctrl, hitLocal, e);
                        rot = Quaternion.Slerp(restRot, punchRot, u);
                        shape = u;
                        if (u >= 1f)
                        {
                            if (Driven) f.Cock = 0f;
                            else Resolve(s, f);
                            f.S = FS.Hold;
                            f.T0 = 0f;
                        }
                        break;
                    }
                    case FS.Hold:
                    {
                        bool bounced = f.Result == PunchResult.Blocked || f.Result == PunchResult.Armor;
                        target = bounced ? Vector3.Lerp(hitLocal, rest, 0.35f) : hitLocal;
                        rot = punchRot;
                        shape = 1f;
                        if (f.T0 >= holdT) { f.S = FS.Back; f.T0 = 0f; }
                        break;
                    }
                    default:
                    {
                        float u = Mathf.Clamp01(f.T0 / backT);
                        target = Vector3.Lerp(hitLocal, rest, u * u * (3f - 2f * u));
                        // Swept out to its own side, and the long way back.
                        if (f.Aside > 0f) target += new Vector3(Sx(s) * 0.5f, -0.12f, 0f) * Mathf.Sin(Mathf.Sqrt(u) * Mathf.PI);
                        rot = Quaternion.Slerp(punchRot, restRot, u);
                        shape = 1f - u;
                        if (u >= 1f) f.S = FS.Idle;
                        break;
                    }
                }
                // The head goes with it. In a flurry the body stays behind the hands, or the view would only shake.
                head.Punch(s, f.Type, going ? shape : 1f, coming ? shape : 1f, rushing ? 0.35f : Mathf.Lerp(0.8f, 1.2f, (f.Load - 0.5f) / 1.1f));
                f.Out = shape;
                arms.Punch(s, f.Type, shape);
                f.Pos = target;
                f.Rot = rot;
            }
            else
            {
                if (f.Cock > 0f) head.Cock(s, f.Type, f.Cock);
                float k = 1f - Mathf.Exp(-dt * 18f);
                f.Pos = Vector3.Lerp(f.Pos, target, k);
                f.Rot = Quaternion.Slerp(f.Rot, rot, k);
            }

            f.Flash = Mathf.MoveTowards(f.Flash, 0f, dt * 5f);
            float glow = RushReady && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? 0.9f : 0f;
            // The loaded hand glows: the stance is telling you which punch is ready.
            if (Loaded(s) && f.S == FS.Idle && !Down) glow = Mathf.Max(glow, 0.25f + 0.2f * Mathf.Sin(Time.time * 9f));
            float tint = 1f + f.Flash + glow;
            f.R.Tint = tint;
            f.RFore.Tint = 1f + f.Flash * 0.5f;
        }

        static Vector3 Bezier(Vector3 a, Vector3 c, Vector3 b, float u)
        {
            float v = 1f - u;
            return v * v * a + 2f * v * u * c + u * u * b;
        }

        /// <summary>The body turns to where both hands have it, and each arm reaches from its shoulder (RSB-T77).</summary>
        void PoseArms()
        {
            arms.Body();
            for (int s = 0; s < 2; s++)
            {
                Fist f = fists[s];
                float wrist = WristBack * f.Size;
                arms.Reach(s, f.Pos, f.Rot, wrist, f.Type, f.Out);
                arms.Glove(s, wrist, out Vector3 at, out Quaternion rot);
                f.T.localPosition = at;
                f.T.localRotation = rot;
                arms.Fore(s, out at, out rot);
                Lay(f.Fore, at, rot, f.Thick);
                arms.Upper(s, out at, out rot);
                Lay(f.Upper, at, rot, f.Thick);
            }
        }

        // From the middle of a glove back to its wrist.
        const float WristBack = 0.15f * GloveScale;

        static void Lay(Transform t, Vector3 at, Quaternion rot, float thick)
        {
            t.localPosition = at;
            t.localRotation = rot;
            t.localScale = new Vector3(thick, 1f, thick);
        }

        void Resolve(int s, Fist f)
        {
            f.Resolved = true;
            Opponent op = Opponent.I;
            bool rush = rushOn;
            float range = Range;
            float reach = Punches.Reach(s, f.Type) + (f.Type == PunchType.Straight ? sway.Tall * 0.1f : 0f) + (rush ? 0.3f : 0f);
            float baseDmg = Punches.Damage(s, f.Type);
            float rangeMul = Punches.RangeMul(range, f.Type);
            int code = Combos.Code(s, f.Type);
            Combination combination = rush || f.Balance < Feet.GoodBalance || f.Behind < 1f ? null : run.Finishing(code);
            float finish = combination != null ? 1f + combination.Bonus * f.Balance : 1f;
            float power = (rush ? 2.6f : baseDmg * f.Load * rangeMul * f.Combo * finish * (f.Caught ? CatchWorth : 1f)) * PowerScale * Stats.Power;
            bool big = combination != null && combination.Punches.Length >= 3;
            bool loaded = !rush && f.Behind >= 1f && (big || (f.Load >= 1.25f && f.Balance >= 0.5f));
            PunchResult r;
            if (op == null) r = PunchResult.Ignored;
            else if (range > reach && op.Active) r = PunchResult.Short;
            else r = op.ReceivePunch(s, f.Type, power, rush, loaded, big);
            f.Result = r;
            f.Aside = r == PunchResult.Blocked && op != null && op.OnlyHand == 1 - s ? 1f : 0f;
            Vector3 at = f.T.position + f.T.forward * 0.12f;
            switch (r)
            {
                case PunchResult.Hit:
                case PunchResult.Counter:
                case PunchResult.Opening:
                    Landed++;
                    bool counter = r == PunchResult.Counter;
                    bool opening = r == PunchResult.Opening;
                    bool heavy = counter || loaded || opening;
                    if (opening)
                    {
                        // Something solid to hit: the feet are set again, whichever hand it was.
                        Feet.Plant();
                        Charge.Gain(Charge.Opening);
                        Hud.Popup(Openings.NameOf(op.Found) + (op.Chain > 1 ? "  X" + op.Chain : "") + (op.Prompt == PromptLevel.Pose ? "!  WELL READ" : "!"));
                    }
                    if (!rush)
                    {
                        run.Landed(code);
                        BestCombo = Mathf.Max(BestCombo, Combo);
                    }
                    // Each hit of a combo rings a little higher.
                    AudioHub.I.Play(heavy ? Sfx.HeavyHit : Sfx.Hit, 1f, rush ? 1.25f : 1f + 0.035f * Mathf.Min(Combo - 1, 8));
                    if (big) AudioHub.I.Play(Sfx.Ready, 0.55f, 1.2f);
                    Juice.I.Rumble(heavy ? 0.6f : 0.2f, heavy ? 0.7f : 0.45f, heavy ? 0.16f : 0.08f);
                    Juice.I.HitStop(counter || op.Found == Spot.Chin && opening ? 0.09f : opening ? 0.065f : loaded ? 0.075f : rush ? 0.02f : 0.045f);
                    Juice.I.Shake(heavy ? 0.05f : 0.025f);
                    if (heavy && !rush && Arena.I != null) Arena.I.React(f.Caught || f.Outside ? 0.95f : counter ? 0.75f : opening ? 0.4f + 0.15f * op.Chain : 0.5f, 0.6f);
                    if (Effects.I != null) Effects.I.Burst(at, heavy ? 26 : 12, heavy ? 4f : 2.6f);
                    if (counter) Hud.Popup("COUNTER!");
                    if (f.Caught && !rush)
                    {
                        float more = Pay.Landed(Combos.CatchAndCounter);
                        Hud.Popup("CATCH AND COUNTER!" + (more >= 0.005f ? "  +" + more.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : ""));
                    }
                    if (combination != null)
                    {
                        float more = Pay.Landed(combination);
                        Hud.Popup(combination.Name + (big ? "!" : "") + (more >= 0.005f ? "  +" + more.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : ""));
                    }
                    else if (loaded && !counter && !opening) Hud.Popup("POWER " + Punches.NameOf(s, f.Type) + "!");
                    if (!rush) AddRush(counter ? 0.12f : opening ? 0.045f * Prompts.Worth(op.Prompt) * Prompts.Worth(op.Prompt) : loaded ? 0.06f : 0.03f);
                    if (Match.I != null) Match.I.Note(landed: true);
                    break;
                case PunchResult.Blocked:
                    AudioHub.I.Play(Sfx.Block, 0.8f, 0.85f);
                    Juice.I.Shake(0.012f);
                    if (Effects.I != null) Effects.I.Burst(at, 5, 1.4f);
                    break;
                case PunchResult.Armor:
                    AudioHub.I.Play(Sfx.Armor);
                    Juice.I.Shake(0.02f);
                    if (Effects.I != null) Effects.I.Burst(at, 8, 2f);
                    break;
                case PunchResult.Missed:
                    Hud.Popup("SLIPPED");
                    run.End();
                    break;
                case PunchResult.Short:
                    Hud.Popup("SHORT");
                    run.End();
                    break;
            }
            if (!rush) Punched?.Invoke(new PunchReport { Side = s, Type = f.Type, Result = r, Balance = f.Balance, Caught = f.Caught, Combination = combination?.Name });
        }

        Vector3 RestPose(int s, Fist f, out Quaternion rot)
        {
            float bob = Mathf.Sin(Time.time * 3f + s * 1.3f) * 0.008f;
            float cock = s == 1 ? Mathf.Max(0f, body.Coil) : Mathf.Max(0f, -body.Coil);
            Vector3 at = PilotArms.Guard(s, false, false, cock, out rot) + new Vector3(0f, bob, 0f);
            if (f.Deep <= 0f) return at;
            // As far into the block as the hand has got, and as high as it's held.
            Vector3 high = PilotArms.Guard(s, true, false, cock, out Quaternion highRot), low = PilotArms.Guard(s, false, true, cock, out Quaternion lowRot);
            float down = Mathf.Clamp01(-f.Level), into = Mathf.Sqrt(f.Deep);
            Vector3 cover = Vector3.Lerp(high, low, down) + new Vector3(0f, Mathf.Max(0f, f.Level) * 0.07f, 0f);
            Quaternion coverRot = Quaternion.Slerp(highRot, lowRot, down);
            if (f.ToEar > 0f)
            {
                cover = Vector3.Lerp(cover, PilotArms.Phone(s, out Quaternion ear), f.ToEar);
                coverRot = Quaternion.Slerp(coverRot, ear, f.ToEar);
                into = Mathf.Lerp(into, Mathf.Clamp01(f.Deep / 0.6f), f.ToEar);     // all the way to the ear, or it isn't one
            }
            rot = Quaternion.Slerp(rot, coverRot, into);
            return Vector3.Lerp(at, cover, into);
        }

        Vector3 PunchTargetLocal(int s, PunchType t)
        {
            Opponent op = Opponent.I;
            float sx = Sx(s);
            bool high = t != PunchType.Upper || (op != null && op.OpenSpot == Spot.Chin);   // up under the chin when it's there
            if (op == null || op.State == Opponent.St.Offstage)
                return new Vector3(sx * 0.1f, high ? 0f : -0.5f, 1.6f);
            Vector3 world = high ? op.HeadPos + op.transform.rotation * new Vector3(sx * (t == PunchType.Hook ? 0.16f : 0.08f), -0.02f, -0.3f)
                                 : op.TorsoPos + op.transform.rotation * new Vector3(sx * 0.14f, -0.12f, -0.4f);
            Vector3 local = Cam.transform.InverseTransformPoint(world);
            // Down the line to the target as far as the arm goes, so on screen it lands over the target.
            return arms.WithinReach(s, t, local, WristBack * fists[s].Size);
        }

        // How far the weight carries the view, in metres each way from the middle, and how far it and the coil turn it, in degrees.
        const float WeightDrive = 0.2f, WeightAcross = 0.1f, WeightSink = 0.05f, WeightTip = 3f, CoilTurn = 4f;

        void PlaceCamera(float dt)
        {
            Vector3 f = Facing(), right = new Vector3(f.z, 0f, -f.x);
            float bob = Mathf.Sin(Time.time * 2.1f) * 0.012f + Mathf.Abs(Mathf.Sin(stepPhase)) * 0.025f;
            Vector3 pos = stance + right * (Lean * 0.6f) + Vector3.up * (-DuckAmount * 0.5f + sway.Tall * 0.06f + bob) + f * (kickZ * 0.1f);
            // The weight takes the head with it: forward it's in over the lead foot, which is ahead and to the left, and a
            // little lower; back it sits over the rear one. On top of that goes the punch itself.
            float forward = body.Weight, sunk = Mathf.Abs(forward);
            pos += f * (forward * WeightDrive) - right * (forward * WeightAcross) + Vector3.down * (sunk * WeightSink);
            pos += right * head.At.x + Vector3.up * head.At.y + f * head.At.z;
            // Never quite still: the pilot's own machine rocks from foot to foot too, slightly, and out of time (RSB-T104).
            float rock = Down ? 0f : Mathf.PerlinNoise(Time.time * 0.85f, 3.7f) * 2f - 1f;
            pos += right * (rock * 0.05f) + f * (rock * -0.025f) + Vector3.down * (Mathf.Abs(rock) * 0.012f);
            Vector3 look = (Opponent.I != null ? Flat(Opponent.I.transform.position) : Vector3.zero) + new Vector3(0f, 1.52f, 0f)
                           + right * (Lean * 0.27f) + Vector3.up * (-DuckAmount * 0.2f);
            // Losing the base tips the horizon the way the feet have turned, and it wavers.
            float tip = -Feet.Average * 5f + (1f - Balance) * Mathf.Sin(Time.time * 5f) * 1.2f;
            Quaternion rot = Quaternion.LookRotation(look - pos, Vector3.up) * Quaternion.Euler(0f, body.Coil * CoilTurn, -Lean * 7f + tip + forward * WeightTip) * head.Turn;

            Vector3 downPos = stance + right * 0.25f + new Vector3(0f, 0.5f - stance.y, 0f) - f * 0.4f;
            Quaternion downRot = Quaternion.LookRotation(look + new Vector3(0f, 1.1f, 0f) - downPos, Vector3.up) * Quaternion.Euler(0f, 0f, 18f);
            float e = downBlend * downBlend * (3f - 2f * downBlend);
            pos = Vector3.Lerp(pos, downPos, e);
            rot = Quaternion.Slerp(rot, downRot, e);

            Cam.transform.localPosition = pos + (Juice.I != null ? Juice.I.ShakeOffset : Vector3.zero);
            Cam.transform.localRotation = rot;
        }
    }
}
