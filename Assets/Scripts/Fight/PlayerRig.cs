using UnityEngine;

namespace ServoBout
{
    /// <summary>
    /// The pilot's side of the ring (RSB-T2): the camera is the robot's head and the two gauntlets in front of it are
    /// its fists, each driven by its own keys. A fist can jab high, punch low, or hold a high or low guard; the head
    /// can dodge left or right and duck. Blocks and evasions charge the Rush meter; when it is full, the next punch
    /// becomes a ten-hit flurry that leaves you unguarded while it runs.
    /// </summary>
    public sealed class PlayerRig : MonoBehaviour
    {
        public static PlayerRig I { get; private set; }

        public static readonly Vector3 CamBase = new Vector3(0f, 1.72f, -2.7f);
        static readonly Vector3 LookAt = new Vector3(0f, 1.52f, 0f);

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

        public bool Ducking => duck > 0.6f;
        public bool Evading => dodgeT >= 0f && DodgeCurve(dodgeT) > 0.5f;
        public float DuckAmount => duck;

        enum FS { Idle, Out, Hold, Back }

        sealed class Fist
        {
            public Transform T;
            public MeshRenderer R;
            public FS S;
            public float T0;
            public bool High;
            public bool Resolved;
            public PunchResult Result;
            public Vector3 Pos;
            public Quaternion Rot;
            public bool GuardHigh, GuardLow;
            public float Flash;
        }

        readonly Fist[] fists = new Fist[2];
        float duck, dodgeT = -1f, dodgeDir, stun, kickZ, kickZVel, downBlend;
        int rushLeft;
        bool rushOn;
        bool rushHigh;
        float rushNext;
        int rushSide;

