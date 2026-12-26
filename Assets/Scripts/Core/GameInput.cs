using UnityEngine;
using UnityEngine.InputSystem;

namespace ScrapJockey
{
    /// <summary>What the pilot does this frame, from a person (GameInput) or the self-play Bot.</summary>
    public struct PilotInput
    {
        // Side 0 = left (lead) hand, 1 = right (rear) hand.
        public bool Straight0, Hook0, Upper0, Straight1, Hook1, Upper1;   // pressed this frame
        public bool GuardHigh0, GuardLow0, GuardHigh1, GuardLow1;         // held
        public float Depth0, Depth1;      // how far into the block that hand is asked to go, 0..1; not given means all the way (RSB-T106)
        public float Block0, Block1;      // how high it's held: -1 the ribs .. 0 the chin .. +1 the brow
        public bool LeanLeft, LeanRight;                                  // pressed this frame
        public bool LeanLeftHeld, LeanRightHeld;                          // held
        public bool Duck;                                                 // held: a full crouch
        public Vector2 Move;      // footwork: x = side step, y = step in (+) / out (-)
        public bool Phone0, Phone1;   // that block is the quick one, glove to the ear
        public bool AutoMove;     // the machine's own footwork, not the pilot's
        public float Height;      // -1 crouched .. 0 stance .. +1 standing tall
        public float Weight;      // -1 onto the lead (left) foot .. +1 onto the rear (right) foot

        public bool Straight(int side) => side == 0 ? Straight0 : Straight1;
        public bool Hook(int side) => side == 0 ? Hook0 : Hook1;
        public bool Upper(int side) => side == 0 ? Upper0 : Upper1;
        public bool GuardHigh(int side) => side == 0 ? GuardHigh0 : GuardHigh1;
        public bool GuardLow(int side) => side == 0 ? GuardLow0 : GuardLow1;
        public float Depth(int side) { float d = side == 0 ? Depth0 : Depth1; return d > 0f ? d : 1f; }
        public float Block(int side) => side == 0 ? Block0 : Block1;
        public bool AnyPunch => Straight0 || Hook0 || Upper0 || Straight1 || Hook1 || Upper1;

        public void Press(int side, PunchType t)
        {
            if (side == 0) { if (t == PunchType.Straight) Straight0 = true; else if (t == PunchType.Hook) Hook0 = true; else Upper0 = true; }
            else { if (t == PunchType.Straight) Straight1 = true; else if (t == PunchType.Hook) Hook1 = true; else Upper1 = true; }
        }
    }

