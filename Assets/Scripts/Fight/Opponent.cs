using System.Collections.Generic;
using UnityEngine;

namespace Pugiloid
{
    public enum Guard { High, Low, Open }
    public enum PunchResult { Ignored, Missed, Short, Blocked, Armor, Hit, Counter, Opening }
    public enum DefenseResult { Hit, Blocked, Evaded }

    public struct Attack
    {
        public AttackKind Kind;
        public int Side;            // 0 = comes from the screen-left fist, 1 = screen-right
        public float Windup, StrikeTime, Damage;
        public bool Feint;
    }

    /// <summary>
    /// The robot across the ring (RSB-T2). It is a set of separate parts with no parenting between them: every frame
    /// the rig places the pelvis, chest, head, fists and feet from the frame sizes, the pose and the hit kicks, Rigging
    /// solves the joints between them, and each part rides its joint. Because the parts are independent they can fly in one by one to
    /// assemble at the bell, slump into a heap at a knockdown and snap back together on the count, or burst apart on
    /// a knockout. The AI telegraphs every punch: the fist pulls back to a pose that says which punch is coming,
    /// flickers bright and chirps.
    /// </summary>
    public sealed class Opponent : MonoBehaviour
    {
        public enum St { Offstage, Assembling, Idle, Windup, Strike, Recover, Stagger, Opened, Feint, Taunt, Down, Rising, KO, Victory }

        public static Opponent I { get; private set; }

        public RobotDef Def { get; private set; }
        public St State { get; private set; } = St.Offstage;
        public float StateTime { get; private set; }
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public Guard Guard { get; private set; } = Guard.High;
        public Attack Current { get; private set; }
        public bool PlateOn { get; private set; }
        /// <summary>The AI only acts while the match says the bout is live.</summary>
        public bool Active { get; set; }
        /// <summary>The gym's robot (RSB-T19): a Dummy stands open and never swings, a Sparring one fights; neither wears down.</summary>
        public bool Dummy { get; private set; }
        public bool Sparring { get; private set; }

        public void SetGym(bool dummy, bool sparring)
        {
            Dummy = dummy;
            Sparring = sparring;
            Guard = dummy ? Guard.Open : Guard.High;
            Neutral();
        }

        bool Fighting => Active && (Sparring || (Match.I != null && Match.I.Live));

        public bool Busy => State == St.Assembling || State == St.Rising;
        public bool Vulnerable => State == St.Windup || State == St.Recover || State == St.Stagger || State == St.Opened || State == St.Feint || State == St.Taunt;
        public float TimeToImpact => State == St.Windup ? Current.Windup - StateTime + Current.StrikeTime
                                   : State == St.Strike ? Current.StrikeTime - StateTime : 99f;
        // World positions: the robot turns to face the pilot and follows them round the ring.
        public Vector3 HeadPos => transform.TransformPoint(rig.Pos[(int)Anchor.Head]);
        public Vector3 TorsoPos => transform.TransformPoint(rig.Pos[(int)Anchor.Torso]);

        /// <summary>The gap it has left, how much of its time is left (1..0), and how many the pilot has found running (RSB-T27).</summary>
        public Spot OpenSpot => State == St.Opened ? open : Spot.None;
        public float OpenLeft => State == St.Opened && openLen > 0f ? Mathf.Clamp01(openLeft / openLen) : 0f;
        public int Chain { get; private set; }
        public Charge Charge { get; } = new Charge();
        bool resting;                      // its battery ran down: it covers up until there's enough to fight with
        public int ChainMax => Def != null ? Def.Chain : 0;
        Spot open;
        float openLeft, openLen;
        int chins;
        float coldFor;                     // punches thrown at it on guard a moment ago

        /// <summary>Where the gap is, in the world.</summary>
        public Vector3 SpotPos
        {
            get
            {
                Quaternion r = transform.rotation;
                switch (OpenSpot)
                {
                    case Spot.Face: return HeadPos + r * new Vector3(0f, 0.01f, -0.18f);
                    case Spot.Chin: return HeadPos + r * new Vector3(0f, -0.17f, -0.15f);
                    case Spot.HeadLeft: return HeadPos + r * new Vector3(-0.14f, 0.02f, -0.1f);
                    case Spot.HeadRight: return HeadPos + r * new Vector3(0.14f, 0.02f, -0.1f);
                    case Spot.BodyLeft: return TorsoPos + r * new Vector3(-0.2f * Def.Build.Torso, -0.14f, -0.14f);
                    default: return TorsoPos + r * new Vector3(0.2f * Def.Build.Torso, -0.14f, -0.14f);
                }
            }
        }

        /// <summary>Leaves a gap for a moment. fresh starts a new chain; otherwise the pilot's last punch opened this one.</summary>
        void OpenUp(Spot s, float seconds, bool fresh)
        {
            // Nothing on a plated head is a gap until the plate is off.
            if (PlateOn && Openings.IsHead(s)) s = Chain % 2 == 0 ? Spot.BodyLeft : Spot.BodyRight;
            if (fresh)
            {
                Chain = 0;
                chins = 0;
            }
            open = s;
            openLeft = openLen = seconds;
            comboLeft = 0;
            SetState(St.Opened);
        }

        /// <summary>It has seen enough: hands up, and it answers.</summary>
        void CloseUp()
        {
            Guard = Random.value < Def.HighBias ? Guard.High : Guard.Low;
            guardTimer = Random.Range(Def.GuardMin, Def.GuardMax);
            attackTimer = Mathf.Min(attackTimer, Random.Range(0.35f, 0.8f));
            SetState(St.Idle);
        }

        /// <summary>How much armour a punch's power wears off: set so a robot takes a few good combinations to put down.</summary>
        const float WearRate = 0.3f;
        /// <summary>How close it likes to work, and how fast it walks the pilot down.</summary>
        const float PreferredRange = 2.65f, ChaseRange = 2.85f, WalkSpeed = 0.9f;

        sealed class Part
        {
            public GameObject Go;
            public Transform T;
            public MetalPart M;
            public PartSpec Spec;
            public float FloorY;
            public int Mode;                // 0 attached, 1 free (physics), 2 blending back
            public bool Lost;               // knocked off for good (a cracked plate)
            public Vector3 Pos, Vel, Spin;
            public Quaternion Rot;
            public Vector3 Scale;
            public Vector3 FromPos, FromScale;
            public Quaternion FromRot;
            public float BlendT, BlendDelay, BlendDur;
            public bool Clinked;
        }

