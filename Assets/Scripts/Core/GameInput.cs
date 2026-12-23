using UnityEngine;
using UnityEngine.InputSystem;

namespace ServoBout
{
    /// <summary>The three punches each hand throws. A straight from the lead (left) hand is the jab, from the rear the cross.</summary>
    public enum PunchType { Straight, Hook, Upper }

    /// <summary>What the pilot does this frame, from a person (GameInput) or the self-play Bot.</summary>
    public struct PilotInput
    {
        // Side 0 = left (lead) hand, 1 = right (rear) hand.
        public bool Straight0, Hook0, Upper0, Straight1, Hook1, Upper1;   // pressed this frame
        public bool GuardHigh0, GuardLow0, GuardHigh1, GuardLow1;         // held
        public bool LeanLeft, LeanRight;                                  // pressed this frame
        public bool LeanLeftHeld, LeanRightHeld;                          // held
        public bool Duck;                                                 // held: a full crouch
        public Vector2 Move;      // footwork: x = side step, y = step in (+) / out (-)
        public float Height;      // -1 crouched .. 0 stance .. +1 standing tall
        public float Weight;      // -1 onto the lead (left) foot .. +1 onto the rear (right) foot

        public bool Straight(int side) => side == 0 ? Straight0 : Straight1;
        public bool Hook(int side) => side == 0 ? Hook0 : Hook1;
        public bool Upper(int side) => side == 0 ? Upper0 : Upper1;
        public bool GuardHigh(int side) => side == 0 ? GuardHigh0 : GuardHigh1;
        public bool GuardLow(int side) => side == 0 ? GuardLow0 : GuardLow1;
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
    ///   Keyboard  left hand  W jab   R hook   S uppercut   A guard high   D guard low (hold)
    ///             right hand I cross U hook   K uppercut   L guard high   J guard low (hold)
    ///             Q / E lean (hold; the other way from a lean rolls under), arrows footwork, Space crouch,
    ///             Z / X weight onto the lead / rear foot
    ///   Pad, BUTTONS   D-up jab, D-left hook, D-down uppercut; Triangle cross, Circle hook, Cross uppercut;
    ///                  left stick footwork; right stick up/down height, left/right weight; right stick down blocks low
    ///   Pad, STICKS    each stick is a hand, and a flick is a punch: up the straight, sideways the hook, down the
    ///                  uppercut; D-pad footwork; Cross crouches (and blocks low), Triangle stands tall,
    ///                  Square / Circle put the weight on the lead / rear foot (RSB-T18)
    ///   Both           L2 / R2 block; L1 / R1 lean and roll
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

        const string SticksKey = "servobout.padsticks";
        /// <summary>The pad's punches: flicked on the two sticks, or pressed on the D-pad and buttons.</summary>
        public bool StickPunches { get; private set; }

        public void TogglePadPunches()
        {
            StickPunches = !StickPunches;
            armed[0] = armed[1] = false;
            PlayerPrefs.SetInt(SticksKey, StickPunches ? 1 : 0);
        }

        /// <summary>What to press for a punch, on whatever is plugged in.</summary>
        public string PunchLabel(int side, PunchType t)
        {
            if (Gamepad.current == null)
                return side == 0 ? (t == PunchType.Straight ? "W" : t == PunchType.Hook ? "R" : "S")
                                 : (t == PunchType.Straight ? "I" : t == PunchType.Hook ? "U" : "K");
            if (StickPunches)
                return (side == 0 ? "LEFT STICK " : "RIGHT STICK ") +
                       (t == PunchType.Straight ? "UP" : t == PunchType.Hook ? (side == 0 ? "LEFT" : "RIGHT") : "DOWN");
            return side == 0 ? (t == PunchType.Straight ? "D-UP" : t == PunchType.Hook ? "D-LEFT" : "D-DOWN")
                             : (t == PunchType.Straight ? "TRIANGLE" : t == PunchType.Hook ? "CIRCLE" : "X");
        }

        readonly bool[] armed = new bool[2];

        /// <summary>A stick thrown from near its centre to its edge is one punch; it has to come back before the next.</summary>
        void Flick(ref PilotInput p, int side, Vector2 stick)
        {
            float m = stick.magnitude;
            if (m < 0.35f) { armed[side] = true; return; }
            if (!armed[side] || m < 0.7f) return;
            armed[side] = false;
            p.Press(side, Mathf.Abs(stick.x) > Mathf.Abs(stick.y) ? PunchType.Hook : stick.y > 0f ? PunchType.Straight : PunchType.Upper);
        }

        float stickYWas, stickXWas;

