using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pugiloid
{
    /// <summary>
    /// The pilot's side of the ring (RSB-T2, RSB-T10). The camera is the robot's head; in front of it are its two
    /// arms, each built from separate pieces (fist, forearm, upper arm) on a shoulder-elbow-fist rig, with a strip of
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
    public sealed class PlayerRig : MonoBehaviour
    {
        public static PlayerRig I { get; private set; }

        /// <summary>The head's starting point, facing the opponent at the centre of the ring.</summary>
        public static readonly Vector3 CamBase = new Vector3(0f, 1.72f, -2.7f);

        const float CoilRest = 0.2f, WeightRest = -0.1f, RollTime = 0.3f, StepSpeed = 1.6f;
        const float ComboWindow = 1.1f, ComboStep = 0.08f, QueueTime = 0.3f;
        const int ComboCap = 6;
        public const float CloseRange = 2.4f, LongRange = 2.98f;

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
        public bool MashPressed { get; private set; }
        /// <summary>Punch damage multiplier; the self-test raises it to keep the run short.</summary>
        public float PowerScale { get; set; } = 1f;

        public int Thrown { get; private set; }
        public int Landed { get; private set; }
        public int Blocks { get; private set; }
        public int Evades { get; private set; }
        public int TakenHits { get; private set; }

        /// <summary>What the parts on the pilot's robot are worth (RSB-T34).</summary>
        public RobotStats Stats { get; private set; } = RobotStats.Even;
        public Feet Feet { get; } = new Feet();
        public Charge Charge { get; } = new Charge();
        /// <summary>How punch drunk the pilot is, 0..1 (RSB-T40): the wear so far, and the last few hits still ringing.</summary>
        public float Drunk => Mathf.Clamp01(0.85f * Mathf.Pow(1f - Hp / MaxHp, 0.9f) + daze);
        float daze;
        public float Balance => Feet.Balance;
        /// <summary>Punches landed in a row, each within reach of the last.</summary>
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        /// <summary>What the combo adds to the next punch at the balance held now (0.32 = +32%).</summary>
        public float ComboBonus => ComboStep * Mathf.Min(Combo, ComboCap) * Balance;
        /// <summary>The balance held over every punch thrown this bout.</summary>
        public float AverageBalance => balanceCount > 0 ? balanceSum / balanceCount : 1f;
        /// <summary>The gym keeps the Rush meter out of its lessons.</summary>
        public bool NoRush { get; set; }
        /// <summary>Raised as each punch arrives, whatever it did.</summary>
        public event Action<PunchReport> Punched;

        /// <summary>-1 lead (left) hand loaded .. +1 rear (right) hand loaded.</summary>
        public float Coil => coil;
        /// <summary>-1 back on the rear foot .. +1 forward over the lead foot.</summary>
        public float Weight => weight;
        public float Lean => lean;
        public bool OffBalance => Balance < 0.35f;
        public bool Loaded(int side) => side == 1 ? coil > 0.55f : coil < -0.55f;
        public bool Ducking => DuckAmount > 0.6f;
        /// <summary>Slipped off the line: the head is well out to one side (and not mid-roll, which counts as ducking).</summary>
        public bool Evading => Mathf.Abs(lean) > 0.55f && RollDip < 0.6f;
        public float DuckAmount => Mathf.Max(duck, RollDip);
        /// <summary>A roll dips under and comes back up: deepest halfway across.</summary>
        float RollDip => rollT > 0f ? Mathf.Sin((1f - rollT / RollTime) * Mathf.PI) : 0f;
        /// <summary>The head's resting point in the world (no lean, crouch or knock): where a punch is aimed.</summary>
        public Vector3 HeadBase => stance;
        public float Range => Opponent.I != null ? Flat(Opponent.I.transform.position - stance).magnitude : 2.7f;
        public string RangeName => Range < CloseRange ? "CLOSE" : Range > LongRange ? "LONG" : "MID";

        enum FS { Idle, Out, Hold, Back }

        sealed class Fist
        {
            public Transform T, Fore, Ram;
            public MetalPart R, RFore;
            public float GuardFor;         // how long this hand has been up
            public string From = Garage.Stock, ForeFrom = Garage.Stock;     // whose fist and forearm these are
            public float Size = 1f, Thick = 1f;
            public FS S;
            public float T0;
            public PunchType Type;
            public float Load, Balance, Combo, Behind;
            public bool Resolved;
            public PunchResult Result;
            public Vector3 Pos;
            public Quaternion Rot;
            public bool GuardHigh, GuardLow;
            public float Flash;
            public Vector3 Elbow;
        }

        readonly Fist[] fists = new Fist[2];
        Vector3 stance = CamBase;
        float duck, tall, lean, leanDir, leanMin, rollT, rollDir;
        float coil = CoilRest, weight = WeightRest, measure, stepPhase;
        float stun, kickZ, kickZVel, downBlend;
        int rushLeft;
        bool rushOn;
        PunchType rushType;
        float rushNext;
        int rushSide;
        readonly List<int> landedRun = new List<int>();
        float comboLeft, balanceSum;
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
                // The upper arms are out of sight below the view, so there are none.
                GameObject go = Piece(n + "Fist", camGo.transform);
                go.transform.localScale = Vector3.one * GloveScale;
                GameObject fore = Piece(n + "Forearm", camGo.transform);
                float side = Sx(s);
                fists[s] = new Fist
                {
                    T = go.transform, R = MetalPart.Add(go, Shape(m => Gauntlet.Fist(m, side))),
                    Fore = fore.transform, RFore = MetalPart.Add(fore, Shape(m => Gauntlet.Forearm(m, side, ArmLen))),
                    Ram = MetalPart.Add(Piece(n + "Ram", camGo.transform), Shape(Gauntlet.Ram)).transform
                };
                fists[s].Pos = RestPose(s, false, false, out fists[s].Rot);
            }
            PlaceCamera(0f);
        }

        static GameObject Piece(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        const float ArmLen = 0.44f, GloveScale = 0.86f;

        /// <summary>
        /// Puts the pilot in a robot (RSB-T34): its parts' stats, and its own fists and forearms in the view. No plan is the
        /// stock machine, which the title's demo and the filmed runs use.
        /// </summary>
        public void Equip(RobotPlan robot)
        {
            Stats = PartStats.Of(robot);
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
                if (f.ForeFrom != fore) f.RFore.Show(Worn("fore", fore, s, a, m => Gauntlet.Forearm(m, side, ArmLen)));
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
            Hp = MaxHp;
            Rush = 0f;
            daze = 0f;
            Charge.Reset();
            Down = false;
            downBlend = 0f;
            rushLeft = 0;
            rushOn = false;
            stun = 0f;
            Thrown = Landed = Blocks = Evades = TakenHits = BestCombo = balanceCount = 0;
            balanceSum = 0f;
            NoRush = false;
            ResetPosition();
            Bot.Reset();
        }

        /// <summary>Back to the starting mark and a neutral stance (each round starts from the centre).</summary>
        public void ResetPosition()
        {
            stance = CamBase;
            coil = CoilRest;
            weight = WeightRest;
            lean = leanDir = leanMin = rollT = duck = tall = measure = 0f;
            for (int s = 0; s < 2; s++) fists[s].S = FS.Idle;
            Feet.Reset();
            EndCombo();
            queueLeft = 0f;
        }

        void EndCombo()
        {
            Combo = 0;
            comboLeft = 0f;
            landedRun.Clear();
        }

        public void HealBetweenRounds(float fraction) => Hp = Mathf.Min(MaxHp, Hp + (MaxHp - Hp) * fraction);

        public void KnockDown()
        {
            Down = true;
            rushLeft = 0;
            rushOn = false;
            rollT = 0f;
            leanDir = 0f;
            EndCombo();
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
                if (!on) f.Ram.gameObject.SetActive(false);
            }
        }

        public bool GuardHigh(int side) => fists[side].GuardHigh;
        public bool GuardLow(int side) => fists[side].GuardLow;
        public bool FistBusy(int side) => fists[side].S != FS.Idle;

        // ---------------------------------------------------------------- incoming

        /// <summary>Their reach for each punch: past it, the punch falls short.</summary>
        static float TheirReach(AttackKind k) => k == AttackKind.Jab ? 3.3f : k == AttackKind.Upper ? 2.88f : 2.95f;

        /// <param name="aimedAt">Where the punch was aimed when it was thrown: stepping well off that line dodges it.</param>
        public DefenseResult ResolveIncoming(Attack a, Vector3 aimedAt)
        {
            if (Down) return DefenseResult.Evaded;
            if (a.Move != null) return ResolveSpecial(a, aimedAt);
            if (Range > TheirReach(a.Kind)) return Evade("OUT OF REACH");
            float off = Flat(stance - aimedAt).magnitude;
            if (off > (a.Kind == AttackKind.Hook ? 0.75f : 0.42f)) return Evade("STEPPED OFF");

            bool slipped = Evading, ducked = Ducking;
            float mult = OffBalance ? 1.25f : 1f;
            switch (a.Kind)
            {
                case AttackKind.Jab:
                    if (slipped || ducked) return Evade();
                    if (GuardHigh(a.Side)) return Block(a);
                    break;
                case AttackKind.Hook:
                    if (ducked) return Evade(rollT > 0f ? "ROLLED UNDER" : "EVADE");
                    if (GuardHigh(a.Side)) return Block(a);
                    if (slipped) mult *= 1.2f;   // a hook follows a slip
                    break;
                case AttackKind.Upper:
                    if (slipped) return Evade();
                    if (ducked) mult *= 1.5f;
                    else if (GuardHigh(0) && GuardHigh(1)) return Block(a);
                    else if (GuardHigh(0) || GuardHigh(1)) mult *= 0.5f;
                    break;
                case AttackKind.Body:
                    if (slipped) return Evade();
                    if (GuardLow(a.Side)) return Block(a);
                    break;
            }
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
                case Answer.LeanAway: return Evading && lean * Sx(a.Side) < 0f;      // away from the fist that's coming
                case Answer.Duck: return Ducking;
                case Answer.Step: return Flat(stance - aimedAt).magnitude > 0.42f || Range > a.Move.Reach;
                default: return false;
            }
        }

        /// <summary>A guard raised this late caught the punch on purpose: no chip, and a longer opening.</summary>
        const float PerfectWindow = 0.24f;
        public bool Perfect { get; private set; }

        DefenseResult Evade(string text = "EVADE")
        {
            Perfect = false;
            Evades++;
            AddRush(0.22f);
            Charge.Gain(Charge.Evaded);
            AudioHub.I.Play(Sfx.Dodge, 0.9f, 1.2f);
            Hud.Popup(text);
            if (Match.I != null) Match.I.Note(evaded: true);
            return DefenseResult.Evaded;
        }

        DefenseResult Block(Attack a)
        {
            Blocks++;
            Perfect = fists[a.Side].GuardFor < PerfectWindow;
            if (!Perfect) Hp = Mathf.Max(1f, Hp - a.Damage * 0.12f / Stats.Armour);
            AddRush(Perfect ? 0.2f : 0.14f);
            Charge.Gain(Perfect ? Charge.Perfect : Charge.Blocked);
            AudioHub.I.Play(Sfx.Block, 1f, Perfect ? 1.3f : 1f);
            if (Perfect) Hud.Popup("PERFECT BLOCK");
            Juice.I.Shake(0.025f);
            Juice.I.Rumble(0.15f, 0.4f, 0.1f);
            fists[a.Side].Flash = 1.5f;
            if (a.Kind == AttackKind.Upper) fists[1 - a.Side].Flash = 1.5f;
            if (Effects.I != null) Effects.I.Burst(fists[a.Side].T.position + Cam.transform.forward * 0.1f, 10, 2f);
            kickZVel -= 0.6f;
            // Catch and shoot: the free hand is cocked to answer.
            coil = Mathf.Lerp(coil, a.Side == 0 ? 0.75f : -0.75f, 0.6f);
            return DefenseResult.Blocked;
        }

        void TakeHit(float dmg, Attack a)
        {
            TakenHits++;
            dmg /= Stats.Armour;
            bool wasHealthy = Hp > MaxHp * 0.25f;
            Hp = Mathf.Max(0f, Hp - dmg);
            Charge.Drain(a.Kind == AttackKind.Body ? Charge.BodyBlow : Charge.HeadBlow);
            daze = Mathf.Min(0.6f, daze + 0.12f + dmg * 0.012f);
            if (PixelView.I != null) PixelView.I.Knock(Mathf.Clamp01(0.4f + dmg * 0.03f));
            AudioHub.I.Play(Sfx.Hurt);
            if (wasHealthy && Hp > 0f && Hp <= MaxHp * 0.25f) AudioHub.I.Play(Sfx.Danger, 0.8f);
            Juice.I.Shake(0.09f + dmg * 0.004f);
            Juice.I.Flash(0.55f);
            Juice.I.HitStop(0.07f);
            Juice.I.Rumble(0.9f, 0.5f, 0.25f);
            EndCombo();
            Feet.Shake(0.5f);
            queueLeft = 0f;
            kickZVel -= 2.2f;
            stun = 0.35f;
            rushLeft = 0;
            rushOn = false;
            weight = Mathf.Lerp(weight, -0.3f, 0.5f);   // knocked back onto the heels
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
            PilotInput raw = Autoplay ? Bot.Next(dt, this) : (GameInput.I != null ? GameInput.I.Pilot : default);
            MashPressed = raw.AnyPunch;
            // Gate on the pause only: a hit-stop also zeroes timeScale, and presses made during one must not be lost.
            bool live = Controls && !Down && !(Juice.I != null && Juice.I.Paused);
            PilotInput inp = live ? raw : default;

            if (stun > 0f) stun -= dt;
            daze = Mathf.MoveTowards(daze, 0f, dt * 0.09f * Stats.Clear);
            Charge.Tick(dt, fists[0].GuardHigh || fists[0].GuardLow || fists[1].GuardHigh || fists[1].GuardLow);
            if (measure > 0f) measure -= dt;

            Footwork(inp, dt);
            Body(inp, dt);
            Feet.Tick(dt, !rushOn && inp.Move.sqrMagnitude > 0.04f);
            if (comboLeft > 0f)
            {
                comboLeft -= dt;
                if (comboLeft <= 0f) EndCombo();
            }
            if (live && !rushOn) Queue(inp);
            else queueLeft = 0f;

            for (int s = 0; s < 2; s++)
            {
                Fist f = fists[s];
                bool canAct = live && stun <= 0f && !rushOn;
                f.GuardHigh = canAct && f.S == FS.Idle && inp.GuardHigh(s);
                f.GuardLow = canAct && f.S == FS.Idle && !f.GuardHigh && inp.GuardLow(s);
                f.GuardFor = f.GuardHigh || f.GuardLow ? f.GuardFor + dt : 0f;

                // The queued punch goes the moment its hand is home and the feet have planted.
                if (canAct && queueLeft > 0f && queuedSide == s && f.S == FS.Idle && Feet.Planted)
                {
                    queueLeft = 0f;
                    Throw(s, queuedType);
                }
                TickFist(s, f, dt);
            }

            if (rushLeft > 0) TickRush(dt);
            else if (rushOn && fists[0].S == FS.Idle && fists[1].S == FS.Idle) rushOn = false;

            if (queueLeft > 0f) queueLeft -= dt;

            float kd = Down ? 1f : 0f;
            downBlend = Mathf.MoveTowards(downBlend, kd, dt * (Down ? 2.2f : 1.4f));
            kickZVel += (-120f * kickZ - 14f * kickZVel) * dt;
            kickZ += kickZVel * dt;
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
            float speed = StepSpeed * Stats.Speed * (OffBalance ? 0.6f : 1f) * (Ducking ? 0.5f : 1f);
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
            // A step forward carries the weight onto the lead foot; a step back sits it on the rear.
            weight = Mathf.MoveTowards(weight, m.y * 0.35f, dt * 1.2f);
        }

        /// <summary>Leans, rolls, crouch and the stance's drift back to rest.</summary>
        void Body(PilotInput inp, float dt)
        {
            if (!rushOn && (inp.LeanLeft || inp.LeanRight))
            {
                float d = inp.LeanLeft ? -1f : 1f;
                if (lean * d < -0.4f)
                {
                    // Already leaned the other way: swing under to this side.
                    rollT = RollTime;
                    rollDir = d;
                    AudioHub.I.Play(Sfx.Dodge, 0.75f, 0.8f);
                }
                else AudioHub.I.Play(Sfx.Dodge, 0.5f);
                leanDir = d;
                leanMin = 0.34f;
                Feet.Slip(d, rollT > 0f);
                if (rollT > 0f) WentUnder();
            }
            if (leanMin > 0f) leanMin -= dt;
            bool held = leanDir < 0f ? inp.LeanLeftHeld : leanDir > 0f && inp.LeanRightHeld;
            if (leanDir != 0f && leanMin <= 0f && !held) leanDir = 0f;
            lean = Mathf.MoveTowards(lean, leanDir, dt * (rollT > 0f ? 7.5f : 7f) * (OffBalance ? 0.6f : 1f));
            if (rollT > 0f)
            {
                rollT -= dt;
                if (rollT <= 0f)
                {
                    // Out of the roll fully wound on the side it ends on, square on both feet.
                    coil = rollDir;
                    weight = 0f;
                    AudioHub.I.Play(Sfx.Clink, 0.5f, 0.7f);
                }
            }

            float crouch = Mathf.Max(inp.Duck ? 1f : 0f, Mathf.Clamp01(-inp.Height));
            bool wasDown = duck > 0.6f;
            duck = Mathf.MoveTowards(duck, rushOn ? 0f : crouch, dt * 9f);
            if (!wasDown && duck > 0.6f) WentUnder();
            tall = Mathf.MoveTowards(tall, Mathf.Clamp01(inp.Height), dt * 5f);

            // The stance drifts home unless a lean or a weight shift holds it on a side.
            if (rollT <= 0f)
            {
                float side = Mathf.Abs(lean) > 0.3f ? lean * 0.8f : 0f;
                float w = Mathf.Clamp(inp.Weight, -1f, 1f);
                if (Mathf.Abs(w) > 0.2f) side = Mathf.Clamp(side + w * 0.85f, -1f, 1f);
                if (side != 0f) coil = Mathf.MoveTowards(coil, side, dt * 3f);
                else coil = Mathf.MoveTowards(coil, CoilRest, dt * 0.7f);
                if (Mathf.Abs(w) > 0.2f) weight = Mathf.MoveTowards(weight, -w * 0.5f, dt * 2f);
                else if (inp.Move.sqrMagnitude < 0.0025f) weight = Mathf.MoveTowards(weight, WeightRest, dt * 0.45f);
            }
        }

        /// <summary>Ducked or rolled under: a step of the combination, once between punches, and it holds the combo open.</summary>
        void WentUnder()
        {
            if (landedRun.Count == 0 || landedRun[landedRun.Count - 1] == Combos.Under) return;
            landedRun.Add(Combos.Under);
            if (Combo > 0) comboLeft = ComboWindow;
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

        void Throw(int s, PunchType t)
        {
            if (RushReady) StartRush(t, s);
            else StartPunch(fists[s], s, t);
        }

        /// <summary>How much of the body is behind this punch, from the stance it starts in (about 0.5 to 1.6).</summary>
        float LoadFor(int s, PunchType t)
        {
            float load;
            bool lead = s == 0;
            switch (t)
            {
                case PunchType.Straight:
                    load = lead ? 0.85f + 0.15f * (1f - Mathf.Abs(weight))
                                : 0.5f + 0.9f * Mathf.Max(0f, coil) + 0.2f * Mathf.Max(0f, -weight) + (measure > 0f ? 0.25f : 0f);
                    break;
                case PunchType.Hook:
                    load = lead ? 0.5f + 1.0f * Mathf.Max(0f, -coil) + 0.2f * Mathf.Max(0f, weight)
                                : 0.5f + 0.8f * Mathf.Max(0f, coil) + 0.15f * Mathf.Max(0f, -weight);
                    break;
                default:
                    load = lead ? 0.5f + 0.5f * DuckAmount + 0.5f * Mathf.Max(0f, -lean) + 0.3f * Mathf.Max(0f, -coil)
                                : 0.5f + 0.5f * DuckAmount + 0.5f * Mathf.Max(0f, lean) + 0.3f * Mathf.Max(0f, coil);
                    break;
            }
            return Mathf.Clamp(load, 0.4f, 1.7f);
        }

        /// <summary>Where the punch leaves the body: each one winds the next.</summary>
        void Recoil(int s, PunchType t)
        {
            bool lead = s == 0;
            switch (t)
            {
                case PunchType.Straight:
                    if (lead) { coil = Mathf.Lerp(coil, 0.7f, 0.6f); weight = Mathf.Lerp(weight, 0.25f, 0.5f); measure = 0.7f; }
                    else { coil = Mathf.Lerp(coil, -0.7f, 0.9f); weight = Mathf.Lerp(weight, 0.7f, 0.8f); }
                    break;
                case PunchType.Hook:
                    if (lead) { coil = Mathf.Lerp(coil, 0.9f, 0.9f); weight = Mathf.Lerp(weight, -0.35f, 0.85f); }
                    else { coil = Mathf.Lerp(coil, -0.75f, 0.9f); weight = Mathf.Lerp(weight, 0.35f, 0.6f); }
                    break;
                default:
                    if (lead) { coil = Mathf.Lerp(coil, 0.5f, 0.7f); weight = Mathf.Lerp(weight, 0f, 0.5f); }
                    else { coil = Mathf.Lerp(coil, -0.5f, 0.7f); weight = Mathf.Lerp(weight, 0.1f, 0.5f); }
                    break;
            }
        }

        static string Name(int s, PunchType t) =>
            t == PunchType.Straight ? (s == 0 ? "JAB" : "CROSS") : t == PunchType.Hook ? (s == 0 ? "LEFT HOOK" : "RIGHT HOOK") : "UPPERCUT";

        void StartPunch(Fist f, int s, PunchType t)
        {
            f.S = FS.Out;
            f.T0 = 0f;
            f.Type = t;
            f.Load = LoadFor(s, t);
            f.Resolved = false;
            Recoil(s, t);
            // The turn counts from this punch on: repeating a side costs the repeat, not the punch after it.
            Feet.Turn(s, t);
            f.Balance = Balance;
            f.Behind = Charge.Spend(Charge.CostOf(s, t), f.Balance);
            f.Combo = Mathf.Lerp(0.7f, 1f, f.Balance) * (1f + ComboBonus) * f.Behind;
            balanceSum += f.Balance;
            balanceCount++;
            if (Combo > 0) comboLeft = ComboWindow;
            Thrown++;
            AudioHub.I.Play(Sfx.Whoosh, 0.5f + f.Load * 0.2f, t == PunchType.Straight ? 1.15f : t == PunchType.Hook ? 0.9f : 1f);
        }

        void StartRush(PunchType t, int side)
        {
            Rush = 0f;
            EndCombo();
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
            float outT = rushing ? 0.05f : f.Type == PunchType.Hook ? 0.11f : f.Type == PunchType.Upper ? 0.1f : s == 0 ? 0.075f : 0.09f;
            float holdT = rushing ? 0.01f : 0.05f, backT = rushing ? 0.06f : 0.16f;
            if (!rushing) { outT /= Stats.Speed; holdT /= Stats.Speed; backT /= Stats.Speed; }
            Vector3 rest = RestPose(s, f.GuardHigh, f.GuardLow, out Quaternion restRot);
            if (stun > 0f) rest += new Vector3(Sx(s) * 0.05f, -0.12f, -0.05f);
            if (Down) rest += new Vector3(Sx(s) * 0.15f, -0.5f, 0f);

            Vector3 target = rest;
            Quaternion rot = restRot;
            float hookness = 0f, upness = 0f;
            if (f.S != FS.Idle)
            {
                f.T0 += dt;
                Vector3 hitLocal = PunchTargetLocal(s, f.Type);
                Vector3 ctrl = Vector3.Lerp(rest, hitLocal, 0.5f);
                if (f.Type == PunchType.Hook) ctrl += new Vector3(Sx(s) * 0.55f, 0.1f, -0.1f);
                else if (f.Type == PunchType.Upper) ctrl += new Vector3(0f, -0.35f, -0.1f);
                Quaternion punchRot = Quaternion.LookRotation(hitLocal - rest + new Vector3(0, 0, 0.3f), Vector3.up);
                if (f.Type == PunchType.Hook) punchRot *= Quaternion.Euler(0f, 0f, -Sx(s) * 75f);
                else if (f.Type == PunchType.Upper) punchRot *= Quaternion.Euler(0f, 0f, -Sx(s) * 90f);
                float shape;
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
                            Resolve(s, f);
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
                        rot = Quaternion.Slerp(punchRot, restRot, u);
                        shape = 1f - u;
                        if (u >= 1f) f.S = FS.Idle;
                        break;
                    }
                }
                if (f.Type == PunchType.Hook) hookness = shape;
                else if (f.Type == PunchType.Upper) upness = shape;
                f.Pos = target;
                f.Rot = rot;
            }
            else
            {
                float k = 1f - Mathf.Exp(-dt * 18f);
                f.Pos = Vector3.Lerp(f.Pos, target, k);
                f.Rot = Quaternion.Slerp(f.Rot, rot, k);
            }

            f.T.localPosition = f.Pos;
            f.T.localRotation = f.Rot;
            Arm(s, f, hookness, upness);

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

        /// <summary>Shoulder, elbow, fist: the upper arm keeps its length, the forearm rides a piston out to the fist.</summary>
        void Arm(int s, Fist f, float hookness, float upness)
        {
            float sx = Sx(s);
            Vector3 shoulder = new Vector3(sx * 0.34f, -0.5f, -0.05f);
            Vector3 wrist = f.Pos + f.Rot * new Vector3(0f, 0f, -0.15f * GloveScale * f.Size);
            Vector3 d = wrist - shoulder;
            float dist = d.magnitude;
            const float upperLen = ArmLen, foreLen = ArmLen;
            Vector3 bend = new Vector3(sx * 0.75f, -0.65f, 0f);
            bend = Vector3.Lerp(bend, new Vector3(sx * 0.6f, 0.55f, 0f), hookness);   // a hook lifts the elbow
            bend = Vector3.Lerp(bend, new Vector3(sx * 0.15f, -1f, 0f), upness);      // an uppercut tucks it
            Vector3 dn = dist > 1e-4f ? d / dist : Vector3.forward;
            bend = (bend - dn * Vector3.Dot(bend, dn)).normalized;
            Vector3 elbow;
            if (dist < upperLen + foreLen)
            {
                float a = (upperLen * upperLen - foreLen * foreLen + dist * dist) / (2f * dist);
                float h = Mathf.Sqrt(Mathf.Max(0f, upperLen * upperLen - a * a));
                elbow = shoulder + dn * a + bend * h;
            }
            else elbow = shoulder + dn * (upperLen * 0.92f) + bend * (upperLen * 0.38f);
            f.Elbow = elbow;
            // Past arm's length the forearm keeps its shape and rides out on its ram.
            Vector3 reach = wrist - elbow;
            float over = reach.magnitude - ArmLen;
            bool ram = over > 0.02f && f.Fore.gameObject.activeSelf;
            if (f.Ram.gameObject.activeSelf != ram) f.Ram.gameObject.SetActive(ram);
            Vector3 heel = over > 0f ? wrist - reach.normalized * ArmLen : elbow;
            Segment(f.Fore, heel, wrist);
            f.Fore.localScale = Vector3.Scale(f.Fore.localScale, new Vector3(f.Thick, 1f, f.Thick));
            if (ram)
            {
                Segment(f.Ram, elbow, heel + reach.normalized * 0.05f);
                f.Ram.localScale = new Vector3(1f, over + 0.05f, 1f);
            }
        }

        // A limb is modelled round its middle, up toward the wrist.
        static void Segment(Transform t, Vector3 low, Vector3 high)
        {
            Vector3 d = high - low;
            t.localPosition = (low + high) * 0.5f;
            t.localRotation = Rigging.Along(d.sqrMagnitude > 1e-8f ? d : Vector3.up, Vector3.right);
            t.localScale = new Vector3(1f, Mathf.Max(0.05f, d.magnitude / ArmLen), 1f);
        }

        static float OurReach(int s, PunchType t) =>
            t == PunchType.Straight ? (s == 0 ? 3.3f : 3.15f) : t == PunchType.Hook ? 2.95f : 2.88f;

        void Resolve(int s, Fist f)
        {
            f.Resolved = true;
            Opponent op = Opponent.I;
            bool rush = rushOn;
            float range = Range;
            float reach = OurReach(s, f.Type) + (f.Type == PunchType.Straight ? tall * 0.1f : 0f) + (rush ? 0.3f : 0f);
            float baseDmg = f.Type == PunchType.Straight ? (s == 0 ? 3.4f : 5f) : f.Type == PunchType.Hook ? 4.8f : 4.6f;
            float rangeMul = range < CloseRange ? (f.Type == PunchType.Straight ? 0.75f : 1.15f) : 1f;
            int code = Combos.Code(s, f.Type);
            Combination combination = rush || f.Balance < Feet.GoodBalance || f.Behind < 1f ? null : Combos.Finishing(landedRun, code);
            float finish = combination != null ? 1f + combination.Bonus * f.Balance : 1f;
            float power = (rush ? 2.6f : baseDmg * f.Load * rangeMul * f.Combo * finish) * PowerScale * Stats.Power;
            bool big = combination != null && combination.Punches.Length >= 3;
            bool loaded = !rush && f.Behind >= 1f && (big || (f.Load >= 1.25f && f.Balance >= 0.5f));
            Spot aimed = op != null ? op.OpenSpot : Spot.None;
            PunchResult r;
            if (op == null) r = PunchResult.Ignored;
            else if (range > reach && op.Active) r = PunchResult.Short;
            else r = op.ReceivePunch(s, f.Type, power, rush, loaded, big);
            f.Result = r;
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
                        Hud.Popup(Openings.NameOf(aimed) + (op.Chain > 1 ? "  X" + op.Chain : "") + "!");
                    }
                    if (!rush)
                    {
                        Combo++;
                        BestCombo = Mathf.Max(BestCombo, Combo);
                        comboLeft = ComboWindow;
                        landedRun.Add(code);
                    }
                    // Each hit of a combo rings a little higher.
                    AudioHub.I.Play(heavy ? Sfx.HeavyHit : Sfx.Hit, 1f, rush ? 1.25f : 1f + 0.035f * Mathf.Min(Combo - 1, 8));
                    if (big) AudioHub.I.Play(Sfx.Ready, 0.55f, 1.2f);
                    Juice.I.Rumble(heavy ? 0.6f : 0.2f, heavy ? 0.7f : 0.45f, heavy ? 0.16f : 0.08f);
                    Juice.I.HitStop(counter || aimed == Spot.Chin && opening ? 0.09f : opening ? 0.065f : loaded ? 0.075f : rush ? 0.02f : 0.045f);
                    Juice.I.Shake(heavy ? 0.05f : 0.025f);
                    if (Effects.I != null) Effects.I.Burst(at, heavy ? 26 : 12, heavy ? 4f : 2.6f);
                    if (counter) Hud.Popup("COUNTER!");
                    if (combination != null) Hud.Popup(combination.Name + (big ? "!" : ""));
                    else if (loaded && !counter && !opening) Hud.Popup("POWER " + Name(s, f.Type) + "!");
                    if (!rush) AddRush(counter ? 0.12f : opening ? 0.045f : loaded ? 0.06f : 0.03f);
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
                    EndCombo();
                    break;
                case PunchResult.Short:
                    Hud.Popup("SHORT");
                    EndCombo();
                    break;
            }
            if (!rush) Punched?.Invoke(new PunchReport { Side = s, Type = f.Type, Result = r, Balance = f.Balance, Combination = combination?.Name });
        }

        Vector3 RestPose(int s, bool gHigh, bool gLow, out Quaternion rot)
        {
            float sx = Sx(s);
            if (gHigh)
            {
                rot = Quaternion.Euler(-62f, -sx * 14f, -sx * 24f);
                return new Vector3(sx * 0.115f, -0.1f, 0.52f);
            }
            if (gLow)
            {
                rot = Quaternion.Euler(-24f, -sx * 38f, -sx * 20f);
                return new Vector3(sx * 0.16f, -0.29f, 0.56f);
            }
            float bob = Mathf.Sin(Time.time * 3f + s * 1.3f) * 0.008f;
            // Hands up in front of the chin, the lead a little ahead. The loaded hand is drawn back and turned in.
            float cock = s == 1 ? Mathf.Max(0f, coil) : Mathf.Max(0f, -coil);
            rot = Quaternion.Euler(-34f - cock * 6f, -sx * (20f + cock * 8f), -sx * 14f);
            return new Vector3(sx * (0.215f + cock * 0.03f), (s == 0 ? -0.175f : -0.195f) + bob - cock * 0.015f, (s == 0 ? 0.64f : 0.6f) - cock * 0.07f);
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
            // Foreshortened, like every first-person boxer: the fist travels about a metre down the line to the
            // target, so on screen it lands over the target while the arm stays the length of an arm.
            float len = local.magnitude;
            if (len > 0.9f) local *= 0.9f / len;
            return local;
        }

        void PlaceCamera(float dt)
        {
            Vector3 f = Facing(), right = new Vector3(f.z, 0f, -f.x);
            float bob = Mathf.Sin(Time.time * 2.1f) * 0.012f + Mathf.Abs(Mathf.Sin(stepPhase)) * 0.025f;
            Vector3 pos = stance + right * (lean * 0.6f) + Vector3.up * (-DuckAmount * 0.5f + tall * 0.06f + bob) + f * (kickZ * 0.1f + weight * 0.1f);
            Vector3 look = (Opponent.I != null ? Flat(Opponent.I.transform.position) : Vector3.zero) + new Vector3(0f, 1.52f, 0f)
                           + right * (lean * 0.27f) + Vector3.up * (-DuckAmount * 0.2f);
            // Losing the base tips the horizon the way the feet have turned, and it wavers.
            float tip = -Feet.Average * 5f + (1f - Balance) * Mathf.Sin(Time.time * 5f) * 1.2f;
            Quaternion rot = Quaternion.LookRotation(look - pos, Vector3.up) * Quaternion.Euler(0f, coil * 3f, -lean * 7f + tip);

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