        readonly List<Part> parts = new List<Part>();
        readonly Pose rig = new Pose();
        readonly float[] flash = new float[RobotDef.Anchors];

        /// <summary>A foot stays where it was put down until the body has moved off it, then steps.</summary>
        struct Step
        {
            public Vector3 At, From;       // on the canvas, in the world
            public Quaternion Rot, FromRot;
            public float T;                // 0..1 through a step, 1 = planted
        }
        readonly Step[] feet = new Step[2];
        const float StepTime = 0.17f, StepWhenOff = 0.15f, StepLift = 0.07f;
        float lunge;                       // how far it has driven in behind a punch
        Vector3 kickHead, kickHeadVel, kickTorso, kickTorsoVel;
        float lean, twist, slipX, slipTarget, slipLeft, headLift;
        float guardTimer, attackTimer, adaptTimer, ventTimer, hitWindow, recoverLen, staggerLen;
        int comboLeft, hitsInWindow;
        float rockedFor, steadyLeft;     // how long it's been kept rocked, and how long it can't be again
        int[] zoneHits = new int[2];
        Guard adaptTo;
        float plateHp;
        Vector3 strikeFrom, strikeAim;   // strikeAim: where the pilot's head was when the punch was thrown (world)
        Transform shadow;

        void Awake()
        {
            I = this;
            var sb = new ShapeBuilder();
            sb.Circle(Vector3.zero, Vector3.right, Vector3.forward, 0.55f, 20, 1);
            sb.Circle(Vector3.zero, Vector3.right, Vector3.forward, 0.35f, 16, 1);
            shadow = sb.Make("Shadow", transform).transform;
            shadow.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- setup

        public void Setup(RobotDef def)
        {
            foreach (Part p in parts)
            {
                Destroy(p.Go);
            }
            parts.Clear();
            Def = def;
            Posed = false;
            Dummy = Sparring = false;
            rockedFor = steadyLeft = 0f;
            Charge.Reset();
            resting = false;
            ResetPosition();
            MaxHp = def.Hp;
            Hp = def.Hp;
            PlateOn = false;
            foreach (PartSpec spec in def.Parts) PlateOn |= spec.Tag == "plate";   // any robot can wear one (Robot Studio)
            plateHp = def.PlateHp > 0f ? def.PlateHp : 14f;
            Guard = Guard.High;
            Active = false;
            kickHead = kickHeadVel = kickTorso = kickTorsoVel = Vector3.zero;
            lean = twist = slipX = slipTarget = headLift = lunge = 0f;
            zoneHits[0] = zoneHits[1] = 0;
            for (int i = 0; i < flash.Length; i++) flash[i] = 0f;
            // Per-bout AI clocks: left over from the last bout they fired at once (a vent at the first bell, a stale
            // guard switch, a stagger counted from old hits).
            ventTimer = Random.Range(7f, 11f);
            adaptTimer = 0f;
            comboLeft = 0;
            hitWindow = 0f;
            hitsInWindow = 0;
            slipLeft = 0f;

            var built = System.Diagnostics.Stopwatch.StartNew();
            foreach (PartSpec spec in def.Parts)
            {
                var go = new GameObject(def.Name + "-" + spec.Anchor + (spec.Tag != null ? "-" + spec.Tag : ""));
                go.transform.SetParent(transform, false);
                Vector3 size = spec.Shape.Bounds.extents;
                var p = new Part
                {
                    Go = go, T = go.transform, M = MetalPart.Add(go, spec.Shape), Spec = spec,
                    FloorY = Mathf.Clamp(Mathf.Min(size.x, Mathf.Min(size.y, size.z)), 0.03f, 0.18f)
                };
                parts.Add(p);
                go.SetActive(false);
            }
            Debug.Log("[Pugiloid] " + def.Name + ": " + parts.Count + " parts built in " + built.ElapsedMilliseconds + " ms");
            ComputeRig(0f, true);
            SetState(St.Offstage);
        }

        /// <summary>The parts drop in from above and the sides, lowest first, each with a clink as it seats.</summary>
        public void Assemble()
        {
            ComputeRig(0f, true);
            shadow.gameObject.SetActive(true);
            foreach (Part p in parts)
            {
                if (p.Lost) continue;
                p.Go.SetActive(true);
                TargetOf(p, out Vector3 tp, out Quaternion tr, out Vector3 ts);
                Vector3 dir = new Vector3(Random.Range(-1f, 1f), Random.Range(0.6f, 1.4f), Random.Range(0.2f, 1.2f)).normalized;
                p.FromPos = tp + dir * Random.Range(3.5f, 5f);
                p.FromRot = Random.rotation;
                p.FromScale = ts;
                p.Mode = 2;
                p.BlendT = 0f;
                p.BlendDelay = p.Spec.Order * 0.16f + Random.Range(0f, 0.06f);
                p.BlendDur = 0.38f;
                p.Clinked = false;
                Apply(p, p.FromPos, p.FromRot, p.FromScale);
            }
            SetState(St.Assembling);
        }

        public void Hide()
        {
            foreach (Part p in parts) p.Go.SetActive(false);
            shadow.gameObject.SetActive(false);
            SetState(St.Offstage);
        }

        // ---------------------------------------------------------------- the bout calls these

        public void KnockDown()
        {
            Active = false;
            foreach (Part p in parts)
            {
                if (p.Lost) continue;
                Free(p, new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.2f, 1.6f), Random.Range(0.4f, 1.6f)),
                     Random.insideUnitSphere * 6f);
            }
            AudioHub.I.Play(Sfx.Crash);
            SetState(St.Down);
        }

        public void KnockOut()
        {
            Active = false;
            foreach (Part p in parts)
            {
                if (p.Lost) continue;
                Vector3 v = (p.T.localPosition - new Vector3(0, 1.2f, 0)).normalized * Random.Range(2f, 4.5f);
                v.y = Mathf.Abs(v.y) + Random.Range(2f, 4f);
                v.z += Random.Range(0.5f, 2.5f);
                Free(p, v, Random.insideUnitSphere * 14f);
            }
            if (Effects.I != null) Effects.I.Burst(TorsoPos, 60, 5f);
            AudioHub.I.Play(Sfx.Crash, 1f, 0.8f);
            SetState(St.KO);
        }