        void Awake()
        {
            I = this;
            StickPunches = PlayerPrefs.GetInt(SticksKey, 0) == 1;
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
                p.Straight0 = kb.wKey.wasPressedThisFrame;
                p.Hook0 = kb.rKey.wasPressedThisFrame;
                p.Upper0 = kb.sKey.wasPressedThisFrame;
                p.GuardHigh0 = kb.aKey.isPressed;
                p.GuardLow0 = kb.dKey.isPressed;
                p.Straight1 = kb.iKey.wasPressedThisFrame;
                p.Hook1 = kb.uKey.wasPressedThisFrame;
                p.Upper1 = kb.kKey.wasPressedThisFrame;
                p.GuardHigh1 = kb.lKey.isPressed;
                p.GuardLow1 = kb.jKey.isPressed;
                p.LeanLeft = kb.qKey.wasPressedThisFrame;
                p.LeanRight = kb.eKey.wasPressedThisFrame;
                p.LeanLeftHeld = kb.qKey.isPressed;
                p.LeanRightHeld = kb.eKey.isPressed;
                p.Duck = kb.spaceKey.isPressed;
                p.Move = new Vector2(Axis(kb.leftArrowKey.isPressed, kb.rightArrowKey.isPressed), Axis(kb.downArrowKey.isPressed, kb.upArrowKey.isPressed));
                p.Weight = Axis(kb.zKey.isPressed, kb.xKey.isPressed);

                confirm = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                back = kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                pause = kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
                up = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                down = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
                left = kb.leftArrowKey.wasPressedThisFrame;
                right = kb.rightArrowKey.wasPressedThisFrame;
                sound = kb.mKey.wasPressedThisFrame;
                scan = kb.cKey.wasPressedThisFrame;
                pixel = kb.vKey.wasPressedThisFrame;
                full = kb.fKey.wasPressedThisFrame || kb.f11Key.wasPressedThisFrame;
                any = kb.anyKey.wasPressedThisFrame;
                skip = kb.tabKey.wasPressedThisFrame;
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                float lt = pad.leftTrigger.ReadValue(), rt = pad.rightTrigger.ReadValue();
                Vector2 ls = pad.leftStick.ReadValue(), rs = pad.rightStick.ReadValue();
                bool low;
                if (StickPunches)
                {
                    Flick(ref p, 0, ls);
                    Flick(ref p, 1, rs);
                    low = pad.buttonSouth.isPressed;
                    p.Duck |= low;
                    if (pad.buttonNorth.isPressed) p.Height = 1f;
                    float w = Axis(pad.buttonWest.isPressed, pad.buttonEast.isPressed);
                    if (w != 0f) p.Weight = w;
                    Vector2 step = pad.dpad.ReadValue();
                    if (step.sqrMagnitude > 0.04f) p.Move = Vector2.ClampMagnitude(step, 1f);
                }
                else
                {
                    p.Straight0 |= pad.dpad.up.wasPressedThisFrame;
                    p.Hook0 |= pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame;
                    p.Upper0 |= pad.dpad.down.wasPressedThisFrame;
                    p.Straight1 |= pad.buttonNorth.wasPressedThisFrame;
                    p.Hook1 |= pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame;
                    p.Upper1 |= pad.buttonSouth.wasPressedThisFrame;
                    low = rs.y < -0.45f;
                    if (ls.sqrMagnitude > 0.04f) p.Move = Vector2.ClampMagnitude(ls, 1f);
                    if (Mathf.Abs(rs.y) > 0.2f) p.Height = rs.y;
                    if (Mathf.Abs(rs.x) > 0.2f) p.Weight = rs.x;
                }
                // A trigger raises that hand's block; crouched it covers the body instead.
                p.GuardHigh0 |= lt > 0.4f && !low;
                p.GuardLow0 |= lt > 0.4f && low;
                p.GuardHigh1 |= rt > 0.4f && !low;
                p.GuardLow1 |= rt > 0.4f && low;
                p.LeanLeft |= pad.leftShoulder.wasPressedThisFrame;
                p.LeanRight |= pad.rightShoulder.wasPressedThisFrame;
                p.LeanLeftHeld |= pad.leftShoulder.isPressed;
                p.LeanRightHeld |= pad.rightShoulder.isPressed;

                skip |= pad.selectButton.wasPressedThisFrame;
                confirm |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
                back |= pad.buttonEast.wasPressedThisFrame;
                pause |= pad.startButton.wasPressedThisFrame;
                float y = ls.y + pad.dpad.ReadValue().y;
                up |= y > 0.5f && stickYWas <= 0.5f;
                down |= y < -0.5f && stickYWas >= -0.5f;
                stickYWas = y;
                float x = ls.x + pad.dpad.ReadValue().x;
                right |= x > 0.5f && stickXWas <= 0.5f;
                left |= x < -0.5f && stickXWas >= -0.5f;
                stickXWas = x;
                any |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) any = true;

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