    /// <summary>
    /// Keyboard and gamepad folded into PilotInput plus the menu keys (RSB-T2, RSB-T9). Each hand has its own keys,
    /// as the two hands of a remote pilot.
    ///   Keyboard  The pad's three layers on keys (RSB-T140): WASD is the left stick and the arrows are the right one. Up the straight,
    ///             outward the hook (A, right arrow), down the uppercut, inward the phone (D, left arrow). Hold left Ctrl to block,
    ///             Space to dodge. Z / X weight onto the lead / rear foot
    ///   Pad       Three layers, so attack, block and dodge never share a button (RSB-T124).
    ///     punch   a stick is a hand and a flick is a punch: up the straight, outward the hook, down the uppercut. Inward isn't a
    ///             punch: it holds the phone, a quick block with that glove at the ear. The buttons do the
    ///             same: D-up jab, D-left hook, D-down uppercut, D-right the phone; Triangle cross, Circle hook, Cross uppercut, Square the phone
    ///     dodge   hold R1 and flick either stick: left, right, down to duck, up to step back
    ///     block   hold L1 and push either stick, each for its own hand: how far is how deep, up and down is how high. L1 alone covers
    ///             up lightly with both. L2 / R2 do the same for one hand each, as deep as they're pressed
    ///   Those are only where they start: every one can be moved (Binds). The feet look after themselves (AutoFeet). A key can't be half pressed, so a block on the keyboard goes deeper the longer it's held.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameInput : MonoBehaviour
    {
        public static GameInput I { get; private set; }

        public PilotInput Pilot { get; private set; }
        public bool Confirm { get; private set; }
        public bool Back { get; private set; }
        public bool Pause { get; private set; }
        public bool Up { get; private set; }
        public bool Down { get; private set; }
        public bool Left { get; private set; }
        public bool Right { get; private set; }
        public bool ToggleSound { get; private set; }
        public bool ToggleScanlines { get; private set; }
        public bool ToggleFullscreen { get; private set; }
        public bool TogglePixel { get; private set; }
        public bool AnyKey { get; private set; }
        /// <summary>Tab, or the pad's Select: past this gym lesson.</summary>
        public bool Skip { get; private set; }

        /// <summary>A label written with a PlayStation pad's names, in the names on the pad that's plugged in (RSB-T123): Xbox's, unless it's Sony's.</summary>
        public static string Pad(string label)
        {
            if (Gamepad.current is UnityEngine.InputSystem.DualShock.DualShockGamepad) return label;
            return System.Text.RegularExpressions.Regex.Replace(label, @"\b(TRIANGLE|CIRCLE|SQUARE|CROSS|X|L1|R1|L2|R2|L3|R3)\b", m =>
                m.Value == "TRIANGLE" ? "Y" : m.Value == "CIRCLE" ? "B" : m.Value == "SQUARE" ? "X" : m.Value == "CROSS" || m.Value == "X" ? "A" :
                m.Value == "L1" ? "LB" : m.Value == "R1" ? "RB" : m.Value == "L2" ? "LT" : m.Value == "R2" ? "RT" : m.Value == "L3" ? "LS" : "RS");
        }

        /// <summary>What to press for a punch, on whatever is plugged in.</summary>
        public string PunchLabel(int side, PunchType t)
        {
            Act a = side == 0 ? (t == PunchType.Straight ? Act.Jab : t == PunchType.Hook ? Act.LeftHook : Act.LeftUpper)
                              : (t == PunchType.Straight ? Act.Cross : t == PunchType.Hook ? Act.RightHook : Act.RightUpper);
            return Gamepad.current == null ? Binds.KeyName(a) : Binds.PadName(a);
        }

        readonly bool[] armed = new bool[2];
        readonly float[] keyed = new float[2], held = new float[2];

        /// <summary>Where a trigger starts to block, where it's all the way in, and how far down the stick is a low block.</summary>
        const float TriggerFrom = 0.12f, TriggerFull = 0.92f, LowBlock = -0.4f;
        /// <summary>How deep a key's block starts, and how long it takes to get all the way in.</summary>
        const float KeyFrom = 0.35f, KeyFull = 0.35f;

        /// <summary>One hand's four keys, as its stick (RSB-T140), wherever they've been put.</summary>
        void Keys(ref PilotInput p, int side, Act up, Act down, Act left, Act right, bool cover, bool away)
        {
            bool aimed = Binds.KeyHeld(up) || Binds.KeyHeld(down) || Binds.KeyHeld(left) || Binds.KeyHeld(right);
            keyed[side] = cover && !away && aimed ? keyed[side] + Time.unscaledDeltaTime : 0f;
            if (away)
            {
                p.LeanLeft |= Binds.KeyDown(left);
                p.LeanRight |= Binds.KeyDown(right);
                p.Duck |= Binds.KeyHeld(down);
                if (Binds.KeyDown(up)) stepBack = StepBackFor;
            }
            else if (keyed[side] > 0f)
                SetBlock(ref p, side, Mathf.Lerp(KeyFrom, 1f, keyed[side] / KeyFull), Axis(Binds.KeyHeld(down), Binds.KeyHeld(up)));
            else if (!cover)
            {
                if (Binds.KeyDown(up)) Punch(ref p, side, Vector2.up);
                else if (Binds.KeyDown(down)) Punch(ref p, side, Vector2.down);
                else if (Binds.KeyDown(left)) Punch(ref p, side, Vector2.left);
                else if (Binds.KeyDown(right)) Punch(ref p, side, Vector2.right);
            }
        }

        /// <summary>Block or dodge: on while it's held, or from one press to the next for somebody who can't hold it (RSB-T142).</summary>
        static bool Layer(ref bool on, bool down, bool held)
        {
            if (!Binds.Latch) { on = false; return held; }
            if (down) on = !on;
            return on;
        }

        bool coverOn, awayOn, padCoverOn, padAwayOn;

        static void SetBlock(ref PilotInput p, int side, float depth, float height)
        {
            bool high = height > LowBlock;
            if (side == 0) { p.GuardHigh0 = high; p.GuardLow0 = !high; p.Depth0 = depth; p.Block0 = height; }
            else { p.GuardHigh1 = high; p.GuardLow1 = !high; p.Depth1 = depth; p.Block1 = height; }
        }

        /// <summary>
        /// A stick thrown from near its centre to its edge is one flick; it has to come back, or be thrown the other way, before the next.
        /// </summary>
        bool Flicked(int side, Vector2 stick)
        {
            float m = stick.magnitude;
            if (m < 0.35f) { armed[side] = true; return false; }
            if (m < 0.7f || !armed[side] && Vector2.Dot(stick, flung[side]) > -0.3f) return false;
            armed[side] = false;
            flung[side] = stick;
            return true;
        }

        /// <summary>The stick is aiming a block: letting go of that with it still over isn't a flick, but from its centre the next one is.</summary>
        void Rest(int side, Vector2 stick)
        {
            armed[side] = stick.magnitude < 0.35f;
            flung[side] = stick;
        }

        readonly Vector2[] flung = new Vector2[2];
        float stepBack;

        /// <summary>Up the straight, down the uppercut, outward the hook. Inward holds the phone (RSB-T130): a quick block at that ear.</summary>
        void Punch(ref PilotInput p, int side, Vector2 stick)
        {
            bool across = Mathf.Abs(stick.x) > Mathf.Abs(stick.y);
            if (across && (side == 0 ? stick.x > 0f : stick.x < 0f)) { phone[side] = PhoneFor; return; }
            p.Press(side, across ? PunchType.Hook : stick.y > 0f ? PunchType.Straight : PunchType.Upper);
        }

        /// <summary>The glove goes to the ear and comes back by itself. A punch from that hand, or a real block, ends it.</summary>
        void Phone(ref PilotInput p, int side)
        {
            if (phone[side] <= 0f) return;
            phone[side] -= Time.deltaTime;
            bool punched = side == 0 ? p.Straight0 || p.Hook0 || p.Upper0 : p.Straight1 || p.Hook1 || p.Upper1;
            if (punched || p.GuardHigh(side) || p.GuardLow(side)) { phone[side] = 0f; return; }
            SetBlock(ref p, side, PhoneDepth, 0.5f);
            if (side == 0) p.Phone0 = true; else p.Phone1 = true;
        }

        readonly float[] phone = new float[2];
        /// <summary>How long the phone is held, and how strong a block it is. Not all the way in, so it's quick to punch out of.</summary>
        const float PhoneFor = 0.4f, PhoneDepth = 0.7f;

        void Dodge(ref PilotInput p, int side, Vector2 stick)
        {
            bool across = Mathf.Abs(stick.x) > Mathf.Abs(stick.y);
            if (!across && stick.y < -0.5f) p.Duck = true;            // for as long as it's held down
            if (!Flicked(side, stick)) return;
            if (across) { if (stick.x < 0f) p.LeanLeft = true; else p.LeanRight = true; }
            else if (stick.y > 0f) stepBack = StepBackFor;
        }

        const float StepBackFor = 0.45f, LightBlock = 0.33f;

        float stickYWas, stickXWas;

        void Awake()
        {
            I = this;
        }

        static float Axis(bool neg, bool pos) => (pos ? 1f : 0f) - (neg ? 1f : 0f);

        void Update()
        {
            var p = new PilotInput();
            bool confirm = false, back = false, pause = false, up = false, down = false, left = false, right = false, any = false;
            bool sound = false, scan = false, full = false, pixel = false, skip = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                bool away = Layer(ref awayOn, Binds.KeyDown(Act.Dodge), Binds.KeyHeld(Act.Dodge));
                bool cover = Layer(ref coverOn, Binds.KeyDown(Act.Block), Binds.KeyHeld(Act.Block));
                Keys(ref p, 0, Act.Jab, Act.LeftUpper, Act.LeftHook, Act.LeftPhone, cover, away);
                Keys(ref p, 1, Act.Cross, Act.RightUpper, Act.RightPhone, Act.RightHook, cover, away);
                for (int s = 0; s < 2; s++)
                {
                    held[s] = Binds.KeyHeld(s == 0 ? Act.BlockLeft : Act.BlockRight) ? held[s] + Time.unscaledDeltaTime : 0f;
                    if (held[s] > 0f) SetBlock(ref p, s, Mathf.Lerp(KeyFrom, 1f, held[s] / KeyFull), 0f);
                }
                // Ctrl alone covers up lightly with both, as L1 does.
                if (cover && !away && keyed[0] <= 0f && keyed[1] <= 0f)
                {
                    SetBlock(ref p, 0, LightBlock, 0f);
                    SetBlock(ref p, 1, LightBlock, 0f);
                }
                p.Weight = Axis(Binds.Held(Act.LeadFoot), Binds.Held(Act.RearFoot));

                confirm = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                back = kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                pause = kb.escapeKey.wasPressedThisFrame;
                up = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                down = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
                left = kb.leftArrowKey.wasPressedThisFrame;
                right = kb.rightArrowKey.wasPressedThisFrame;
                full = kb.f11Key.wasPressedThisFrame;
                any = kb.anyKey.wasPressedThisFrame;
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                float lt = Binds.PadValue(Act.BlockLeft), rt = Binds.PadValue(Act.BlockRight);
                Vector2 ls = pad.leftStick.ReadValue(), rs = pad.rightStick.ReadValue(), steer = ls;
                if (Binds.SwapSticks) { ls = rs; rs = steer; }
                bool dodge = Layer(ref padAwayOn, Binds.PadDown(Act.Dodge), Binds.PadHeld(Act.Dodge)), block = Layer(ref padCoverOn, Binds.PadDown(Act.Block), Binds.PadHeld(Act.Block));
                bool blockLeft = lt > TriggerFrom, blockRight = rt > TriggerFrom;

                p.Straight0 |= Binds.PadDown(Act.Jab);
                p.Hook0 |= Binds.PadDown(Act.LeftHook);
                p.Upper0 |= Binds.PadDown(Act.LeftUpper);
                p.Straight1 |= Binds.PadDown(Act.Cross);
                p.Hook1 |= Binds.PadDown(Act.RightHook);
                p.Upper1 |= Binds.PadDown(Act.RightUpper);
                if (Binds.PadDown(Act.LeftPhone)) phone[0] = PhoneFor;
                if (Binds.PadDown(Act.RightPhone)) phone[1] = PhoneFor;

                if (dodge)
                {
                    Dodge(ref p, 0, ls);
                    Dodge(ref p, 1, rs);
                }
                else if (block)
                {
                    float farLeft = ls.magnitude, farRight = rs.magnitude;
                    bool neither = farLeft < 0.25f && farRight < 0.25f;
                    if (farLeft >= 0.25f || neither) SetBlock(ref p, 0, neither ? LightBlock : Mathf.InverseLerp(0.1f, 0.95f, farLeft), neither ? 0f : ls.y);
                    if (farRight >= 0.25f || neither) SetBlock(ref p, 1, neither ? LightBlock : Mathf.InverseLerp(0.1f, 0.95f, farRight), neither ? 0f : rs.y);
                    Rest(0, ls);
                    Rest(1, rs);
                }
                else
                {
                    // While a trigger is down its stick belongs to that block's height.
                    if (blockLeft) Rest(0, ls); else if (Flicked(0, ls)) Punch(ref p, 0, ls);
                    if (blockRight) Rest(1, rs); else if (Flicked(1, rs)) Punch(ref p, 1, rs);
                }
                if (blockLeft) SetBlock(ref p, 0, Mathf.Lerp(0.05f, 1f, Mathf.InverseLerp(TriggerFrom, TriggerFull, lt)), dodge ? 0f : ls.y);
                if (blockRight) SetBlock(ref p, 1, Mathf.Lerp(0.05f, 1f, Mathf.InverseLerp(TriggerFrom, TriggerFull, rt)), dodge ? 0f : rs.y);

                confirm |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
                back |= pad.buttonEast.wasPressedThisFrame;
                pause |= pad.startButton.wasPressedThisFrame;
                float y = steer.y + pad.dpad.ReadValue().y;
                up |= y > 0.5f && stickYWas <= 0.5f;
                down |= y < -0.5f && stickYWas >= -0.5f;
                stickYWas = y;
                float x = steer.x + pad.dpad.ReadValue().x;
                right |= x > 0.5f && stickXWas <= 0.5f;
                left |= x < -0.5f && stickXWas >= -0.5f;
                stickXWas = x;
                any |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) any = true;

            Phone(ref p, 0);
            Phone(ref p, 1);
            // The moves that take two buttons, on one each for whoever has given them one (RSB-T142).
            p.LeanLeft |= Binds.Down(Act.DodgeLeft);
            p.LeanRight |= Binds.Down(Act.DodgeRight);
            p.Duck |= Binds.Held(Act.Duck);
            if (Binds.Down(Act.StepBack)) stepBack = StepBackFor;
            pause |= Binds.Down(Act.Pause);
            skip |= Binds.Down(Act.Skip);
            sound = Binds.Down(Act.Mute);
            scan = Binds.Down(Act.Scanlines);
            pixel = Binds.Down(Act.FullView);
            full |= Binds.Down(Act.Fullscreen);
            // The page that changes them has whatever is pressed to itself.
            if (BindsPage.IsOpen) { p = new PilotInput(); stepBack = phone[0] = phone[1] = 0f; }
            if (BindsPage.Listening) confirm = back = pause = up = down = left = right = any = sound = scan = full = pixel = skip = false;
            // A step back is a press; the feet do the rest.
            if (stepBack > 0f)
            {
                stepBack -= Time.deltaTime;
                p.Move = new Vector2(0f, -1f);
            }
            Pilot = p;
            Confirm = confirm;
            Back = back;
            Pause = pause;
            Up = up;
            Down = down;
            Left = left;
            Right = right;
            ToggleSound = sound;
            ToggleScanlines = scan;
            ToggleFullscreen = full;
            TogglePixel = pixel;
            AnyKey = any;
            Skip = skip;
        }
    }
}