        /// <summary>The heap pulls itself back together, base first, and the robot is back on its feet.</summary>
        public void Rise(float hpFraction)
        {
            Hp = Mathf.Max(Hp, MaxHp * hpFraction);
            ComputeRig(0f, true);
            foreach (Part p in parts)
            {
                if (p.Lost) continue;
                p.FromPos = p.Pos;
                p.FromRot = p.Rot;
                p.FromScale = p.Scale;
                p.Mode = 2;
                p.BlendT = 0f;
                p.BlendDelay = p.Spec.Order * 0.09f;
                p.BlendDur = 0.42f;
                p.Clinked = false;
            }
            Guard = Guard.High;
            SetState(St.Rising);
        }

        public void Celebrate()
        {
            Active = false;
            if (State != St.KO && State != St.Down) SetState(St.Victory);
        }

        /// <summary>Back to a neutral guard, e.g. at the bell, cancelling any punch in flight.</summary>
        public void Neutral()
        {
            if (State == St.Windup || State == St.Strike || State == St.Recover || State == St.Stagger || State == St.Opened || State == St.Feint || State == St.Taunt)
                SetState(St.Idle);
            ResetAttackTimer(1f);
        }

        public void HealBetweenRounds(float fraction) => Hp = Mathf.Min(MaxHp, Hp + (MaxHp - Hp) * fraction);

        /// <summary>
        /// The boxer gallery (RSB-T13) holds a pose for its picture: the state and its clock stop where they're put,
        /// and the rig still settles into the pose. Pose a strike after its wind-up, so the fist sets off from there.
        /// </summary>
        public bool Posed { get; private set; }

        public void Pose(St s, Attack a, float u, Guard g = Guard.High)
        {
            Posed = true;
            Guard = g;
            Current = a;
            if (s == St.Strike)
            {
                strikeFrom = rig.Fist[a.Side];
                strikeAim = PlayerRig.CamBase;
            }
            State = s;
            StateTime = s == St.Windup ? a.Windup * u : s == St.Strike ? a.StrikeTime * u : u;
        }

        public void Unpose() => Posed = false;

        /// <summary>An attack of the robot's own make (its wind-up time and damage), for the gallery.</summary>
        public Attack Sample(AttackKind kind, int side) => Make(kind, side, 1f);

        /// <summary>Back to the centre of the ring, square to the pilot's corner (each round starts here).</summary>
        public void ResetPosition()
        {
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
        }

        // ---------------------------------------------------------------- being punched

        /// <param name="combination">It finished a named combination of three or more.</param>
        /// <param name="loaded">The pilot's whole body was behind it (a punch thrown from a wound stance).</param>
        public PunchResult ReceivePunch(int side, PunchType type, float power, bool rush, bool loaded, bool combination)
        {
            if (!Active) return PunchResult.Ignored;
            if (State == St.Offstage || State == St.Assembling || State == St.Down || State == St.Rising || State == St.KO || State == St.Victory)
                return PunchResult.Ignored;
            bool high = type != PunchType.Upper;

            // It sways off straights and uppercuts; a hook follows the sway.
            if (State == St.Idle && !rush && type != PunchType.Hook && Def.Slip > 0f && Random.value < Def.Slip)
            {
                slipTarget = side == 0 ? 0.42f : -0.42f;   // sway away from the punching fist
                slipLeft = 0.38f;
                Charge.Gain(Charge.Evaded);
                return PunchResult.Missed;
            }

            if (high && PlateOn)
            {
                Flash(Anchor.Head, 1.2f);
                kickHeadVel += new Vector3(0, 0, 0.25f);
                return PunchResult.Armor;
            }

            bool guarded = State == St.Idle && ((high && Guard == Guard.High) || (!high && Guard == Guard.Low));
            // Early in a wind-up a hit is a counter and knocks the punch away; late in it the punch is committed:
            // the hit still lands, but the punch comes through anyway.
            // A punch thrown into a flurry isn't a counter: it has to be the one that was waited for.
            bool flurry = coldFor > 0f;
            if (!rush && State != St.Opened) coldFor = 0.9f;
            bool counter = !flurry && (State == St.Windup && StateTime < Current.Windup * 0.6f) || State == St.Feint;
            bool committed = (State == St.Windup && !counter) || State == St.Strike;
            // A hook comes round the side of a high guard: it lands, softened.
            bool around = guarded && type == PunchType.Hook;
            if (guarded && !rush && !around)
            {
                Flash(Anchor.Fist0, 0.8f);
                Flash(Anchor.Fist1, 0.8f);
                kickTorsoVel += new Vector3(0, 0, 0.15f);
                Charge.Gain(Charge.Blocked);
                if (PlayerRig.I != null) PlayerRig.I.Charge.Drain(Charge.Foiled * 0.5f);
                if (Def.Counter > 0f && Random.value < Def.Counter)
                    StartAttack(CounterAttack(), 0.26f, 0);
                return PunchResult.Blocked;
            }

            // The dance: the punch that fits the gap, and what it does to it.
            bool fits = State == St.Opened && !rush && Openings.Fits(open, side, type);
            Spot spot = State == St.Opened ? open : Spot.None;
            bool finish = false;
            float worth;
            if (fits)
            {
                Chain++;
                finish = Chain >= Def.Chain;
                worth = Openings.Worth(open) * (finish ? Openings.Finish : 1f);
                if (open == Spot.Chin) { chins++; high = true; }
            }
            else worth = rush || counter || Dummy || State == St.Taunt || State == St.Stagger ? 1f : Openings.Chip;

            float dmg = worth * power * WearRate * (counter ? 1.6f : 1f) * (State == St.Taunt ? 1.4f : 1f) * (guarded ? (around && !rush ? 0.6f : 0.45f) : 1f);
            if (!high && PlateOn)
            {
                plateHp -= dmg;
                Flash(Anchor.Head, 0.6f);
                if (plateHp <= 0f) BreakPlate();
            }
            Hp = Dummy || Sparring ? MaxHp : Mathf.Max(0f, Hp - dmg);
            Charge.Drain(high ? Charge.HeadBlow : Charge.BodyBlow);

            float k = Mathf.Clamp(power / 5f, 0.4f, 1.6f) * (counter ? 1.4f : 1f);
            float sideKick = side == 0 ? 1f : -1f;
            if (type == PunchType.Hook)
            {
                // A hook snaps the head round sideways.
                kickHeadVel += new Vector3(sideKick * 1.3f, 0.15f, 0.7f) * k;
                Flash(Anchor.Head, 1.6f);
            }
            else if (high)
            {
                kickHeadVel += new Vector3(sideKick * 0.5f, 0.35f, 1.6f) * k;
                Flash(Anchor.Head, 1.6f);
            }
            else
            {
                // An uppercut to the body lifts the torso.
                kickTorsoVel += new Vector3(sideKick * 0.2f, 0.25f, 1.0f) * k;
                Flash(Anchor.Torso, 1.6f);
                Flash(Anchor.Pelvis, 1f);
            }

            if (Def.AdaptDelay > 0f)
            {
                int z = high ? 0 : 1;
                zoneHits[z]++;
                zoneHits[1 - z] = 0;
                if (zoneHits[z] >= 2 && adaptTimer <= 0f)
                {
                    adaptTo = high ? Guard.High : Guard.Low;
                    adaptTimer = Def.AdaptDelay;
                }
            }

            if (hitWindow <= 0f) hitsInWindow = 0;
            hitsInWindow++;
            hitWindow = 1.2f;

            if (State == St.Stagger && StateTime == 0f) return fits ? PunchResult.Opening : PunchResult.Hit;   // that cracked the plate
            if (finish)
            {
                Hud.Callout("BREAK!");
                Juice.I.HitStop(0.14f);
                AudioHub.I.Play(Sfx.Armor, 0.9f, 0.6f);
                if (Effects.I != null) Effects.I.Burst(HeadPos, 34, 4.5f);
                kickTorsoVel += new Vector3(0f, 0.3f, 2.2f);
                steadyLeft = 2.2f;
                Stagger(0.75f, true);
                return PunchResult.Opening;
            }
            if (fits)
            {
                OpenUp(Openings.Next(open, side, chins), Def.OpenTime * Mathf.Pow(Openings.Hurry, Chain), false);
                return PunchResult.Opening;
            }
            if (spot != Spot.None)
            {
                // The wrong punch: it lands, but it wakes the robot up.
                if (!rush) openLeft -= Openings.WrongPunch * openLen;
                return PunchResult.Hit;
            }

            // From cold there are only two ways in: one punch timed into its wind-up, or a whole combination landed. Anything
            // else just tells it where to put its hands, and it answers sooner.
            if (counter) OpenUp(high ? Spot.Chin : side == 0 ? Spot.HeadLeft : Spot.HeadRight, Def.OpenTime, true);
            else if (!committed && rush) Stagger(0.42f);
            else if (!committed && State == St.Taunt) OpenUp(Spot.Face, Def.OpenTime, true);
            else if (State == St.Idle && !Dummy)
            {
                if (combination && steadyLeft <= 0f)
                {
                    steadyLeft = 5f;
                    OpenUp(high ? Spot.Chin : side == 0 ? Spot.HeadRight : Spot.HeadLeft, Def.OpenTime * 0.85f, true);
                }
                else
                {
                    Guard = high ? Guard.High : Guard.Low;
                    guardTimer = Random.Range(Def.GuardMin, Def.GuardMax);
                    attackTimer -= 0.35f;
                }
            }
            else if (Dummy && loaded) Stagger(0.45f);

            return counter ? PunchResult.Counter : PunchResult.Hit;
        }