        static float Sx(int s) => s == 0 ? -1f : 1f;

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
                GameObject go = BuildGauntlet(Sx(s)).Make(s == 0 ? "LeftFist" : "RightFist", camGo.transform);
                go.transform.localScale = Vector3.one * 0.75f;
                fists[s] = new Fist { T = go.transform, R = go.GetComponent<MeshRenderer>() };
                fists[s].Pos = RestPose(s, false, false, out fists[s].Rot);
            }
            PlaceCamera(0f, true);
        }

        static ShapeBuilder BuildGauntlet(float sx)
        {
            var sb = new ShapeBuilder();
            // Knuckles face +Z (away from the pilot); the forearm runs back and down out of the frame.
            sb.Box(new Vector3(0f, 0f, 0f), new Vector3(0.2f, 0.17f, 0.2f), 2);
            sb.Box(new Vector3(0f, 0.02f, 0.115f), new Vector3(0.19f, 0.1f, 0.04f), 3);
            for (int i = 0; i < 3; i++)
                sb.Line(new Vector3(-0.07f + i * 0.07f, 0.075f, 0.14f), new Vector3(-0.07f + i * 0.07f, -0.04f, 0.14f), 1);
            sb.Box(new Vector3(-sx * 0.11f, -0.03f, 0.02f), new Vector3(0.05f, 0.08f, 0.12f), 2);   // thumb guard
            sb.Box(new Vector3(0f, -0.01f, -0.14f), new Vector3(0.18f, 0.15f, 0.08f), 1);           // cuff
            Quaternion arm = Quaternion.Euler(22f, 0f, 0f);
            sb.Box(new Vector3(0f, -0.08f, -0.32f), new Vector3(0.14f, 0.12f, 0.3f), arm, 1, 2);
            sb.Box(new Vector3(0f, -0.01f, -0.3f), new Vector3(0.04f, 0.03f, 0.24f), arm, 2, 3);
            return sb;
        }

        // ---------------------------------------------------------------- the match calls these

        public void ResetForBout()
        {
            Hp = MaxHp;
            Rush = 0f;
            Down = false;
            downBlend = 0f;
            rushLeft = 0;
            rushOn = false;
            stun = 0f;
            Thrown = Landed = Blocks = Evades = TakenHits = 0;
            Bot.Reset();
        }

        public void HealBetweenRounds(float fraction) => Hp = Mathf.Min(MaxHp, Hp + (MaxHp - Hp) * fraction);

        public void KnockDown()
        {
            Down = true;
            rushLeft = 0;
            rushOn = false;
            Juice.I.Shake(0.12f);
            AudioHub.I.Play(Sfx.Crash, 0.8f, 1.2f);
        }

        public void GetUp(float hpFraction)
        {
            Down = false;
            Hp = Mathf.Max(Hp, MaxHp * hpFraction);
            stun = 0.4f;
        }

        public bool GuardHigh(int side) => fists[side].GuardHigh;
        public bool GuardLow(int side) => fists[side].GuardLow;
        public bool FistBusy(int side) => fists[side].S != FS.Idle;

        // ---------------------------------------------------------------- incoming

        public DefenseResult ResolveIncoming(Attack a)
        {
            if (Down) return DefenseResult.Evaded;
            bool dodging = Evading, ducked = Ducking;
            float mult = 1f;
            switch (a.Kind)
            {
                case AttackKind.Jab:
                    if (dodging || ducked) return Evade();
                    if (GuardHigh(a.Side)) return Block(a);
                    break;
                case AttackKind.Hook:
                    if (ducked) return Evade();
                    if (GuardHigh(a.Side)) return Block(a);
                    if (dodging) mult = 1.2f;
                    break;
                case AttackKind.Upper:
                    if (dodging) return Evade();
                    if (ducked) mult = 1.5f;
                    else if (GuardHigh(0) && GuardHigh(1)) return Block(a);
                    else if (GuardHigh(0) || GuardHigh(1)) mult = 0.5f;
                    break;
                case AttackKind.Body:
                    if (dodging) return Evade();
                    if (GuardLow(a.Side)) return Block(a);
                    break;
            }
            TakeHit(a.Damage * mult, a);
            return DefenseResult.Hit;
        }

        DefenseResult Evade()
        {
            Evades++;
            AddRush(0.22f);
            AudioHub.I.Play(Sfx.Dodge, 0.9f, 1.2f);
            Hud.Popup("EVADE");
            if (Match.I != null) Match.I.Note(evaded: true);
            return DefenseResult.Evaded;
        }

        DefenseResult Block(Attack a)
        {
            Blocks++;
            Hp = Mathf.Max(1f, Hp - a.Damage * 0.12f);
            AddRush(0.14f);
            AudioHub.I.Play(Sfx.Block);
            Juice.I.Shake(0.025f);
            fists[a.Side].Flash = 1.5f;
            if (a.Kind == AttackKind.Upper) fists[1 - a.Side].Flash = 1.5f;
            if (Effects.I != null) Effects.I.Burst(fists[a.Side].T.position + Cam.transform.forward * 0.1f, 10, 2f);
            kickZVel -= 0.6f;
            return DefenseResult.Blocked;
        }

        void TakeHit(float dmg, Attack a)
        {
            TakenHits++;
            Hp = Mathf.Max(0f, Hp - dmg);
            AudioHub.I.Play(Sfx.Hurt);
            Juice.I.Shake(0.09f + dmg * 0.004f);
            Juice.I.Flash(0.55f);
            Juice.I.HitStop(0.07f);
            kickZVel -= 2.2f;
            stun = 0.35f;
            rushLeft = 0;
            rushOn = false;
            if (Effects.I != null)
                Effects.I.Burst(Cam.transform.position + Cam.transform.forward * 0.5f + Cam.transform.right * Sx(a.Side) * 0.12f, 24, 3f);
            if (Match.I != null) Match.I.Note(playerHit: dmg);
        }

        void AddRush(float amount)
        {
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

            // Body: dodge and duck.
            if (dodgeT >= 0f)
            {
                dodgeT += dt;
                if (dodgeT > 0.54f) dodgeT = -1f;
            }
            if (dodgeT < 0f && !rushOn && (inp.DodgeLeft || inp.DodgeRight))
            {
                dodgeT = 0f;
                dodgeDir = inp.DodgeLeft ? -1f : 1f;
                AudioHub.I.Play(Sfx.Dodge, 0.5f);
            }
            duck = Mathf.MoveTowards(duck, inp.Duck && !rushOn ? 1f : 0f, dt * 9f);

            // Fists.
            for (int s = 0; s < 2; s++)
            {
                Fist f = fists[s];
                bool canAct = live && stun <= 0f && !rushOn;
                f.GuardHigh = canAct && f.S == FS.Idle && inp.GuardHigh(s);
                f.GuardLow = canAct && f.S == FS.Idle && !f.GuardHigh && inp.GuardLow(s);

                if (canAct && f.S == FS.Idle)
                {
                    bool high = inp.PunchHigh(s), low = inp.PunchLow(s);
                    if (high && Ducking) high = false;
                    if (high || low)
                    {
                        if (RushReady) StartRush(high, s);
                        else StartPunch(f, high);
                    }
                }
                TickFist(s, f, dt);
            }

            if (rushLeft > 0) TickRush(dt);
            else if (rushOn && fists[0].S == FS.Idle && fists[1].S == FS.Idle) rushOn = false;

            float kd = Down ? 1f : 0f;
            downBlend = Mathf.MoveTowards(downBlend, kd, dt * (Down ? 2.2f : 1.4f));
            kickZVel += (-120f * kickZ - 14f * kickZVel) * dt;
            kickZ += kickZVel * dt;
            PlaceCamera(dt, false);
        }

        void StartPunch(Fist f, bool high)
        {
            f.S = FS.Out;
            f.T0 = 0f;
            f.High = high;
            f.Resolved = false;
            Thrown++;
            AudioHub.I.Play(Sfx.Whoosh, 0.6f, high ? 1.15f : 0.95f);
        }

        void StartRush(bool high, int side)
        {
            Rush = 0f;
            rushLeft = 10;
            rushOn = true;
            rushHigh = high;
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
            f.High = rushHigh;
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
            float outT = rushing ? 0.05f : 0.085f, holdT = rushing ? 0.01f : 0.05f, backT = rushing ? 0.06f : 0.16f;
            Vector3 rest = RestPose(s, f.GuardHigh, f.GuardLow, out Quaternion restRot);
            if (stun > 0f) rest += new Vector3(Sx(s) * 0.05f, -0.12f, -0.05f);
            if (Down) rest += new Vector3(Sx(s) * 0.15f, -0.5f, 0f);

            Vector3 target = rest;
            Quaternion rot = restRot;
            if (f.S != FS.Idle)
            {
                f.T0 += dt;
                Vector3 hitLocal = PunchTargetLocal(s, f.High);
                Quaternion punchRot = Quaternion.LookRotation(hitLocal - rest + new Vector3(0, 0, 0.3f), Vector3.up);
                switch (f.S)
                {
                    case FS.Out:
                    {
                        float u = Mathf.Clamp01(f.T0 / outT);
                        target = Vector3.Lerp(rest, hitLocal, 1f - (1f - u) * (1f - u));
                        rot = Quaternion.Slerp(restRot, punchRot, u);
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
                        if (f.T0 >= holdT) { f.S = FS.Back; f.T0 = 0f; }
                        break;
                    }
                    case FS.Back:
                    {
                        float u = Mathf.Clamp01(f.T0 / backT);
                        target = Vector3.Lerp(hitLocal, rest, u * u * (3f - 2f * u));
                        rot = Quaternion.Slerp(punchRot, restRot, u);
                        if (u >= 1f) f.S = FS.Idle;
                        break;
                    }
                }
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
            f.Flash = Mathf.MoveTowards(f.Flash, 0f, dt * 5f);
            float glow = RushReady && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? 0.9f : 0f;
            Tinter.Set(f.R, 1f + f.Flash + glow);
        }

        void Resolve(int s, Fist f)
        {
            f.Resolved = true;
            Opponent op = Opponent.I;
            bool rush = rushOn;
            float power = (rush ? 2.6f : f.High ? 5f : 4.2f) * PowerScale;
            PunchResult r = op != null ? op.ReceivePunch(s, f.High, power, rush) : PunchResult.Ignored;
            f.Result = r;
            Vector3 at = f.T.position + f.T.forward * 0.12f;
            switch (r)
            {
                case PunchResult.Hit:
                case PunchResult.Counter:
                    Landed++;
                    bool counter = r == PunchResult.Counter;
                    AudioHub.I.Play(counter ? Sfx.HeavyHit : Sfx.Hit, 1f, rush ? 1.25f : 1f);
                    Juice.I.HitStop(counter ? 0.09f : rush ? 0.02f : 0.045f);
                    Juice.I.Shake(counter ? 0.05f : 0.025f);
                    if (Effects.I != null) Effects.I.Burst(at, counter ? 26 : 12, counter ? 4f : 2.6f);
                    if (counter) Hud.Popup("COUNTER!");
                    if (!rush) AddRush(counter ? 0.12f : 0.03f);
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
                    break;
            }
        }

        Vector3 RestPose(int s, bool gHigh, bool gLow, out Quaternion rot)
        {
            float sx = Sx(s);
            if (gHigh)
            {
                rot = Quaternion.Euler(-62f, -sx * 32f, sx * 8f);
                return new Vector3(sx * 0.12f, -0.12f, 0.5f);
            }
            if (gLow)
            {
                rot = Quaternion.Euler(-20f, -sx * 40f, sx * 4f);
                return new Vector3(sx * 0.17f, -0.36f, 0.55f);
            }
            float bob = Mathf.Sin(Time.time * 3f + s * 1.3f) * 0.008f;
            rot = Quaternion.Euler(-14f, -sx * 12f, 0f);
            return new Vector3(sx * 0.3f, -0.3f + bob, 0.7f);
        }

        Vector3 PunchTargetLocal(int s, bool high)
        {
            Opponent op = Opponent.I;
            float sx = Sx(s);
            Vector3 world = op != null && op.State != Opponent.St.Offstage
                ? (high ? op.HeadPos + new Vector3(sx * 0.08f, -0.02f, -0.3f) : op.TorsoPos + new Vector3(sx * 0.14f, -0.12f, -0.4f))
                : CamBase + new Vector3(sx * 0.1f, high ? 0f : -0.5f, 1.6f);
            Vector3 local = Cam.transform.InverseTransformPoint(world);
            // Keep a fist from punching through the far side of a small target.
            if (local.z > 2.4f) local *= 2.4f / local.z;
            return local;
        }

        static float DodgeCurve(float t)
        {
            if (t < 0f) return 0f;
            if (t < 0.09f) return t / 0.09f;
            if (t < 0.34f) return 1f;
            return Mathf.Clamp01(1f - (t - 0.34f) / 0.2f);
        }

        void PlaceCamera(float dt, bool snap)
        {
            float dx = DodgeCurve(dodgeT) * dodgeDir * 0.6f;
            float dy = -duck * 0.5f;
            float bob = Mathf.Sin(Time.time * 2.1f) * 0.012f;
            Vector3 pos = CamBase + new Vector3(dx, dy + bob, kickZ * 0.1f);
            Vector3 look = LookAt + new Vector3(dx * 0.45f, dy * 0.4f, 0f);
            Quaternion rot = Quaternion.LookRotation(look - pos, Vector3.up) * Quaternion.Euler(0f, 0f, -dx * 12f);

            Vector3 downPos = new Vector3(0.25f, 0.5f, -3.1f);
            Quaternion downRot = Quaternion.LookRotation(new Vector3(0f, 2.6f, 0f) - downPos, Vector3.up) * Quaternion.Euler(0f, 0f, 18f);
            float e = downBlend * downBlend * (3f - 2f * downBlend);
            pos = Vector3.Lerp(pos, downPos, e);
            rot = Quaternion.Slerp(rot, downRot, e);

            Cam.transform.localPosition = pos + (Juice.I != null ? Juice.I.ShakeOffset : Vector3.zero);
            Cam.transform.localRotation = rot;
        }
    }
}
