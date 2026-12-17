using UnityEngine;
using UnityEngine.InputSystem;

namespace ServoBout
{
    /// <summary>What the pilot does this frame, from a person (GameInput) or the self-play Bot.</summary>
    public struct PilotInput
    {
        // Side 0 = left fist, 1 = right fist.
        public bool PunchHigh0, PunchLow0, PunchHigh1, PunchLow1;   // pressed this frame
        public bool GuardHigh0, GuardLow0, GuardHigh1, GuardLow1;   // held
        public bool DodgeLeft, DodgeRight;                          // pressed this frame
        public bool Duck;                                           // held

        public bool PunchHigh(int side) => side == 0 ? PunchHigh0 : PunchHigh1;
        public bool PunchLow(int side) => side == 0 ? PunchLow0 : PunchLow1;
        public bool GuardHigh(int side) => side == 0 ? GuardHigh0 : GuardHigh1;
        public bool GuardLow(int side) => side == 0 ? GuardLow0 : GuardLow1;
        public bool AnyPunch => PunchHigh0 || PunchLow0 || PunchHigh1 || PunchLow1;
    }

    /// <summary>
    /// Keyboard and gamepad folded into PilotInput plus the menu keys (RSB-T2). Each fist has its own keys, as the
    /// two hands of a remote pilot:
    ///   left fist   W jab high   S body blow   A guard high (hold)   D guard low (hold)
    ///   right fist  I / Up jab   K / Down body  L / Right guard high  J / Left guard low
    ///   Q / U dodge left, E / O dodge right, Space duck (hold)
    /// Pad: LB/LT left jab/body, RB/RT right jab/body, each stick up/down guards its fist high/low,
    /// d-pad left/right dodges, d-pad down or B ducks.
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
        public bool ToggleSound { get; private set; }
        public bool ToggleScanlines { get; private set; }
        public bool ToggleFullscreen { get; private set; }
        public bool TogglePixel { get; private set; }
        public bool AnyKey { get; private set; }

        float ltWas, rtWas;
        float stickYWas;

        void Awake() => I = this;

        void Update()
        {
            var p = new PilotInput();
            bool confirm = false, back = false, pause = false, up = false, down = false, any = false;
            bool sound = false, scan = false, full = false, pixel = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                p.PunchHigh0 = kb.wKey.wasPressedThisFrame;
                p.PunchLow0 = kb.sKey.wasPressedThisFrame;
                p.GuardHigh0 = kb.aKey.isPressed;
                p.GuardLow0 = kb.dKey.isPressed;
                p.PunchHigh1 = kb.iKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                p.PunchLow1 = kb.kKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
                p.GuardHigh1 = kb.lKey.isPressed || kb.rightArrowKey.isPressed;
                p.GuardLow1 = kb.jKey.isPressed || kb.leftArrowKey.isPressed;
                p.DodgeLeft = kb.qKey.wasPressedThisFrame || kb.uKey.wasPressedThisFrame;
                p.DodgeRight = kb.eKey.wasPressedThisFrame || kb.oKey.wasPressedThisFrame;
                p.Duck = kb.spaceKey.isPressed;

                confirm = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                back = kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                pause = kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
                up = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                down = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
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
                p.PunchHigh0 |= pad.leftShoulder.wasPressedThisFrame;
                p.PunchLow0 |= lt > 0.5f && ltWas <= 0.5f;
                p.PunchHigh1 |= pad.rightShoulder.wasPressedThisFrame;
                p.PunchLow1 |= rt > 0.5f && rtWas <= 0.5f;
                ltWas = lt; rtWas = rt;

                Vector2 ls = pad.leftStick.ReadValue(), rs = pad.rightStick.ReadValue();
                p.GuardHigh0 |= ls.y > 0.45f;
                p.GuardLow0 |= ls.y < -0.45f;
                p.GuardHigh1 |= rs.y > 0.45f;
                p.GuardLow1 |= rs.y < -0.45f;
                p.DodgeLeft |= pad.dpad.left.wasPressedThisFrame;
                p.DodgeRight |= pad.dpad.right.wasPressedThisFrame;
                p.Duck |= pad.dpad.down.isPressed || pad.buttonEast.isPressed;

                confirm |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
                back |= pad.buttonEast.wasPressedThisFrame;
                pause |= pad.startButton.wasPressedThisFrame;
                float y = ls.y + pad.dpad.ReadValue().y;
                up |= y > 0.5f && stickYWas <= 0.5f;
                down |= y < -0.5f && stickYWas >= -0.5f;
                stickYWas = y;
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
            ToggleSound = sound;
            ToggleScanlines = scan;
            ToggleFullscreen = full;
            TogglePixel = pixel;
            AnyKey = any;
        }
    }
}