        void BreakPlate()
        {
            PlateOn = false;
            foreach (Part p in parts)
            {
                if (p.Spec.Tag != "plate") continue;
                Free(p, new Vector3(Random.Range(-0.6f, 0.6f), 1.5f, -1.4f), new Vector3(8f, 2f, 3f));
                p.Lost = true;
                // It stays on the canvas where it fell: out of the robot's frame, which turns and walks on without it.
                p.T.SetParent(transform.parent, true);
                p.Vel = transform.rotation * p.Vel;
                p.Pos = p.T.localPosition;
                p.Rot = p.T.localRotation;
            }
            AudioHub.I.Play(Sfx.Armor, 1f, 0.7f);
            AudioHub.I.Play(Sfx.Crash, 0.7f, 1.3f);
            if (Effects.I != null) Effects.I.Burst(transform.TransformPoint(rig.Pos[(int)Anchor.Head] + new Vector3(0, 0, -0.3f)), 40, 4f);
            Hud.Callout("PLATE CRACKED!");
            Stagger(0.8f, true);
        }

        /// <summary>Rocks it. Kept rocked too long it covers up and swings back, so no combination goes on for ever.</summary>
        void Stagger(float seconds, bool certain = false)
        {
            if (!certain && !Dummy)
            {
                if (steadyLeft > 0f) return;
                if (rockedFor > 2.2f)
                {
                    rockedFor = 0f;
                    steadyLeft = 1.2f;
                    comboLeft = 0;
                    Guard = Guard.High;
                    guardTimer = 1f;
                    attackTimer = 0.35f;
                    SetState(St.Idle);
                    Hud.Popup("IT COVERS UP");
                    return;
                }
            }
            staggerLen = seconds;
            comboLeft = 0;
            SetState(St.Stagger);
        }

        void Flash(Anchor a, float amount) => flash[(int)a] = Mathf.Max(flash[(int)a], amount);

        // ---------------------------------------------------------------- AI

        void SetState(St s)
        {
            State = s;
            StateTime = 0f;
        }

        /// <summary>The robots' punches are what open them up, so they come often.</summary>
        const float Tempo = 0.72f;

        void ResetAttackTimer(float scale = 1f) => attackTimer = Random.Range(Def.AttackMin, Def.AttackMax) * scale * Tempo;

        Attack Make(AttackKind kind, int side, float windupScale)
        {
            float wMul = kind == AttackKind.Jab ? 1f : kind == AttackKind.Hook ? 1.15f : kind == AttackKind.Upper ? 1.3f : 1.05f;
            float dMul = kind == AttackKind.Jab ? 1f : kind == AttackKind.Hook ? 1.3f : kind == AttackKind.Upper ? 1.6f : 1.1f;
            float strike = kind == AttackKind.Hook ? 0.17f : kind == AttackKind.Upper ? 0.16f : 0.13f;
            return new Attack { Kind = kind, Side = side, Windup = Def.Windup * wMul * windupScale, StrikeTime = strike, Damage = Def.Damage * dMul };
        }

        Attack CounterAttack()
        {
            PlayerRig pl = PlayerRig.I;
            int side = pl != null && pl.GuardHigh(0) && !pl.GuardHigh(1) ? 1 : pl != null && pl.GuardHigh(1) && !pl.GuardHigh(0) ? 0 : Random.Range(0, 2);
            return Make(AttackKind.Jab, side, 0.5f);
        }

