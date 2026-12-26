using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace ScrapJockey
{
    /// <summary>Everything that can be put on another key or button (RSB-T142).</summary>
    public enum Act
    {
        Jab, LeftHook, LeftUpper, LeftPhone, Cross, RightHook, RightUpper, RightPhone, Block, Dodge,
        BlockLeft, BlockRight, DodgeLeft, DodgeRight, Duck, StepBack, LeadFoot, RearFoot, Pause, Skip, Mute, Scanlines, FullView, Fullscreen
    }

    /// <summary>
    /// Which key and which pad button does what (RSB-T142). One of each at most; giving one that's taken swaps the two. Esc and Start
    /// always pause and the menus have keys of their own, so nobody can lock themselves out.
    /// </summary>
    public static class Binds
    {
        public const int None = -1;
        public static readonly int Count = Enum.GetValues(typeof(Act)).Length;

        public static readonly string[] Names =
        {
            "JAB", "LEFT HOOK", "LEFT UPPERCUT", "LEFT PHONE", "CROSS", "RIGHT HOOK", "RIGHT UPPERCUT", "RIGHT PHONE", "BLOCK (HOLD)", "DODGE (HOLD)",
            "BLOCK LEFT", "BLOCK RIGHT", "DODGE LEFT", "DODGE RIGHT", "DUCK", "STEP BACK", "WEIGHT FORWARD", "WEIGHT BACK", "PAUSE", "SKIP / WORKSHOP", "SOUND ON / OFF", "SCANLINES", "FULL VIEW", "FULLSCREEN"
        };

        static readonly Key[] FirstKeys =
        {
            Key.W, Key.A, Key.S, Key.D, Key.UpArrow, Key.RightArrow, Key.DownArrow, Key.LeftArrow, Key.LeftCtrl, Key.Space,
            Key.None, Key.None, Key.None, Key.None, Key.None, Key.None, Key.Z, Key.X, Key.P, Key.Tab, Key.M, Key.C, Key.V, Key.F
        };

        static readonly int[] FirstPad =
        {
            (int)GamepadButton.DpadUp, (int)GamepadButton.DpadLeft, (int)GamepadButton.DpadDown, (int)GamepadButton.DpadRight,
            (int)GamepadButton.North, (int)GamepadButton.East, (int)GamepadButton.South, (int)GamepadButton.West,
            (int)GamepadButton.LeftShoulder, (int)GamepadButton.RightShoulder, (int)GamepadButton.LeftTrigger, (int)GamepadButton.RightTrigger,
            None, None, None, None, None, None, None, (int)GamepadButton.Select, None, None, None, None
        };

        /// <summary>The pad buttons that can be given: all but Start.</summary>
        static readonly int[] Buttons =
        {
            (int)GamepadButton.DpadUp, (int)GamepadButton.DpadDown, (int)GamepadButton.DpadLeft, (int)GamepadButton.DpadRight, (int)GamepadButton.North,
            (int)GamepadButton.East, (int)GamepadButton.South, (int)GamepadButton.West, (int)GamepadButton.LeftStick, (int)GamepadButton.RightStick,
            (int)GamepadButton.LeftShoulder, (int)GamepadButton.RightShoulder, (int)GamepadButton.Select, (int)GamepadButton.LeftTrigger, (int)GamepadButton.RightTrigger
        };

        const string Saved = "scrapjockey.binds.";
        /// <summary>Off in the self-test, which mustn't leave anything behind.</summary>
        public static bool Keep = !PressKeys.On;
        static Key[] keys;
        static int[] pads;
        static bool swapSticks, latch;

        /// <summary>The left stick is the right hand, and the other way round.</summary>
        public static bool SwapSticks { get { Load(); return swapSticks; } set { Load(); swapSticks = value; Save(); } }
        /// <summary>Block and dodge stay on from one press to the next, so no button has to be held.</summary>
        public static bool Latch { get { Load(); return latch; } set { Load(); latch = value; Save(); } }

        static void Load()
        {
            if (keys != null) return;
            keys = (Key[])FirstKeys.Clone();
            pads = (int[])FirstPad.Clone();
            for (int i = 0; i < Count; i++)
            {
                string k = PlayerPrefs.GetString(Saved + "key." + (Act)i, "");
                if (k != "" && Enum.TryParse(k, out Key key) && Enum.IsDefined(typeof(Key), key)) keys[i] = key;
                int b = PlayerPrefs.GetInt(Saved + "pad." + (Act)i, pads[i]);
                if (b == None || Array.IndexOf(Buttons, b) >= 0) pads[i] = b;
            }
            swapSticks = PlayerPrefs.GetInt(Saved + "swap", 0) == 1;
            latch = PlayerPrefs.GetInt(Saved + "latch", 0) == 1;
        }

        static void Save()
        {
            if (!Keep) return;
            for (int i = 0; i < Count; i++)
            {
                PlayerPrefs.SetString(Saved + "key." + (Act)i, keys[i].ToString());
                PlayerPrefs.SetInt(Saved + "pad." + (Act)i, pads[i]);
            }
            PlayerPrefs.SetInt(Saved + "swap", swapSticks ? 1 : 0);
            PlayerPrefs.SetInt(Saved + "latch", latch ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            keys = (Key[])FirstKeys.Clone();
            pads = (int[])FirstPad.Clone();
            swapSticks = latch = false;
            Save();
        }

        public static void SetKey(Act a, Key k)
        {
            Load();
            int other = k == Key.None ? -1 : Array.IndexOf(keys, k);
            if (other >= 0) keys[other] = keys[(int)a];
            keys[(int)a] = k;
            Save();
        }

        public static void SetPad(Act a, int b)
        {
            Load();
            int other = b == None ? -1 : Array.IndexOf(pads, b);
            if (other >= 0) pads[other] = pads[(int)a];
            pads[(int)a] = b;
            Save();
        }

        static ButtonControl KeyOf(Act a)
        {
            Load();
            Key k = keys[(int)a];
            return k == Key.None || Keyboard.current == null ? null : Keyboard.current[k];
        }

        static ButtonControl PadOf(Act a)
        {
            Load();
            int b = pads[(int)a];
            return b == None || Gamepad.current == null ? null : Gamepad.current[(GamepadButton)b];
        }

        public static bool KeyDown(Act a) { ButtonControl c = KeyOf(a); return c != null && c.wasPressedThisFrame; }
        public static bool KeyHeld(Act a) { ButtonControl c = KeyOf(a); return c != null && c.isPressed; }
        public static bool PadDown(Act a) { ButtonControl c = PadOf(a); return c != null && c.wasPressedThisFrame; }
        public static bool PadHeld(Act a) { ButtonControl c = PadOf(a); return c != null && c.isPressed; }
        /// <summary>How far in it is, 0 to 1. Only a trigger has anything between.</summary>
        public static float PadValue(Act a) { ButtonControl c = PadOf(a); return c != null ? c.ReadValue() : 0f; }
        public static bool Down(Act a) => KeyDown(a) || PadDown(a);
        public static bool Held(Act a) => KeyHeld(a) || PadHeld(a);

        /// <summary>The key pressed this frame, or None. Esc isn't one: it's the way out.</summary>
        public static Key AnyKey()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return Key.None;
            foreach (KeyControl k in kb.allKeys)
                if (k != null && k.wasPressedThisFrame && k.keyCode != Key.Escape) return k.keyCode;
            return Key.None;
        }

        public static int AnyPad()
        {
            if (Gamepad.current == null) return None;
            foreach (int b in Buttons)
                if (Gamepad.current[(GamepadButton)b].wasPressedThisFrame) return b;
            return None;
        }

        // ---------------------------------------------------------------- what they're called

        public static string KeyName(Act a)
        {
            Load();
            Key k = keys[(int)a];
            switch (k)
            {
                case Key.None: return "-";
                case Key.UpArrow: return "UP";
                case Key.DownArrow: return "DOWN";
                case Key.LeftArrow: return "LEFT";
                case Key.RightArrow: return "RIGHT";
                case Key.LeftCtrl: return "L CTRL";
                case Key.RightCtrl: return "R CTRL";
                case Key.LeftShift: return "L SHIFT";
                case Key.RightShift: return "R SHIFT";
                case Key.LeftAlt: return "L ALT";
                case Key.RightAlt: return "R ALT";
            }
            // As it's printed on this keyboard, which isn't always where an American one has it.
            string shown = Keyboard.current != null ? Keyboard.current[k].displayName : null;
            return (string.IsNullOrEmpty(shown) ? k.ToString() : shown).ToUpperInvariant();
        }

        public static string PadName(Act a)
        {
            Load();
            int b = pads[(int)a];
            string s = b == None ? "-" : b == (int)GamepadButton.DpadUp ? "D-UP" : b == (int)GamepadButton.DpadDown ? "D-DOWN" : b == (int)GamepadButton.DpadLeft ? "D-LEFT" :
                b == (int)GamepadButton.DpadRight ? "D-RIGHT" : b == (int)GamepadButton.North ? "TRIANGLE" : b == (int)GamepadButton.East ? "CIRCLE" : b == (int)GamepadButton.South ? "CROSS" :
                b == (int)GamepadButton.West ? "SQUARE" : b == (int)GamepadButton.LeftStick ? "L3" : b == (int)GamepadButton.RightStick ? "R3" : b == (int)GamepadButton.LeftShoulder ? "L1" :
                b == (int)GamepadButton.RightShoulder ? "R1" : b == (int)GamepadButton.LeftTrigger ? "L2" : b == (int)GamepadButton.RightTrigger ? "R2" : "SELECT";
            return GameInput.Pad(s);
        }

        /// <summary>Both, for a prompt that doesn't know which is in use.</summary>
        public static string Either(Act a) => PadName(a) == "-" ? KeyName(a) : KeyName(a) == "-" ? PadName(a) : KeyName(a) + " / " + PadName(a);
    }
}
