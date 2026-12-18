using UnityEngine;
using UnityEngine.InputSystem;

namespace ServoBout
{
    /// <summary>The three punches each hand throws. A straight from the lead (left) hand is the jab, from the rear the cross.</summary>
    public enum PunchType { Straight, Hook, Upper }

    /// <summary>How a gamepad is read. Classic: shoulder buttons punch, sticks guard. Boxer: every punch has its own button.</summary>
    public enum PadScheme { Classic, Boxer }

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
    ///   Pad, Boxer   D-up jab, D-left hook, D-down uppercut; Triangle cross, Circle hook, Cross uppercut;
    ///                L2 / R2 block (with the right stick down: block low); L1 / R1 lean and roll;
    ///                left stick footwork; right stick up/down height, left/right weight
    ///   Pad, Classic L1 / R1 jab and cross, L2 / R2 uppercuts, each stick guards its hand high/low,
    ///                d-pad left/right lean, d-pad down or Circle crouch
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameInput : MonoBehaviour
    {
        public static GameInput I { get; private set; }
        public static PadScheme Scheme = PadScheme.Boxer;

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

        float ltWas, rtWas;
        float stickYWas, stickXWas;

        void Awake() => I = this;

        static float Axis(bool neg, bool pos) => (pos ? 1f : 0f) - (neg ? 1f : 0f);

        void Update()
        {
            var p = new PilotInput();
            bool confirm = false, back = false, pause = false, up = false, down = false, left = false, right = false, any = false;
            bool sound = false, scan = false, full = false, pixel = false;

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
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                float lt = pad.leftTrigger.ReadValue(), rt = pad.rightTrigger.ReadValue();
                Vector2 ls = pad.leftStick.ReadValue(), rs = pad.rightStick.ReadValue();
                if (Scheme == PadScheme.Boxer)
                {
                    p.Straight0 |= pad.dpad.up.wasPressedThisFrame;
                    p.Hook0 |= pad.dpad.left.wasPressedThisFrame;
                    p.Upper0 |= pad.dpad.down.wasPressedThisFrame;
                    p.Straight1 |= pad.buttonNorth.wasPressedThisFrame;
                    p.Hook1 |= pad.buttonEast.wasPressedThisFrame;
                    p.Upper1 |= pad.buttonSouth.wasPressedThisFrame;
                    // A trigger raises that hand's block; crouched (right stick down) it covers the body instead.
                    bool low = rs.y < -0.45f;
                    p.GuardHigh0 |= lt > 0.4f && !low;
                    p.GuardLow0 |= lt > 0.4f && low;
                    p.GuardHigh1 |= rt > 0.4f && !low;
                    p.GuardLow1 |= rt > 0.4f && low;
                    p.LeanLeft |= pad.leftShoulder.wasPressedThisFrame;
                    p.LeanRight |= pad.rightShoulder.wasPressedThisFrame;
                    p.LeanLeftHeld |= pad.leftShoulder.isPressed;
                    p.LeanRightHeld |= pad.rightShoulder.isPressed;
                    if (ls.sqrMagnitude > 0.04f) p.Move = Vector2.ClampMagnitude(ls, 1f);
                    if (Mathf.Abs(rs.y) > 0.2f) p.Height = rs.y;
                    if (Mathf.Abs(rs.x) > 0.2f) p.Weight = rs.x;
                }
                else
                {
                    p.Straight0 |= pad.leftShoulder.wasPressedThisFrame;
                    p.Upper0 |= lt > 0.5f && ltWas <= 0.5f;
                    p.Straight1 |= pad.rightShoulder.wasPressedThisFrame;
                    p.Upper1 |= rt > 0.5f && rtWas <= 0.5f;
                    p.GuardHigh0 |= ls.y > 0.45f;
                    p.GuardLow0 |= ls.y < -0.45f;
                    p.GuardHigh1 |= rs.y > 0.45f;
                    p.GuardLow1 |= rs.y < -0.45f;
                    p.LeanLeft |= pad.dpad.left.wasPressedThisFrame;
                    p.LeanRight |= pad.dpad.right.wasPressedThisFrame;
                    p.LeanLeftHeld |= pad.dpad.left.isPressed;
                    p.LeanRightHeld |= pad.dpad.right.isPressed;
                    p.Duck |= pad.dpad.down.isPressed || pad.buttonEast.isPressed;
                }
                ltWas = lt; rtWas = rt;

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
        }
    }
}