        Attack Choose(float windupScale)
        {
            float[] w = (float[])Def.Weights.Clone();
            int side = Random.Range(0, 2);
            PlayerRig pl = PlayerRig.I;
            if (Def.Smart && pl != null)
            {
                bool hi0 = pl.GuardHigh(0), hi1 = pl.GuardHigh(1), lo0 = pl.GuardLow(0), lo1 = pl.GuardLow(1);
                if (pl.Ducking) w[(int)AttackKind.Upper] *= 4f;
                if (hi0 && hi1) { w[(int)AttackKind.Body] *= 3f; w[(int)AttackKind.Jab] *= 0.3f; w[(int)AttackKind.Hook] *= 0.3f; }
                if (lo0 || lo1) { w[(int)AttackKind.Jab] *= 2f; w[(int)AttackKind.Hook] *= 2f; w[(int)AttackKind.Body] *= 0.4f; }
                if (hi0 && !hi1) side = 1; else if (hi1 && !hi0) side = 0;
                if (lo0 && !lo1) side = 1; else if (lo1 && !lo0) side = 0;
            }
            float sum = 0f;
            foreach (float x in w) sum += x;
            float r = Random.value * sum;
            int kind = 0;
            for (int i = 0; i < w.Length; i++)
            {
                if (r < w[i]) { kind = i; break; }
                r -= w[i];
                kind = i;
            }
            Attack a = Make((AttackKind)kind, side, windupScale);
            a.Feint = Def.Feint > 0f && Random.value < Def.Feint;
            return a;
        }

        void StartAttack(Attack a, float windupOverride, int combo)
        {
            if (windupOverride > 0f) a.Windup = windupOverride;
            Current = a;
            comboLeft = combo;
            SetState(St.Windup);
            AudioHub.I.Play(Sfx.Chirp, 0.8f, a.Kind == AttackKind.Upper ? 0.8f : a.Kind == AttackKind.Hook ? 0.9f : 1f);
        }

        void Think(float dt)
        {
            switch (State)
            {
                case St.Idle:
                    guardTimer -= dt;
                    if (adaptTimer > 0f)
                    {
                        adaptTimer -= dt;
                        if (adaptTimer <= 0f) { Guard = adaptTo; guardTimer = Random.Range(Def.GuardMin, Def.GuardMax); zoneHits[0] = zoneHits[1] = 0; }
                    }
                    if (guardTimer <= 0f)
                    {
                        Guard = Random.value < Def.HighBias ? Guard.High : Guard.Low;
                        guardTimer = Random.Range(Def.GuardMin, Def.GuardMax);
                    }
                    if (Def.Special == Special.Vent)
                    {
                        ventTimer -= dt;
                        if (ventTimer <= 0f)
                        {
                            ventTimer = Random.Range(7f, 11f);
                            SetState(St.Taunt);
                            AudioHub.I.Play(Sfx.Whoosh, 1f, 0.5f);
                            break;
                        }
                    }
                    if (Charge.Low && !resting)
                    {
                        resting = true;
                        Hud.Popup("IT'S RUNNING LOW");
                    }
                    else if (resting && Charge.Level > 60f) resting = false;
                    if (!resting) attackTimer -= dt;
                    if (attackTimer <= 0f && !resting)
                    {
                        int combo = Def.ComboMax > 1 && Random.value < Def.ComboChance ? Random.Range(1, Def.ComboMax) : 0;
                        StartAttack(Choose(1f), 0f, combo);
                    }
                    break;

                case St.Windup:
                    if (StateTime >= Current.Windup)
                    {
                        if (Current.Feint)
                        {
                            SetState(St.Feint);
                            break;
                        }
                        Attack paid = Current;
                        paid.Damage *= Charge.Spend(Charge.CostOf(paid.Kind));
                        Current = paid;
                        strikeFrom = rig.Fist[Current.Side];
                        strikeAim = PlayerRig.I != null ? PlayerRig.I.HeadBase : PlayerRig.CamBase;
                        SetState(St.Strike);
                        AudioHub.I.Play(Sfx.Whoosh, 0.8f, 0.8f);
                    }
                    break;

                case St.Feint:
                    if (StateTime >= 0.3f)
                    {
                        Attack real = Choose(0.55f);
                        real.Feint = false;
                        real.Side = 1 - Current.Side;
                        StartAttack(real, 0f, comboLeft);
                    }
                    break;

                case St.Strike:
                    if (StateTime >= Current.StrikeTime) Impact();
                    break;

                case St.Recover:
                    if (StateTime >= recoverLen)
                    {
                        if (comboLeft > 0) StartAttack(Choose(0.6f), 0f, comboLeft - 1);
                        else { SetState(St.Idle); ResetAttackTimer(); }
                    }
                    break;

                case St.Stagger:
                    // Keep the attack clock running through a stagger, so a non-stop puncher still gets swung at.
                    if (StateTime >= staggerLen) { SetState(St.Idle); attackTimer = Mathf.Min(attackTimer, 0.7f); }
                    break;

                case St.Opened:
                    openLeft -= dt;
                    if (openLeft <= 0f) CloseUp();
                    break;

                case St.Taunt:
                    if (StateTime > 0.2f && StateTime < 1.4f && Effects.I != null && Random.value < 0.5f)
                        Effects.I.Steam(HeadPos + new Vector3(Random.Range(-0.2f, 0.2f), 0.15f, 0f));
                    if (StateTime >= 1.6f) { SetState(St.Idle); ResetAttackTimer(0.5f); }
                    break;
            }
        }

        void Impact()
        {
            DefenseResult r = PlayerRig.I != null ? PlayerRig.I.ResolveIncoming(Current, strikeAim) : DefenseResult.Evaded;
            switch (r)
            {
                case DefenseResult.Evaded:
                    Charge.Drain(Charge.Foiled);
                    OpenUp(Openings.After(Current.Kind, Current.Side, false), Def.OpenTime * 1.1f, true);
                    return;
                case DefenseResult.Blocked:
                    Charge.Drain(Charge.Foiled * 0.6f);
                    Flash(Anchor.Fist0 + Current.Side, 1f);
                    // In the middle of its own combination it keeps coming; the last punch of it is the one to answer.
                    if (comboLeft <= 0)
                    {
                        OpenUp(Openings.After(Current.Kind, Current.Side, true), Def.OpenTime * (PlayerRig.I.Perfect ? Openings.PerfectBonus : 1f), true);
                        return;
                    }
                    recoverLen = 0.4f;
                    break;
                default: recoverLen = 0.36f; break;
            }
            SetState(St.Recover);
        }

