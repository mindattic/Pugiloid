using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    public enum Guard { High, Low, Open }

    public struct Attack
    {
        public AttackKind Kind;
        public int Side;            // 0 = comes from the screen-left fist, 1 = screen-right
        public float Windup, StrikeTime, Damage;
        public bool Feint;
        public SpecialMove Move;    // set when it's the fighter's special (RSB-T37)
        public Answer Right;        // the one defence that works against it; Any for an ordinary punch
    }

    /// <summary>
    /// The robot across the ring (RSB-T2). It is a set of separate parts with no parenting between them: every frame
    /// the rig places the pelvis, chest, head, fists and feet from the frame sizes, the pose and the hit kicks, Rigging
    /// solves the joints between them, and each part rides its joint. Because the parts are independent they can fly in one by one to
    /// assemble at the bell, slump into a heap at a knockdown and snap back together on the count, or burst apart on
    /// a knockout. The AI telegraphs every punch: the fist pulls back to a pose that says which punch is coming,
    /// flickers bright and chirps. What it throws, its special and its quirk come from its Moveset (RSB-T37); this class
    /// only acts them out.
    /// </summary>
    public sealed partial class Opponent : MonoBehaviour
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
        /// <summary>It came out with a face plate on, whether or not it still has it.</summary>
        public bool Plated { get; private set; }
        public Moveset Moves { get; private set; }
        /// <summary>The special it's winding up or throwing, or null (RSB-T37).</summary>
        public SpecialMove Special => State == St.Windup || State == St.Strike ? Current.Move : null;
        /// <summary>How much of that wind-up is left (1..0).</summary>
        public float SpecialLeft => Special == null || State != St.Windup ? 0f : Mathf.Clamp01(1f - StateTime / Current.Windup);
        /// <summary>How often its special has caught the pilot this bout, and how often it's been answered.</summary>
        public int SpecialCaught { get; private set; }
        public int SpecialAnswered { get; private set; }
        public bool Raging => rageLeft > 0f;
        Mind mind;
        Sequence seq;                      // the sequence it's in the middle of, and which punch of it
        int seqStep, seqSide;
        int hitsLeft;                      // of a special that swings more than once
        bool clean;                        // nothing of that special has landed yet
        int beatsHeard;
        float rageLeft, tauntLen = 1.6f;
        bool tauntSteam, tapped;
        Effect pending;                    // its quirk has gone off, and it acts on it as soon as it's free to
        float hop, rise;                   // how far a tell has carried it back, and up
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
        public int ChainMax => Driven ? Bout.ChainMax : Def != null ? Def.Chain : 0;
        Spot open;
        float openLeft, openLen;
        int chins;
        float coldFor;                     // punches thrown at it on guard a moment ago

        /// <summary>Where the gap is, in the world.</summary>
        public Vector3 PosOf(Spot s)
        {
            Quaternion r = transform.rotation;
            switch (s)
            {
                case Spot.Face: return HeadPos + r * new Vector3(0f, 0.01f, -0.18f);
                case Spot.Chin: return HeadPos + r * new Vector3(0f, -0.17f, -0.15f);
                case Spot.HeadLeft: return HeadPos + r * new Vector3(-0.14f, 0.02f, -0.1f);
                case Spot.HeadRight: return HeadPos + r * new Vector3(0.14f, 0.02f, -0.1f);
                case Spot.BodyLeft: return TorsoPos + r * new Vector3(-0.2f * Def.Build.Torso, -0.14f, -0.14f);
                default: return TorsoPos + r * new Vector3(0.2f * Def.Build.Torso, -0.14f, -0.14f);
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
            tapped = false;
            baitLeft = 0f;
            allIn = beside = Spot.None;
            armOut = OnlyHand = -1;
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
        /// <summary>How close a fighter that hangs back comes to throw.</summary>
        const float StrikeRange = 2.7f;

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
        float shift, shiftVel, shiftTo, shiftFor, stepIn, stepTo;    // its weight, -1 on the rear foot .. 1 on the lead one, and a half step in or out
        float lean, twist, hips, dip, slipX, slipTarget, slipLeft, headLift;
        float guardTimer, attackTimer, adaptTimer, hitWindow, recoverLen, staggerLen;
        int comboLeft, hitsInWindow;
        float rockedFor, steadyLeft;     // how long it's been kept rocked, and how long it can't be again
        int[] zoneHits = new int[2];
        Guard adaptTo;
        float plateHp;
        Vector3 strikeFrom, strikeFromOther, strikeAim;   // strikeAim: where the pilot's head was when the punch was thrown (world)
        Transform shadow;

        void Awake()
        {
            if (I == null) I = this;       // ringside has a second one (RSB-T57)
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
            Driven = false;
            Def = def;
            Posed = false;
            Dummy = Sparring = TeachAllIn = TeachHooks = false;
            Found = allIn = Spot.None;
            baitLeft = 0f;
            breaking = false;
            lastRoute = -1;
            baited = tookBait = broke = allIns = lates = wentOver = wentUnder = hitArm = swept = sweptBack = 0;
            rockedFor = steadyLeft = 0f;
            Charge.Fit(def.ChargeSize);
            Charge.Reset();
            resting = false;
            ResetPosition();
            MaxHp = def.Hp;
            Hp = def.Hp;
            PlateOn = false;
            foreach (PartSpec spec in def.Parts) PlateOn |= spec.Tag == "plate";   // any robot can wear one (Robot Studio)
            Plated = PlateOn;
            Moves = Movesets.Of(def);
            mind = new Mind(Moves, () => Random.value);
            seq = null;
            SpecialCaught = SpecialAnswered = 0;
            rageLeft = hop = rise = 0f;
            pending = Effect.None;
            tapped = false;
            plateHp = def.PlateHp > 0f ? def.PlateHp : 14f;
            Guard = Guard.High;
            Active = false;
            kickHead = kickHeadVel = kickTorso = kickTorsoVel = Vector3.zero;
            shift = shiftVel = shiftTo = shiftFor = stepIn = stepTo = 0f;
            lean = twist = hips = dip = slipX = slipTarget = headLift = lunge = 0f;
            zoneHits[0] = zoneHits[1] = 0;
            for (int i = 0; i < flash.Length; i++) flash[i] = 0f;
            // Per-bout AI clocks: left over from the last bout they fired at once (a stale
            // guard switch, a stagger counted from old hits).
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
            Debug.Log("[ScrapJockey] " + def.Name + ": " + parts.Count + " parts built in " + built.ElapsedMilliseconds + " ms");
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
            rageLeft = 0f;
            breaking = false;
            pending = Effect.None;
            ResetAttackTimer(1f);
        }

        /// <summary>Damage wears off it at the same pace as the pilot (RSB-T103).</summary>
        public void Mend(float dt) => Hp = Mathf.Min(MaxHp, Hp + MaxHp * Fighter.Mend * dt);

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
                strikeFromOther = rig.Fist[1 - a.Side];
                strikeAim = PlayerRig.CamBase;
            }
            State = s;
            StateTime = s == St.Windup ? a.Windup * u : s == St.Strike ? a.StrikeTime * u : u;
        }

        public void Unpose() => Posed = false;

        /// <summary>An attack of the robot's own make (its wind-up time and damage), for the gallery.</summary>
        public Attack Sample(AttackKind kind, int side) => Make(kind, side, 1f);

        /// <summary>Its special, for the gallery.</summary>
        public Attack SampleSpecial() => MakeSpecial(Moves.Special);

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
            if (!rush) mind.Saw(side, type);
            if (Special != null && !Sparring) return PunchedInSpecial(side, type, power, rush);
            if (Baiting && !rush) return TookBait();
            if (State == St.Opened && !rush && armOut >= 0)
            {
                if (type == PunchType.Hook && side == armOut) return ArmInTheWay(side);
                if (Openings.Fits(beside, side, type)) open = beside;
                if (Openings.Fits(open, side, type)) { if (type == PunchType.Straight) wentOver++; else wentUnder++; }
            }

            // It sways off straights and uppercuts; a hook follows the sway.
            if (State == St.Idle && !rush && type != PunchType.Hook && Def.Slip > 0f && Random.value < Def.Slip)
            {
                slipTarget = side == 0 ? 0.42f : -0.42f;   // sway away from the punching fist
                slipLeft = 0.38f;
                Charge.Gain(Charge.Evaded);
                if (Fires(Trigger.Swayed)) Answer(Moves.Quirk.Reply, 1 - side);   // from the side it swayed to
                return PunchResult.Missed;
            }

            if (high && PlateOn)
            {
                Flash(Anchor.Head, 1.2f);
                kickHeadVel += new Vector3(0, 0, 0.25f);
                HeadTouched(true);
                return PunchResult.Armor;
            }

            bool guarded = State == St.Idle && ((high && Guard == Guard.High) || (!high && Guard == Guard.Low));
            // Early in a wind-up a hit is a counter and knocks the punch away; late in it the punch is committed:
            // the hit still lands, but the punch comes through anyway.
            // A punch thrown into a flurry isn't a counter: it has to be the one that was waited for.
            bool flurry = coldFor > 0f;
            if (!rush && State != St.Opened) coldFor = 0.9f;
            bool counter = !flurry && (State == St.Windup && !breaking && StateTime < Current.Windup * 0.6f) || State == St.Feint;
            bool committed = (State == St.Windup && !counter) || State == St.Strike;
            // A hook comes round the side of a high guard: it lands, softened.
            bool around = guarded && type == PunchType.Hook;
            bool outside = !rush && type == PunchType.Hook && PlayerRig.I != null && PlayerRig.I.FromOutside(side);
            // From the outside it isn't softened at all, and it opens it up as a whole combination would (RSB-T123).
            if (outside) { combination = true; Hud.Popup("FROM THE OUTSIDE!"); }
            if (guarded && !rush && !around)
            {
                Flash(Anchor.Fist0, 0.8f);
                Flash(Anchor.Fist1, 0.8f);
                kickTorsoVel += new Vector3(0, 0, 0.15f);
                Charge.Gain(Charge.Blocked);
                if (PlayerRig.I != null) PlayerRig.I.Charge.Drain(Charge.Foiled * 0.5f);
                HeadTouched(high);
                if (Sweeps(side, type)) return PunchResult.Blocked;
                // It counters more readily when it has seen the same punch three times running.
                if (State == St.Idle && Random.value < Def.Counter + (mind.Repeats >= 3 ? Moves.Punish : 0f))
                    StartAttack(CounterAttack(), 0.26f, 0);
                return PunchResult.Blocked;
            }

            if (State == St.Opened && OnlyHand >= 0 && !rush)
            {
                if (side != OnlyHand || type != PunchType.Straight)
                {
                    openLeft -= Openings.WrongPunch * openLen;
                    return PunchResult.Blocked;
                }
                sweptBack++;
            }

            // The dance: the punch that fits the gap, and what it does to it.
            bool all = State == St.Opened && !rush && allIn != Spot.None && Openings.Fits(allIn, side, type);
            if (all && AllInSpot == Spot.None) return TooLate();
            bool fits = all || State == St.Opened && !rush && Openings.Fits(open, side, type);
            Spot spot = State == St.Opened ? open : Spot.None;
            bool finish = false;
            float worth;
            if (fits)
            {
                Chain++;
                finish = !all && Chain >= Def.Chain;
                Found = all ? allIn : open;
                WentAllIn = all;
                worth = all ? AllInWorth : Openings.Worth(open) * (finish ? Openings.Finish : 1f);
                worth *= Prompts.Worth(Prompt);
                if (Found == Spot.Chin) { chins++; high = true; }
            }
            else worth = rush || counter || Dummy || State == St.Taunt || State == St.Stagger ? 1f : Openings.Chip;

            float dmg = worth * power * WearRate * (counter ? 1.6f : 1f) * (State == St.Taunt ? 1.4f : 1f) * (guarded && !outside ? (around && !rush ? 0.6f : 0.45f) : 1f);
            if (!high && PlateOn)
            {
                plateHp -= dmg;
                Flash(Anchor.Head, 0.6f);
                if (plateHp <= 0f) BreakPlate();
            }
            Hp = Dummy || Sparring ? MaxHp : Mathf.Max(0f, Hp - dmg);
            Charge.Drain(high ? Charge.HeadBlow : Charge.BodyBlow);
            HeadTouched(high);
            // A copycat's glove lights up: that's the hand, and the punch, that's coming back.
            if ((fits || counter) && !rush && mind.Felt(side, type)) Flash(Anchor.Fist0 + side, 2.5f);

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
            if (all)
            {
                // Everything on one punch: it lands like a break, and the chain is spent.
                allIns++;
                Hud.Callout("ALL IN!");
                Juice.I.HitStop(0.12f);
                AudioHub.I.Play(Sfx.Armor, 0.9f, 0.75f);
                if (Effects.I != null) Effects.I.Burst(PosOf(Found), 30, 4.2f);
                steadyLeft = 2.2f;
                Stagger(0.45f, true);
                return PunchResult.Opening;
            }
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
            if (fits && BreaksOut(side, type)) return PunchResult.Opening;
            if (fits && high && Fires(Trigger.HeadOpened))
            {
                Quirked();
                OpenUp(Moves.Quirk.Opens == Spot.BodyLeft && side == 1 ? Spot.BodyRight : Moves.Quirk.Opens, Moves.Quirk.Seconds, false);
                return PunchResult.Opening;
            }
            if (fits)
            {
                OpenUp(Openings.Next(open, side, chins), Def.OpenTime * Mathf.Pow(Openings.Hurry, Chain), false);
                OfferAllIn(side);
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
                    attackTimer -= Moves.Nettle;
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
            float strike = Punches.StrikeTime(kind);
            return new Attack { Kind = kind, Side = side, Windup = Def.Windup * wMul * windupScale, StrikeTime = strike, Damage = Def.Damage * dMul };
        }

        Attack CounterAttack()
        {
            PlayerRig pl = PlayerRig.I;
            int side = pl != null && pl.GuardHigh(0) && !pl.GuardHigh(1) ? 1 : pl != null && pl.GuardHigh(1) && !pl.GuardHigh(0) ? 0 : Random.Range(0, 2);
            return Make(AttackKind.Jab, side, 0.5f);
        }

        Attack MakeSpecial(SpecialMove m) => new Attack
        {
            Kind = m.Kind, Side = m.Side >= 0 ? m.Side : Random.Range(0, 2), Windup = m.Windup, StrikeTime = m.Strike,
            Damage = Def.Damage * m.Power, Move = m, Right = m.Right
        };

        static PilotView View()
        {
            PlayerRig pl = PlayerRig.I;
            if (pl == null) return default;
            return new PilotView
            {
                High0 = pl.GuardHigh(0), High1 = pl.GuardHigh(1), Low0 = pl.GuardLow(0), Low1 = pl.GuardLow(1),
                Ducking = pl.Ducking, Leaning = pl.Evading
            };
        }

        /// <summary>The next punch of the sequence it's in.</summary>
        void ThrowNext(int step)
        {
            seqStep = step;
            Blow b = seq.Blows[step];
            Attack a = Make(b.Kind, b.Other ? 1 - seqSide : seqSide, Moves.Even ? 1f : b.Speed);
            if (Raging) a.Windup *= 0.88f;
            a.Feint = b.Feint || (step == 0 && Def.Feint > 0f && Random.value < Def.Feint);
            StartAttack(a, 0f, seq.Blows.Length - 1 - step);
        }

        void StartAttack(Attack a, float windupOverride, int combo)
        {
            if (windupOverride > 0f) a.Windup = windupOverride;
            if (TeachHooks) { a = Make(AttackKind.Hook, a.Side, 1.2f); combo = 0; }
            breaking = false;
            Current = a;
            comboLeft = combo;
            SetState(St.Windup);
            AudioHub.I.Play(Sfx.Chirp, 0.8f, a.Kind == AttackKind.Upper ? 0.8f : a.Kind == AttackKind.Hook ? 0.9f : 1f);
        }

        void Think(float dt)
        {
            // Its special comes round by the clock, however busy it's kept.
            if (Special == null && mind.SpecialIn > 0f) mind.SpecialIn -= dt;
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
                    if (pending != Effect.None && ActOnQuirk()) break;
                    if (Raging)
                    {
                        // Hands down and swinging: it comes at you half as often again.
                        rageLeft -= dt;
                        Guard = Guard.Open;
                        guardTimer = rageLeft > 0f ? 1f : 0f;
                        attackTimer -= dt * 1.2f;
                    }
                    if (Charge.Low && !resting)
                    {
                        resting = true;
                        Hud.Popup("IT'S RUNNING LOW");
                    }
                    else if (resting && Charge.Level > 60f) resting = false;
                    if (!resting) attackTimer -= dt;
                    if (attackTimer < 0.4f && !tapped && !resting && mind.TapNext && !WantsSpecial())
                    {
                        tapped = true;
                        AudioHub.I.Play(Sfx.Clink, 0.9f, 1.3f);
                    }
                    if (attackTimer <= 0f && !resting)
                    {
                        tapped = false;
                        if (WantsSpecial()) StartSpecial();
                        else
                        {
                            seq = mind.Next(View(), MaxHp > 0f ? Hp / MaxHp : 1f, Def.Smart, out seqSide);
                            ThrowNext(0);
                        }
                    }
                    break;

                case St.Windup:
                    if (Current.Move != null && !TickTell()) break;
                    if (StateTime >= Current.Windup)
                    {
                        if (Current.Feint)
                        {
                            SetState(St.Feint);
                            break;
                        }
                        Attack paid = Current;
                        paid.Damage *= Charge.Spend(paid.Move != null ? paid.Move.Cost : Charge.CostOf(paid.Kind));
                        if (Fires(Trigger.Threw)) pending = Moves.Quirk.Does;
                        Current = paid;
                        strikeFrom = rig.Fist[Current.Side];
                        strikeFromOther = rig.Fist[1 - Current.Side];
                        // A charge was aimed when it began; anything else goes where the pilot is now.
                        if (paid.Right != ScrapJockey.Answer.Step) strikeAim = PlayerRig.I != null ? PlayerRig.I.HeadBase : PlayerRig.CamBase;
                        SetState(St.Strike);
                        AudioHub.I.Play(Sfx.Whoosh, 0.8f, 0.8f);
                    }
                    break;

                case St.Feint:
                    if (StateTime >= 0.3f)
                    {
                        // The real one comes from the other hand, and it's quick.
                        Blow b = Moves.Sequences[Random.Range(0, Moves.Sequences.Length)].Blows[0];
                        StartAttack(Make(b.Kind, 1 - Current.Side, 0.6f), 0f, comboLeft);
                    }
                    break;

                case St.Strike:
                    if (StateTime < Current.StrikeTime) break;
                    if (Current.Move != null) SpecialImpact();
                    else Impact();
                    break;

                case St.Recover:
                    if (StateTime >= recoverLen)
                    {
                        if (comboLeft > 0 && seq != null && seqStep + 1 < seq.Blows.Length) ThrowNext(seqStep + 1);
                        else { SetState(St.Idle); ResetAttackTimer(); }
                    }
                    break;

                case St.Stagger:
                    // Keep the attack clock running through a stagger, so a non-stop puncher still gets swung at.
                    if (StateTime >= staggerLen) { SetState(St.Idle); attackTimer = Mathf.Min(attackTimer, 0.7f); }
                    break;

                case St.Opened:
                    if (TickBait(dt)) break;
                    openLeft -= dt;
                    if (openLeft <= 0f) CloseUp();
                    break;

                case St.Taunt:
                    if (tauntSteam && StateTime > 0.2f && StateTime < tauntLen - 0.2f && Effects.I != null && Random.value < 0.5f)
                        Effects.I.Steam(HeadPos + new Vector3(Random.Range(-0.2f, 0.2f), 0.15f, 0f));
                    if (StateTime >= tauntLen) { SetState(St.Idle); ResetAttackTimer(0.5f); }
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
                    mind.Went(When.Missed);
                    if (Fires(Trigger.Missed)) { QuirkOpens(); return; }
                    LeaveGap(Openings.After(Current.Kind, Current.Side, false), Def.OpenTime * (Raging ? 1.4f : 1.1f));
                    return;
                case DefenseResult.Blocked:
                    Charge.Drain(Charge.Foiled * 0.6f);
                    Flash(Anchor.Fist0 + Current.Side, 1f);
                    mind.Went(When.Blocked);
                    mind.Break(Trigger.Missed);
                    Jar(PlayerRig.I.Blocked);
                    if (PlayerRig.I.Perfect && Fires(Trigger.PerfectBlocked)) { QuirkOpens(); return; }
                    // In the middle of its own combination it keeps coming; the last punch of it is the one to answer.
                    if (comboLeft <= 0)
                    {
                        LeaveArm(Def.OpenTime * (PlayerRig.I.Perfect ? Openings.PerfectBonus : 1f));
                        return;
                    }
                    recoverLen = 0.4f;
                    break;
                default:
                    mind.Went(When.Landed);
                    mind.Break(Trigger.Missed);
                    if (Fires(Trigger.Landed)) { pending = Moves.Quirk.Does; comboLeft = 0; }
                    recoverLen = 0.36f;
                    break;
            }
            SetState(St.Recover);
        }

        // ---------------------------------------------------------------- specials and quirks (RSB-T37)

        /// <summary>Ready, charged, not still answering something else, and the pilot is free to answer it.</summary>
        bool WantsSpecial() => !Sparring && !Dummy && !Raging && mind.SpecialIn <= 0f && Charge.Level >= Moves.Special.Cost
                               && PlayerRig.I != null && !PlayerRig.I.Rushing;

        void StartSpecial()
        {
            mind.SpecialThrown();
            seq = null;
            beatsHeard = 0;
            hitsLeft = Moves.Special.Hits;
            clean = true;
            strikeAim = PlayerRig.I != null ? PlayerRig.I.HeadBase : PlayerRig.CamBase;
            Current = MakeSpecial(Moves.Special);
            comboLeft = 0;
            SetState(St.Windup);
            Sound(Moves.Special.Cue, 0f);
        }

        static void Sound(Cue c, float along)
        {
            switch (c)
            {
                case Cue.Tick: AudioHub.I.Play(Sfx.Count, 1f, 0.9f + along * 0.5f); break;
                case Cue.Stamp: AudioHub.I.Play(Sfx.HeavyHit, 0.9f, 0.6f); Juice.I.Shake(0.03f); break;
                case Cue.Inhale: AudioHub.I.Play(Sfx.Whoosh, 1f, 0.4f); AudioHub.I.Play(Sfx.Danger, 0.6f, 0.7f); break;
                case Cue.Whirr: AudioHub.I.Play(Sfx.Rush, 0.9f, 0.8f); break;
                case Cue.Shriek: AudioHub.I.Play(Sfx.Danger, 0.9f, 1.4f); break;
                case Cue.Drone: AudioHub.I.Play(Sfx.Danger, 0.9f, 0.5f); break;
                default: AudioHub.I.Play(Sfx.Chirp, 1f); break;
            }
        }

        /// <summary>How far up its tell it has got: all the way at once, or a step on every beat.</summary>
        float TellStep(Tell t) => t.Beats == 0 ? 1f : Mathf.Min(1f, (Mathf.Floor(StateTime / Current.Windup * t.Beats) + 1f) / t.Beats);

        /// <summary>The beats and steam of a tell. False once it has turned into something else.</summary>
        bool TickTell()
        {
            SpecialMove m = Current.Move;
            int beat = m.Tell.Beats == 0 ? 0 : Mathf.Min(m.Tell.Beats - 1, (int)(StateTime / Current.Windup * m.Tell.Beats));
            if (beat > beatsHeard)
            {
                beatsHeard = beat;
                Sound(m.Cue, beat / (float)m.Tell.Beats);
            }
            if (m.Tell.Steam && Effects.I != null && Random.value < 0.35f)
                Effects.I.Steam(HeadPos + new Vector3(Random.Range(-0.2f, 0.2f), -0.1f, 0f));
            if (m.Right != ScrapJockey.Answer.HoldStill || StateTime < Current.Windup) return true;
            // Nobody took the bait: it reaches for a punch that isn't there.
            Charge.Spend(m.Cost);
            AudioHub.I.Play(Sfx.Whoosh, 0.9f, 0.7f);
            Answered();
            return false;
        }

        /// <summary>
        /// Punched while it winds up its special. It's braced: only the punch that's the right answer stops it, or a rush.
        /// Punching at a bait springs it.
        /// </summary>
        PunchResult PunchedInSpecial(int side, PunchType type, float power, bool rush)
        {
            SpecialMove m = Current.Move;
            bool high = type != PunchType.Upper, waiting = State == St.Windup;
            bool waited = coldFor <= 0f;                 // one punch, picked; not one of a flurry
            if (!rush) coldFor = 0.9f;
            if (waiting && m.Right == ScrapJockey.Answer.HoldStill && StateTime > SpecialMove.Grace)
            {
                Attack trap = Current;
                trap.Side = 1 - side;                    // round the arm that was thrown
                trap.Right = ScrapJockey.Answer.None;
                trap.Damage *= Charge.Spend(m.Cost);
                Current = trap;
                strikeFrom = rig.Fist[trap.Side];
                strikeAim = PlayerRig.I.HeadBase;
                SetState(St.Strike);
                AudioHub.I.Play(Sfx.Whoosh, 1f, 1.2f);
                return PunchResult.Blocked;
            }
            if (high && PlateOn)
            {
                Flash(Anchor.Head, 1.2f);
                return PunchResult.Armor;
            }
            bool stops = waiting && !rush && waited && m.Right == ScrapJockey.Answer.HitBody && !high && StateTime < Current.Windup * SpecialMove.StopBefore;
            float dmg = power * WearRate * (rush ? 1f : stops ? 1.6f : Openings.Chip);
            Hp = Mathf.Max(0f, Hp - dmg);
            Charge.Drain(high ? Charge.HeadBlow : Charge.BodyBlow);
            if (PlateOn)
            {
                plateHp -= dmg;
                if (plateHp <= 0f) { BreakPlate(); return PunchResult.Counter; }
            }
            Flash(high ? Anchor.Head : Anchor.Torso, 1.4f);
            if (high) kickHeadVel += new Vector3(side == 0 ? 0.4f : -0.4f, 0.2f, 0.8f);
            else kickTorsoVel += new Vector3(0f, 0.25f, stops ? 1.8f : 0.6f);
            if (stops)
            {
                Charge.Spend(m.Cost);
                Answered();
                return PunchResult.Counter;
            }
            if (rush && waiting) Stagger(0.42f, true);
            return PunchResult.Hit;
        }

        void SpecialImpact()
        {
            SpecialMove m = Current.Move;
            DefenseResult r = PlayerRig.I != null ? PlayerRig.I.ResolveIncoming(Current, strikeAim) : DefenseResult.Evaded;
            if (r == DefenseResult.Hit) clean = false;
            hitsLeft--;
            if (hitsLeft > 0 && Current.Right != ScrapJockey.Answer.None)
            {
                // Round again with the other fist.
                Attack next = Current;
                next.Side = 1 - Current.Side;
                Current = next;
                strikeFrom = rig.Fist[next.Side];
                SetState(St.Strike);
                AudioHub.I.Play(Sfx.Whoosh, 0.9f, 0.9f);
                return;
            }
            if (clean)
            {
                Answered();
                return;
            }
            SpecialCaught++;
            Hud.Popup(m.Hint);
            mind.Went(When.Landed);
            mind.Break(Trigger.Missed);
            if (Fires(Trigger.Landed)) pending = Moves.Quirk.Does;
            recoverLen = 0.7f;
            SetState(St.Recover);
        }

        /// <summary>Its special came to nothing: the biggest gap it ever leaves.</summary>
        void Answered()
        {
            SpecialMove m = Current.Move;
            SpecialAnswered++;
            Charge.Drain(Charge.Foiled * 1.5f);
            mind.Went(When.Missed);
            Hud.Popup("ANSWERED!");
            AudioHub.I.Play(Sfx.Armor, 0.8f, 0.7f);
            OpenUp(m.GapFor(Current.Side), m.OpenFor, true);
        }

        /// <summary>Counts toward its quirk; true when it goes off. The gym's robot has none.</summary>
        bool Fires(Trigger t) => !Sparring && !Dummy && mind.Count(t);

        void Quirked()
        {
            Hud.Popup(Moves.Quirk.Tell);
            AudioHub.I.Play(Sfx.Ready, 0.7f, 0.6f);
        }

        void HeadTouched(bool high)
        {
            if (!high) mind.Break(Trigger.HeadHit);
            else if (!Raging && Fires(Trigger.HeadHit)) pending = Moves.Quirk.Does;
        }

        /// <summary>Its quirk leaves it wide open.</summary>
        void QuirkOpens()
        {
            Quirked();
            OpenUp(Moves.Quirk.Opens, Moves.Quirk.Seconds, true);
        }

        /// <summary>Something its quirk was waiting to do. True when that takes it out of its guard.</summary>
        bool ActOnQuirk()
        {
            Effect e = pending;
            pending = Effect.None;
            Quirked();
            if (e == Effect.Rage)
            {
                rageLeft = Moves.Quirk.Seconds;
                attackTimer = Mathf.Min(attackTimer, 0.7f);
                AudioHub.I.Play(Sfx.Danger, 1f, 0.6f);
                if (Effects.I != null) Effects.I.Burst(HeadPos, 20, 2.5f);
                return false;
            }
            tauntSteam = e == Effect.Vent;
            tauntLen = Moves.Quirk.Seconds;
            SetState(St.Taunt);
            AudioHub.I.Play(Sfx.Whoosh, 1f, tauntSteam ? 0.5f : 1.3f);
            return true;
        }

        /// <summary>Straight back with the punch it always comes back with.</summary>
        void Answer(Sequence with, int side)
        {
            Quirked();
            seq = with;
            seqSide = side;
            ThrowNext(0);
        }

        /// <summary>Which way its head turns: a fighter that watches your hands looks at the one it's going for.</summary>
        float Glance()
        {
            int hand = !Driven && State == St.Idle && attackTimer < 0.7f && !Posed ? mind.Leaning : -1;
            return hand < 0 ? 0f : hand == 0 ? 26f : -26f;
        }

        Vector3 TellPose(SpecialMove m, int s, Vector3 torso, float t)
        {
            Tell p = m.Tell;
            bool first = m.Both || s == Current.Side;
            float sx = Sx(s), step = TellStep(p);
            var at = first ? new Vector3(p.X, p.Y, p.Z) : new Vector3(p.OtherX, p.OtherY, p.OtherZ);
            // Counted in, the fists climb from the chest.
            if (p.Beats > 0) at = Vector3.Lerp(new Vector3(0.05f, -0.2f, -0.35f), at, step);
            var off = new Vector3(sx * (Def.Frame.ShoulderW + at.x), at.y, at.z);
            var pos = torso + (first && p.Turn > 0f ? Quaternion.Euler(0f, twist, 0f) * off : off);
            if (p.Whirl > 0f) pos += new Vector3(Mathf.Cos(t * p.Whirl + s * Mathf.PI), Mathf.Sin(t * p.Whirl + s * Mathf.PI), 0f) * 0.2f;
            if (first && !p.Dark) pos += Random.insideUnitSphere * (0.02f * StateTime / Current.Windup);
            return pos;
        }


        // ---------------------------------------------------------------- the rig

        void Update()
        {
            if (Def == null || State == St.Offstage) return;
            float dt = Time.deltaTime;
            // Jarred by a block, it winds up and answers a little slower; a punch on its way comes at full speed, and a gap keeps its length.
            float pace = jarred > 0f && State != St.Strike && State != St.Opened ? JarredPace : 1f;
            if (jarred > 0f && State != St.Opened) jarred -= dt;
            if (!Posed) StateTime += dt * pace;
            if (hitWindow > 0f) hitWindow -= dt;
            if (Driven)
            {
                NetTick(dt);
                Springs(dt);
                ComputeRig(dt, false);
                DriveParts(dt);
                return;
            }
            if (!Posed) Charge.Tick(dt, State == St.Idle && !resting);
            if (steadyLeft > 0f) steadyLeft -= dt;
            if (coldFor > 0f) coldFor -= dt;
            if (sweepRest > 0f) sweepRest -= dt;
            if (State == St.Stagger) rockedFor += dt;
            else rockedFor = Mathf.Max(0f, rockedFor - dt * 1.5f);

            if (Posed) { }   // the gallery holds it where it was put
            else if (Fighting) Think(dt * pace);
            else if (State == St.Windup || State == St.Strike || State == St.Feint) { SetState(St.Idle); ResetAttackTimer(); }
            else if ((State == St.Recover && StateTime > recoverLen) || (State == St.Stagger && StateTime > staggerLen) || State == St.Opened || (State == St.Taunt && StateTime > tauntLen))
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
            float turn = Current.Right == ScrapJockey.Answer.Step && Special != null ? 12f : State == St.Strike ? 60f : 220f;   // committed to a punch, it turns slowly
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), turn * dt);

            // It doesn't walk through a special: where it stood when it began is where it comes from.
            bool walking = Fighting && Special == null && (State == St.Idle || State == St.Windup || State == St.Recover);
            float dist = to.magnitude;
            // One that works from outside still has to come in to hit.
            float range = State == St.Windup ? Mathf.Min(Moves.Range, StrikeRange) : Moves.Range;
            float speed = Moves.Walk * (Raging ? 1.4f : 1f);
            bool closing = dist > range + (State == St.Windup ? 0.02f : 0.2f), leaving = Moves.FliesOut && State == St.Idle && dist < range - 0.12f;
            if (walking && (closing || leaving))
            {
                Vector3 step = to / dist * (closing ? Mathf.Min(speed * dt, dist - range) : -Mathf.Min(speed * dt, range - dist));
                Vector3 p = transform.position + step;
                p.x = Mathf.Clamp(p.x, -2.4f, 2.4f);
                p.z = Mathf.Clamp(p.z, -1.4f, 2.0f);
                transform.position = p;
            }
            else if (walking && State == St.Idle && !Sparring)
            {
                // Close enough: it circles, one way and then the other (RSB-T124).
                circleFor -= dt;
                if (circleFor <= 0f)
                {
                    circleFor = Random.Range(1.2f, 3f);
                    circle = Random.Range(-1, 2);
                }
                Vector3 p = transform.position + new Vector3(to.z, 0f, -to.x) / dist * (circle * speed * 0.3f * dt);
                transform.position = new Vector3(Mathf.Clamp(p.x, -2.4f, 2.4f), p.y, Mathf.Clamp(p.z, -1.4f, 2.0f));
            }
        }

        float circleFor;
        int circle;

        void Springs(float dt)
        {
            const float k = 150f, c = 13f;
            kickHeadVel += (-k * kickHead - c * kickHeadVel) * dt;
            kickHead += kickHeadVel * dt;
            kickTorsoVel += (-k * kickTorso - c * kickTorsoVel) * dt;
            kickTorso += kickTorsoVel * dt;
            ShiftWeight(Mathf.Min(dt, 0.04f));
            for (int i = 0; i < flash.Length; i++) flash[i] = Mathf.MoveTowards(flash[i], 0f, dt * 5f);

            if (slipLeft > 0f) { slipLeft -= dt; if (slipLeft <= 0f) slipTarget = 0f; }
            slipX = Mathf.Lerp(slipX, slipTarget, 1f - Mathf.Exp(-dt * 16f));
        }

        /// <summary>
        /// A boxer is never still (RSB-T104): the weight goes from one foot to the other and back, sometimes only halfway, never quite in
        /// time, with a half step in or out now and then. It goes on just the same whatever it means to throw, so it gives nothing away.
        /// A punch loads the foot on its own side and drives off it.
        /// </summary>
        void ShiftWeight(float dt)
        {
            float to = 0f;
            bool loose = State == St.Idle || State == St.Feint || State == St.Recover;
            if (Posed) { }
            else if (loose)
            {
                shiftFor -= dt;
                if (shiftFor <= 0f)
                {
                    float full = Random.Range(0.6f, 1f);
                    shiftTo = Random.value < 0.78f ? (shiftTo > 0f ? -full : full) : shiftTo * Random.Range(-0.3f, 0.5f);
                    shiftFor = Random.Range(0.28f, 0.75f) / Mathf.Clamp(Moves.SwayRate / 1.5f, 0.65f, 1.5f);
                    if (Random.value < 0.35f) stepTo = Random.Range(-0.13f, 0.17f);
                }
                to = shiftTo * Moves.Shift;
            }
            else if (State == St.Windup) to = Sx(Current.Side) * 0.8f;
            else if (State == St.Strike) to = -Sx(Current.Side);
            // A spring, a little loose: it sinks into each foot and comes off it.
            shiftVel += ((to - shift) * 60f - shiftVel * 12f) * dt;
            shift += shiftVel * dt;
            stepIn = Mathf.MoveTowards(stepIn, loose && !Posed ? stepTo * Moves.Shift : 0f, dt * 0.5f);
        }

        /// <summary>
        /// The nearest place to <paramref name="fist"/> a boxer's shoulder lets it go (RSB-T101). Up by the shoulder a fist hardly goes behind the
        /// line of the chest, and down by the hip only a little way; it can't be inside the chest, or further off than the arm is long.
        /// What puts a fist well back is the turn of the body.
        /// </summary>
        static Vector3 Within(Vector3 fist, Vector3 shoulder, Quaternion chest, float side, float arm)
        {
            Vector3 d = Quaternion.Inverse(chest) * (fist - shoulder);
            d.x *= side;
            float behind = Mathf.Lerp(0.03f, 0.24f, Mathf.InverseLerp(-0.2f, -0.5f, d.y));
            float across = Mathf.InverseLerp(0f, -0.12f, d.x) * Mathf.InverseLerp(0.4f, 0.25f, d.y);
            d.z = Mathf.Min(d.z, Mathf.Lerp(behind, -0.22f, across));
            d = Vector3.ClampMagnitude(d, arm * 0.985f);
            d.x *= side;
            return shoulder + chest * d;
        }

        static float Sx(int s) => s == 0 ? -1f : 1f;

        void ComputeRig(float dt, bool snap)
        {
            Frame f = Def.Frame;
            float t = Time.time;
            bool stag = State == St.Stagger;
            float bob = Mathf.Sin(t * Moves.BobRate) * Moves.Bob;
            float sway = Mathf.Sin(t * Moves.SwayRate) * Moves.Sway + slipX;

            // At rest it crouches a little toward the pilot, its left shoulder leading. A wind-up turns the hips and chest so the
            // punching shoulder goes away, and dips that side for a low punch; the strike throws it all back through, hips first
            // (RSB-T101, from film of boxers on the bag).
            float leanTarget = Moves.Lean, twistTarget = 9f, dipTarget = 0f;
            bool both = Current.Move != null && Current.Move.Both;
            float drive = 0f;
            Tell tell = State == St.Windup && Current.Move != null ? Current.Move.Tell : null;
            if (tell != null)
            {
                leanTarget = tell.Lean * TellStep(tell);
                twistTarget = -Sx(Current.Side) * tell.Turn;
            }
            else if (State == St.Windup)
            {
                float sx = Sx(Current.Side);
                // The rear shoulder has further to come than the lead one, which is in front already.
                twistTarget = -sx * (Current.Kind == AttackKind.Hook ? 48f : Current.Kind == AttackKind.Upper ? 38f : Current.Kind == AttackKind.Body ? 42f : Current.Side == 0 ? 42f : 26f);
                leanTarget = Current.Kind == AttackKind.Upper ? -14f : Current.Kind == AttackKind.Body ? -12f : -4f;
                dipTarget = -sx * (Current.Kind == AttackKind.Upper ? 13f : Current.Kind == AttackKind.Body ? 10f : 3f);
            }
            else if (State == St.Strike)
            {
                twistTarget = both ? 0f : Sx(Current.Side) * (Current.Kind == AttackKind.Hook ? 50f : Current.Kind == AttackKind.Upper ? 32f : 38f);
                leanTarget = Current.Kind == AttackKind.Upper ? -4f : -15f;
                drive = LungeFor(Current);
            }
            else if (stag) leanTarget = 12f;
            else if (State == St.Opened)
            {
                // It stands the way the gap says: head thrown back, turned off a temple, or stretched off its ribs.
                leanTarget = open == Spot.Chin ? 11f : open == Spot.Face ? 2f : Openings.IsHead(open) ? -10f : 3f;
                if (armOut >= 0) { leanTarget = -9f; twistTarget = Sx(armOut) * 30f; }     // the shoulder that threw is still round
                else twistTarget = open == Spot.HeadLeft || open == Spot.BodyLeft ? -24f : open == Spot.HeadRight || open == Spot.BodyRight ? 24f : 0f;
            }
            else if (State == St.Victory) leanTarget = 6f + Mathf.Sin(t * 6f) * 3f;
            else if (State == St.Taunt) leanTarget = 10f;
            if (Driven) leanTarget -= net.View.Duck * 12f;
            float blend = snap ? 1f : 1f - Mathf.Exp(-dt * (State == St.Strike ? 22f : 9f));
            lean = Mathf.Lerp(lean, leanTarget, blend);
            twist = Mathf.Lerp(twist, twistTarget, blend);
            dip = Mathf.Lerp(dip, dipTarget, blend);
            // The spine only has so much turn in it: past that the hips have to go round too.
            hips = Mathf.Lerp(hips, twistTarget * 0.6f, snap ? 1f : 1f - Mathf.Exp(-dt * (State == St.Strike ? 36f : 9f)));
            hips = Mathf.Clamp(hips, twist - 38f, twist + 38f);
            headLift = Mathf.Lerp(headLift, State == St.Taunt ? 0.07f : 0f, snap ? 1f : 1f - Mathf.Exp(-dt * 12f));
            if (State == St.Strike) lunge = Mathf.Max(lunge, drive * Mathf.Clamp01(StateTime / Current.StrikeTime));
            else lunge = snap ? 0f : Mathf.Lerp(lunge, 0f, 1f - Mathf.Exp(-dt * 7f));

            float ease = snap ? 1f : 1f - Mathf.Exp(-dt * 8f);
            hop = Mathf.Lerp(hop, tell != null ? tell.Back : 0f, ease);
            rise = Mathf.Lerp(rise, tell != null ? tell.Rise * TellStep(tell) : 0f, ease);

            Vector3 pelvis = new Vector3(sway + shift * 0.15f, f.PelvisY + bob * 0.5f - lunge * 0.1f + rise - Mathf.Abs(shift) * 0.045f, hop + stepIn - shift * 0.08f - lunge);
            if (Driven && State != St.Down && State != St.KO) pelvis.y += net.View.Tall * 0.05f - net.View.Duck * 0.4f;
            float loosened = State == St.Windup || State == St.Strike ? 0f : 1f;
            Quaternion pelvisRot = Quaternion.Euler(0f, hips - shift * 9f, -shift * 5f);
            Quaternion torsoRot = Quaternion.Euler(lean, twist + shift * 13f * loosened, dip - sway * 25f - shift * 6f);
            Vector3 torso = pelvis + torsoRot * new Vector3(0f, f.TorsoLift, 0f) + kickTorso;
            Quaternion headRot = Quaternion.Slerp(torsoRot, Quaternion.identity, stag ? 0.2f : 0.75f) * Quaternion.Euler(-kickHead.z * 40f + (stag ? 14f : OpenSpot == Spot.Chin ? 16f : 0f), kickHead.x * 30f + Glance(), -kickHead.x * 20f + (State == St.Taunt ? 12f : 0f));
            Vector3 head = torso + torsoRot * new Vector3(0f, f.Neck + bob * 0.3f + headLift, -0.02f) + kickHead;

            rig.Set(Anchor.Pelvis, pelvis, pelvisRot);
            rig.Set(Anchor.Torso, torso, torsoRot);
            rig.Set(Anchor.Head, head, headRot);
            for (int s = 0; s < 2; s++)
            {
                Vector3 shoulder = torso + torsoRot * new Vector3(Sx(s) * f.ShoulderW, f.ShoulderY, 0f);
                float arm = Def.Lengths[(int)Anchor.Bicep0 + s] + Def.Lengths[(int)Anchor.Fore0 + s];
                bool hooking = (State == St.Windup || State == St.Strike) && Current.Kind == AttackKind.Hook && (s == Current.Side || both);
                rig.Flare[s] = Mathf.Lerp(rig.Flare[s], hooking ? 1f : 0f, blend);
                if (State == St.Strike && (s == Current.Side || both))
                {
                    float u = Mathf.Clamp01(StateTime / Current.StrikeTime);
                    Attack a = Current;
                    a.Side = s;
                    rig.Fist[s] = StrikePath(s == Current.Side ? strikeFrom : strikeFromOther, transform.InverseTransformPoint(strikeAim), a, Mathf.Pow(u, 1.5f));
                    // On the end of its arm until the lunge has brought it into reach.
                    rig.Fist[s] = Vector3.Lerp(Within(rig.Fist[s], shoulder, torsoRot, Sx(s), arm), rig.Fist[s], Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, u)));
                }
                else
                {
                    Vector3 target = FistTarget(s, head, torso, t);
                    float rate = State == St.Windup && s == Current.Side ? 11f : State == St.Recover ? 9f : 14f;
                    rig.Fist[s] = snap ? target : Vector3.Lerp(rig.Fist[s], target, 1f - Mathf.Exp(-dt * rate));
                    rig.Fist[s] = Within(rig.Fist[s], shoulder, torsoRot, Sx(s), arm);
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
            float shoulder = a.Kind == AttackKind.Upper ? 0.2f : a.Move != null && a.Move.Both ? 0.28f : 0.45f;   // the lean and the turn carry it this far already
            return Mathf.Clamp(-aim.z - 0.46f - arm - shoulder, 0f, 1.3f);
        }

        /// <summary>Plants each foot and steps it when the body has moved or turned off it, one foot at a time.</summary>
        void Footwork(float dt, bool snap)
        {
            for (int s = 0; s < 2; s++)
            {
                bool lead = s == 1;
                Vector3 home = Rigging.FootHome(Def, s) + new Vector3(slipX * 0.3f, 0f, hop + stepIn - lunge * (lead ? 1.05f : 0.6f));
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
                // The foot with no weight on it comes up on its ball.
                float free = State == St.Down || State == St.KO ? 0f : Mathf.Clamp01(-Sx(s) * shift - 0.15f);
                q *= Quaternion.Euler(-20f * free, 0f, 0f);
                p += Vector3.up * (0.045f * free);
                rig.Foot[s] = transform.InverseTransformPoint(p);
                rig.FootRot[s] = Quaternion.Inverse(transform.rotation) * q * Quaternion.Euler(0f, hips * 0.5f, 0f);     // the feet pivot on the ball with the hips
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
            high.y -= Moves.HandDrop;
            if (tapped) high.x = low.x = head.x + sx * 0.07f * glove;   // its gloves knock together
            Vector3 orbit = Moves.Circle > 0f
                ? new Vector3(Mathf.Cos(t * 3f + s * Mathf.PI), Mathf.Sin(t * 3f + s * Mathf.PI), 0f) * Moves.Circle
                : new Vector3(0f, Mathf.Sin(t * 4f + s * 1.7f) * 0.025f, 0f);

            switch (State)
            {
                case St.Windup:
                    if (Current.Move != null) return TellPose(Current.Move, s, torso, t);
                    if (s == Current.Side) return WindupPose(Current, torso, head) + Random.insideUnitSphere * 0.012f;
                    return high + orbit;
                case St.Strike:
                case St.Recover:
                case St.Feint:
                    return rest;
                case St.Opened:
                    if (OnlyHand >= 0 && s == 1 - OnlyHand)      // the arm that swept the punch away is still out to that side
                        return torso + new Vector3(sx * (f.ShoulderW + 0.34f), f.ShoulderY - 0.08f, -0.42f);
                    if (s == armOut && !Baiting)
                    {
                        // Caught, and still out on the end of it: over it or under it, but not through it.
                        bool lowBlow = Current.Kind == AttackKind.Body;
                        return torso + new Vector3(sx * f.ShoulderW * 0.8f, lowBlow ? -0.2f : f.ShoulderY - 0.04f, -0.72f);
                    }
                    return Baiting ? Vector3.Lerp(OpenHand(s, high, torso), high, 0.55f) : OpenHand(s, high, torso);
                case St.Stagger:
                    return rest + new Vector3(sx * 0.1f, -0.15f, 0.1f);
                case St.Taunt:
                    // Venting, its arms hang out; showing off, they're flung up wide.
                    return torso + new Vector3(sx * (f.ShoulderW + 0.35f), (tauntSteam ? 0.1f : 0.5f) + Mathf.Sin(t * 10f) * 0.05f, -0.05f);
                case St.Victory:
                    return head + new Vector3(sx * 0.45f, 0.45f + Mathf.Abs(Mathf.Sin(t * 5f + s)) * 0.12f, 0f);
                default:
                    if (Driven) return (NetHigh(s) ? high : NetLow(s) ? low : Vector3.Lerp(rest, high, 0.3f)) + orbit;
                    return (Guard == Guard.High ? high : Guard == Guard.Low ? low : rest) + orbit;
            }
        }

        /// <summary>Where its hands are while a gap is open: one hangs away from it, and the way it hangs says which gap it is.</summary>
        Vector3 OpenHand(int s, Vector3 high, Vector3 torso)
        {
            float sx = Sx(s), shoulder = Def.Frame.ShoulderW;
            if (open == Spot.Face || open == Spot.Chin) return torso + new Vector3(sx * (shoulder + 0.24f), open == Spot.Chin ? -0.1f : -0.3f, -0.12f);
            bool bare = s == (open == Spot.HeadLeft || open == Spot.BodyLeft ? 0 : 1);
            if (!bare) return high;
            return Openings.IsHead(open) ? torso + new Vector3(sx * (shoulder + 0.1f), -0.42f, -0.12f)       // the hand is down
                                         : torso + new Vector3(sx * (shoulder + 0.3f), 0.26f, -0.2f);         // the arm is up and out
        }

        Vector3 WindupPose(Attack a, Vector3 torso, Vector3 head)
        {
            // Off the chest, and turned with it: the fist stays in front of its own shoulder, and the body takes it back.
            Frame f = Def.Frame;
            float sx = Sx(a.Side);
            Vector3 at;
            switch (a.Kind)
            {
                case AttackKind.Hook: at = new Vector3(f.ShoulderW + 0.3f, f.ShoulderY - 0.02f, -0.14f); break;
                case AttackKind.Upper: at = new Vector3(f.ShoulderW, -0.42f, -0.16f); break;
                case AttackKind.Body: at = new Vector3(f.ShoulderW + 0.1f, -0.28f, -0.02f); break;
                default: at = new Vector3(f.ShoulderW + 0.02f, f.ShoulderY - 0.03f, -0.2f); break;
            }
            at.x *= sx;
            return torso + Quaternion.Euler(0f, twist, dip) * at;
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
            SpecialMove telling = State == St.Windup ? Current.Move : null;
            float flicker = State == St.Windup && telling == null && Mathf.Repeat(Time.time * 14f, 1f) < 0.5f ? 1.6f : 0f;
            // The fist that's coming, from its first twitch until it has landed; both, for a blow with both or while they're bait.
            bool coming = State == St.Strike || State == St.Windup && !(telling != null && telling.Tell.Dark), pair = Current.Move != null && Current.Move.Both;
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
                if (telling != null && telling.Tell.Dark) tint *= Mathf.Lerp(1f, 0.16f, Mathf.Clamp01(StateTime * 5f));   // its lights go out
                else if (telling != null && (p.Spec.Anchor == Anchor.Fist0 + Current.Side || (telling.Both && (p.Spec.Anchor == Anchor.Fist0 || p.Spec.Anchor == Anchor.Fist1))))
                    tint += (telling.Tell.Shine ? 1.8f : 1f) * StateTime / Current.Windup + (Mathf.Repeat(Time.time * 9f, 1f) < 0.5f ? 0.5f : 0f);
                if (Raging && p.Spec.Anchor == Anchor.Head) tint += 0.9f + 0.5f * Mathf.Sin(Time.time * 18f);
                if (p.Spec.Tag == "plate" && PlateOn) tint += flash[(int)Anchor.Head] * 0.5f;
                if (State == St.Opened)
                {
                    Anchor a = p.Spec.Anchor;
                    if (Baiting && (a == Anchor.Fist0 || a == Anchor.Fist1)) tint += Mathf.Repeat(Time.time * 12f, 1f) < 0.5f ? 1.6f : 0.4f;
                    bool lit = !Baiting && (Openings.IsHead(open) ? a == Anchor.Head : a == Anchor.Torso || a == Anchor.Waist);
                    if (lit) tint += 0.25f + 0.25f * Mathf.Sin(Time.time * 22f);
                }
                p.M.Tint = tint;
                Anchor on = p.Spec.Anchor;
                bool fist = on == Anchor.Fist0 || on == Anchor.Fist1;
                p.M.Danger = fist && (Baiting || coming && (pair || on == Anchor.Fist0 + Current.Side));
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