        // ---------------------------------------------------------------- the rig

        void Update()
        {
            if (Def == null || State == St.Offstage) return;
            float dt = Time.deltaTime;
            if (!Posed) StateTime += dt;
            if (hitWindow > 0f) hitWindow -= dt;
            if (!Posed) Charge.Tick(dt, State == St.Idle && !resting);
            if (steadyLeft > 0f) steadyLeft -= dt;
            if (coldFor > 0f) coldFor -= dt;
            if (State == St.Stagger) rockedFor += dt;
            else rockedFor = Mathf.Max(0f, rockedFor - dt * 1.5f);

            if (Posed) { }   // the gallery holds it where it was put
            else if (Fighting) Think(dt);
            else if (State == St.Windup || State == St.Strike || State == St.Feint) { SetState(St.Idle); ResetAttackTimer(); }
            else if ((State == St.Recover && StateTime > recoverLen) || (State == St.Stagger && StateTime > staggerLen) || State == St.Opened || (State == St.Taunt && StateTime > 1.6f))
                SetState(St.Idle);

            if (!Posed && (State == St.Assembling || State == St.Rising))
            {
                bool done = true;
                foreach (Part p in parts) if (!p.Lost && p.Mode != 0) done = false;
                if (done) { SetState(St.Idle); ResetAttackTimer(0.6f); guardTimer = 0.8f; }
            }

            Stalk(dt);
            Springs(dt);
            ComputeRig(dt, false);
            DriveParts(dt);
        }

        /// <summary>Turns to face the pilot and walks them down when they step out of its range.</summary>
        void Stalk(float dt)
        {
            PlayerRig pl = PlayerRig.I;
            // In a heap or getting up, the parts are where they fell: don't swing them round.
            if (pl == null || State == St.Down || State == St.KO || State == St.Rising || State == St.Assembling) return;
            Vector3 to = pl.HeadBase - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 1e-4f) return;
            float yaw = Mathf.Atan2(-to.x, -to.z) * Mathf.Rad2Deg;   // its front is -Z
            float turn = State == St.Strike ? 60f : 220f;              // committed to a punch, it turns slowly
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), turn * dt);

            bool walking = Fighting && (State == St.Idle || State == St.Windup || State == St.Recover);
            float dist = to.magnitude;
            if (walking && dist > ChaseRange)
            {
                Vector3 step = to / dist * Mathf.Min(WalkSpeed * dt, dist - PreferredRange);
                Vector3 p = transform.position + step;
                p.x = Mathf.Clamp(p.x, -2.4f, 2.4f);
                p.z = Mathf.Clamp(p.z, -1.4f, 2.0f);
                transform.position = p;
            }
        }

        void Springs(float dt)
        {
            const float k = 150f, c = 13f;
            kickHeadVel += (-k * kickHead - c * kickHeadVel) * dt;
            kickHead += kickHeadVel * dt;
            kickTorsoVel += (-k * kickTorso - c * kickTorsoVel) * dt;
            kickTorso += kickTorsoVel * dt;
            for (int i = 0; i < flash.Length; i++) flash[i] = Mathf.MoveTowards(flash[i], 0f, dt * 5f);

            if (slipLeft > 0f) { slipLeft -= dt; if (slipLeft <= 0f) slipTarget = 0f; }
            slipX = Mathf.Lerp(slipX, slipTarget, 1f - Mathf.Exp(-dt * 16f));
        }

        static float Sx(int s) => s == 0 ? -1f : 1f;

        void ComputeRig(float dt, bool snap)
        {
            Frame f = Def.Frame;
            float t = Time.time;
            bool stag = State == St.Stagger;
            float bob = Mathf.Sin(t * 2.4f) * 0.03f;
            float sway = Mathf.Sin(t * 1.3f) * 0.07f + slipX;

            // At rest it crouches a little toward the pilot, its left shoulder leading. A wind-up turns the punching
            // shoulder away; the strike throws it back through.
            float leanTarget = -7f, twistTarget = 9f;
            float drive = 0f;
            if (State == St.Windup)
            {
                float sx = Sx(Current.Side);
                twistTarget = Current.Kind == AttackKind.Hook ? -sx * 36f : -sx * 22f;
                leanTarget = Current.Kind == AttackKind.Upper ? -14f : Current.Kind == AttackKind.Body ? -12f : -4f;
            }
            else if (State == St.Strike)
            {
                twistTarget = Sx(Current.Side) * (Current.Kind == AttackKind.Hook ? 34f : 28f);
                leanTarget = Current.Kind == AttackKind.Upper ? -4f : -15f;
                drive = LungeFor(Current);
            }
            else if (stag) leanTarget = 12f;
            else if (State == St.Opened)
            {
                // It stands the way the gap says: head thrown back, turned off a temple, or stretched off its ribs.
                leanTarget = open == Spot.Chin ? 11f : open == Spot.Face ? 2f : Openings.IsHead(open) ? -10f : 3f;
                twistTarget = open == Spot.HeadLeft || open == Spot.BodyLeft ? -24f : open == Spot.HeadRight || open == Spot.BodyRight ? 24f : 0f;
            }
            else if (State == St.Victory) leanTarget = 6f + Mathf.Sin(t * 6f) * 3f;
            else if (State == St.Taunt) leanTarget = 10f;
            float blend = snap ? 1f : 1f - Mathf.Exp(-dt * (State == St.Strike ? 22f : 9f));
            lean = Mathf.Lerp(lean, leanTarget, blend);
            twist = Mathf.Lerp(twist, twistTarget, blend);
            headLift = Mathf.Lerp(headLift, State == St.Taunt ? 0.07f : 0f, snap ? 1f : 1f - Mathf.Exp(-dt * 12f));
            if (State == St.Strike) lunge = Mathf.Max(lunge, drive * Mathf.Clamp01(StateTime / Current.StrikeTime));
            else lunge = snap ? 0f : Mathf.Lerp(lunge, 0f, 1f - Mathf.Exp(-dt * 7f));

            Vector3 pelvis = new Vector3(sway, f.PelvisY + bob * 0.5f - lunge * 0.1f, -lunge);
            Quaternion pelvisRot = Quaternion.Euler(0f, twist * 0.4f, 0f);
            Quaternion torsoRot = Quaternion.Euler(lean, twist, -sway * 25f);
            Vector3 torso = pelvis + torsoRot * new Vector3(0f, f.TorsoLift, 0f) + kickTorso;
            Quaternion headRot = Quaternion.Slerp(torsoRot, Quaternion.identity, stag ? 0.2f : 0.75f) * Quaternion.Euler(-kickHead.z * 40f + (stag ? 14f : OpenSpot == Spot.Chin ? 16f : 0f), kickHead.x * 30f, -kickHead.x * 20f + (State == St.Taunt ? 12f : 0f));
            Vector3 head = torso + torsoRot * new Vector3(0f, f.Neck + bob * 0.3f + headLift, -0.02f) + kickHead;

            rig.Set(Anchor.Pelvis, pelvis, pelvisRot);
            rig.Set(Anchor.Torso, torso, torsoRot);
            rig.Set(Anchor.Head, head, headRot);
            for (int s = 0; s < 2; s++)
            {
                if (State == St.Strike && s == Current.Side)
                {
                    float u = Mathf.Clamp01(StateTime / Current.StrikeTime);
                    rig.Fist[s] = StrikePath(strikeFrom, transform.InverseTransformPoint(strikeAim), Current, Mathf.Pow(u, 1.5f));
                }
                else
                {
                    Vector3 target = FistTarget(s, head, torso, t);
                    float rate = State == St.Windup && s == Current.Side ? 11f : State == St.Recover ? 9f : 14f;
                    rig.Fist[s] = snap ? target : Vector3.Lerp(rig.Fist[s], target, 1f - Mathf.Exp(-dt * rate));
                }
            }
            Footwork(dt, snap);
            Rigging.Solve(Def, rig);
            shadow.localPosition = new Vector3(pelvis.x, 0.01f, pelvis.z);
        }

        /// <summary>How far it has to drive in for its arm to reach the pilot without coming off at the elbow.</summary>
        float LungeFor(Attack a)
        {
            Vector3 aim = transform.InverseTransformPoint(strikeAim);
            float arm = Def.Lengths[(int)Anchor.Bicep0 + a.Side] + Def.Lengths[(int)Anchor.Fore0 + a.Side];
            float shoulder = a.Kind == AttackKind.Upper ? 0.2f : 0.45f;   // the lean and the turn carry it this far already
            return Mathf.Clamp(-aim.z - 0.46f - arm - shoulder, 0f, 1.3f);
        }

        /// <summary>Plants each foot and steps it when the body has moved or turned off it, one foot at a time.</summary>
        void Footwork(float dt, bool snap)
        {
            for (int s = 0; s < 2; s++)
            {
                bool lead = s == 1;
                Vector3 home = Rigging.FootHome(Def, s) + new Vector3(slipX * 0.3f, 0f, -lunge * (lead ? 1.05f : 0.6f));
                Vector3 at = transform.TransformPoint(home);
                Quaternion turn = transform.rotation * Rigging.FootTurn(s);
                ref Step f = ref feet[s];
                if (snap)
                {
                    f.At = f.From = at;
                    f.Rot = f.FromRot = turn;
                    f.T = 1f;
                }
                else if (f.T >= 1f)
                {
                    bool off = (at - f.At).magnitude > StepWhenOff || Quaternion.Angle(turn, f.Rot) > 22f;
                    // Driving in, both feet go at once; otherwise the other one has to be down first.
                    if (off && (feet[1 - s].T >= 1f || State == St.Strike))
                    {
                        f.From = f.At;
                        f.FromRot = f.Rot;
                        f.T = 0f;
                    }
                }
                Vector3 p = f.At;
                Quaternion q = f.Rot;
                if (f.T < 1f)
                {
                    f.T = Mathf.Min(1f, f.T + dt / StepTime);
                    float e = f.T * f.T * (3f - 2f * f.T);
                    p = Vector3.Lerp(f.From, at, e) + Vector3.up * (Mathf.Sin(f.T * Mathf.PI) * StepLift);
                    q = Quaternion.Slerp(f.FromRot, turn, e);
                    if (f.T >= 1f)
                    {
                        f.At = at;
                        f.Rot = turn;
                    }
                }
                rig.Foot[s] = transform.InverseTransformPoint(p);
                rig.FootRot[s] = Quaternion.Inverse(transform.rotation) * q;
            }
        }

        Vector3 FistTarget(int s, Vector3 head, Vector3 torso, float t)
        {
            Frame f = Def.Frame;
            float sx = Sx(s);
            float glove = Mathf.Max(1f, Def.FistSize[s] * 0.88f);
            Vector3 high = head + new Vector3(sx * 0.19f * glove, -0.26f, -0.42f);
            Vector3 low = torso + new Vector3(sx * 0.17f * glove, -0.16f, -0.5f);
            Vector3 rest = torso + new Vector3(sx * f.ShoulderW * 0.9f, -0.28f, -0.22f);
            Vector3 orbit = Def.Special == Special.Orbit
                ? new Vector3(Mathf.Cos(t * 3f + s * Mathf.PI), Mathf.Sin(t * 3f + s * Mathf.PI), 0f) * 0.09f
                : new Vector3(0f, Mathf.Sin(t * 4f + s * 1.7f) * 0.025f, 0f);

            switch (State)
            {
                case St.Windup:
                    if (s == Current.Side) return WindupPose(Current, torso, head) + Random.insideUnitSphere * 0.012f;
                    return high + orbit;
                case St.Strike:
                case St.Recover:
                case St.Feint:
                    return rest;
                case St.Opened:
                {
                    bool temple = Openings.IsHead(open);
                    if (open == Spot.Face || open == Spot.Chin) return torso + new Vector3(sx * (f.ShoulderW + 0.24f), open == Spot.Chin ? -0.1f : -0.3f, -0.12f);
                    bool bare = s == (open == Spot.HeadLeft || open == Spot.BodyLeft ? 0 : 1);
                    if (!bare) return high;
                    return temple ? torso + new Vector3(sx * (f.ShoulderW + 0.1f), -0.42f, -0.12f)       // the hand is down
                                : torso + new Vector3(sx * (f.ShoulderW + 0.3f), 0.26f, -0.2f);                      // the arm is up and out
                }
                case St.Stagger:
                    return rest + new Vector3(sx * 0.1f, -0.15f, 0.1f);
                case St.Taunt:
                    return torso + new Vector3(sx * (f.ShoulderW + 0.35f), 0.1f + Mathf.Sin(t * 10f) * 0.05f, -0.05f);
                case St.Victory:
                    return head + new Vector3(sx * 0.45f, 0.45f + Mathf.Abs(Mathf.Sin(t * 5f + s)) * 0.12f, 0f);
                default:
                    return (Guard == Guard.High ? high : Guard == Guard.Low ? low : rest) + orbit;
            }
        }

        Vector3 WindupPose(Attack a, Vector3 torso, Vector3 head)
        {
            Frame f = Def.Frame;
            float sx = Sx(a.Side);
            switch (a.Kind)
            {
                case AttackKind.Hook: return torso + new Vector3(sx * (f.ShoulderW + 0.45f), f.ShoulderY + 0.05f, 0.05f);
                case AttackKind.Upper: return torso + new Vector3(sx * 0.32f, -0.55f, -0.15f);
                case AttackKind.Body: return torso + new Vector3(sx * (f.ShoulderW + 0.15f), -0.3f, 0.28f);
                default: return torso + new Vector3(sx * (f.ShoulderW * 0.85f), f.ShoulderY + 0.02f, 0.32f);
            }
        }

        /// <param name="cam">The pilot's head when the punch was thrown, in this robot's local space (it faces -Z).</param>
        static Vector3 StrikePath(Vector3 from, Vector3 cam, Attack a, float u)
        {
            float sx = Sx(a.Side);
            Vector3 to, ctrl;
            switch (a.Kind)
            {
                case AttackKind.Hook:
                    to = new Vector3(cam.x - sx * 0.04f, cam.y + 0.02f, cam.z + 0.46f);
                    ctrl = new Vector3(cam.x + sx * 1.4f, cam.y + 0.05f, cam.z + 1.5f);
                    break;
                case AttackKind.Upper:
                    to = new Vector3(cam.x + sx * 0.04f, cam.y - 0.05f, cam.z + 0.44f);
                    ctrl = new Vector3(cam.x + sx * 0.1f, cam.y - 1.0f, cam.z + 0.9f);
                    break;
                case AttackKind.Body:
                    to = new Vector3(cam.x + sx * 0.2f, cam.y - 0.74f, cam.z + 0.5f);
                    ctrl = Vector3.Lerp(from, to, 0.5f) + new Vector3(sx * 0.25f, -0.2f, 0f);
                    break;
                default:
                    to = new Vector3(cam.x + sx * 0.16f, cam.y - 0.03f, cam.z + 0.44f);
                    ctrl = Vector3.Lerp(from, to, 0.5f);
                    break;
            }
            float v = 1f - u;
            return v * v * from + 2f * v * u * ctrl + u * u * to;
        }

        void TargetOf(Part p, out Vector3 pos, out Quaternion rot, out Vector3 scale)
        {
            int a = (int)p.Spec.Anchor;
            pos = rig.Pos[a];
            rot = rig.Rot[a];
            scale = rig.ScaleOf(p.Spec);
        }

        void DriveParts(float dt)
        {
            float flicker = State == St.Windup && Mathf.Repeat(Time.time * 14f, 1f) < 0.5f ? 1.6f : 0f;
            foreach (Part p in parts)
            {
                if (!p.Go.activeSelf) continue;
                TargetOf(p, out Vector3 tp, out Quaternion tr, out Vector3 ts);
                switch (p.Mode)
                {
                    case 0:
                        Apply(p, tp, tr, ts);
                        break;
                    case 1:
                        p.Vel += Vector3.down * 9.5f * dt;
                        p.Pos += p.Vel * dt;
                        p.Rot = Quaternion.Euler(p.Spin * Mathf.Rad2Deg * dt) * p.Rot;
                        if (p.Pos.y < p.FloorY)
                        {
                            p.Pos.y = p.FloorY;
                            if (p.Vel.y < -1.2f) p.Vel = new Vector3(p.Vel.x * 0.5f, -p.Vel.y * 0.3f, p.Vel.z * 0.5f);
                            else p.Vel = Vector3.Lerp(p.Vel, Vector3.zero, dt * 6f);
                            p.Spin = Vector3.Lerp(p.Spin, Vector3.zero, dt * 6f);
                        }
                        p.Go.transform.localPosition = p.Pos;
                        p.Go.transform.localRotation = p.Rot;
                        if (p.Lost && p.Pos.y <= p.FloorY + 0.01f && p.Vel.sqrMagnitude < 0.01f) p.Vel = Vector3.zero;
                        break;
                    case 2:
                        p.BlendT += dt;
                        float u = Mathf.Clamp01((p.BlendT - p.BlendDelay) / p.BlendDur);
                        float e = u * u * (3f - 2f * u);
                        Apply(p, Vector3.Lerp(p.FromPos, tp, e), Quaternion.Slerp(p.FromRot, tr, e), Vector3.Lerp(p.FromScale, ts, e));
                        if (u >= 1f)
                        {
                            p.Mode = 0;
                            if (!p.Clinked)
                            {
                                p.Clinked = true;
                                AudioHub.I.Play(Sfx.Clink, 0.7f, 0.8f + p.Spec.Order * 0.08f);
                                if (Effects.I != null) Effects.I.Burst(transform.TransformPoint(tp), 4, 1.2f);
                            }
                        }
                        break;
                }

                float tint = 1f + flash[(int)p.Spec.Anchor];
                if (flicker > 0f && p.Spec.Anchor == Anchor.Fist0 + Current.Side) tint += flicker;
                if (p.Spec.Tag == "plate" && PlateOn) tint += flash[(int)Anchor.Head] * 0.5f;
                if (State == St.Opened)
                {
                    Anchor a = p.Spec.Anchor;
                    bool lit = Openings.IsHead(open) ? a == Anchor.Head : a == Anchor.Torso || a == Anchor.Waist;
                    if (lit) tint += 0.25f + 0.25f * Mathf.Sin(Time.time * 22f);
                }
                p.M.Tint = tint;
            }
        }

        void Apply(Part p, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            p.Pos = pos;
            p.Rot = rot;
            p.Scale = scale;
            p.T.localPosition = pos;
            p.T.localRotation = rot;
            p.T.localScale = scale;
        }

        void Free(Part p, Vector3 vel, Vector3 spin)
        {
            p.Mode = 1;
            p.Vel = vel;
            p.Spin = spin;
            p.Pos = p.T.localPosition;
            p.Rot = p.T.localRotation;
            p.Scale = p.T.localScale = Vector3.one;   // a limb that was stretched into a punch lets go of it
        }
    }
}
