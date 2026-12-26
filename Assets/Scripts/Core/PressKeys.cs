using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ScrapJockey
{
    /// <summary>
    /// -press "2:down 2.5:enter 6:w" taps those keys that many seconds after the game starts, for checking screens with
    /// nobody at the keyboard (RSB-T54). They're queued on a keyboard of its own as the system would send them, letters as
    /// text too, so everything that reads the keyboard hears them, with the window in front or not. The real keyboard and
    /// pads are off meanwhile. The session saves nothing; -save-opponents lets the workshop write its opponents' files.
    /// </summary>
    public sealed class PressKeys : MonoBehaviour
    {
        const int HeldFrames = 3;

        struct Tap { public float At; public Key Key; public char Letter; }

        /// <summary>Set when the game was started with -press.</summary>
        public static readonly bool On = Array.IndexOf(Environment.GetCommandLineArgs(), "-press") >= 0;
        /// <summary>A -press session that may write, rename and delete opponents' files.</summary>
        public static readonly bool SavesOpponents = On && Array.IndexOf(Environment.GetCommandLineArgs(), "-save-opponents") >= 0;

        readonly List<Tap> taps = new List<Tap>();
        Keyboard keys;
        int next, release;
        float clock;

        void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-press");
            Read(i >= 0 && i + 1 < args.Length ? args[i + 1] : "");
            // Before the keyboard is added: one added to a window that isn't in front starts switched off.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keys = InputSystem.AddDevice<Keyboard>("PressKeys");
            foreach (InputDevice d in InputSystem.devices)
                if (d != keys && (d is Keyboard || d is Gamepad)) InputSystem.DisableDevice(d);
            keys.MakeCurrent();
        }

        void OnDestroy()
        {
            if (keys != null && keys.added) InputSystem.RemoveDevice(keys);
        }

        void Read(string script)
        {
            foreach (string s in script.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
            {
                int colon = s.IndexOf(':');
                if (colon > 0 && float.TryParse(s.Substring(0, colon), NumberStyles.Float, CultureInfo.InvariantCulture, out float at) &&
                    KeyOf(s.Substring(colon + 1), out Tap t))
                {
                    t.At = at;
                    taps.Add(t);
                }
                else Debug.LogError("[ScrapJockey] -press can't read \"" + s + "\". It's seconds:key, such as 2.5:enter");
            }
            // In time order; keys given the same time keep the order they were written in.
            var order = new List<Tap>(taps);
            taps.Sort((a, b) => a.At != b.At ? a.At.CompareTo(b.At) : order.IndexOf(a).CompareTo(order.IndexOf(b)));
        }

        static bool KeyOf(string name, out Tap t)
        {
            t = default;
            name = name.ToLowerInvariant();
            if (name.Length == 1)
            {
                char c = name[0];
                if (c >= 'a' && c <= 'z') t.Key = Key.A + (c - 'a');
                else if (c >= '1' && c <= '9') t.Key = Key.Digit1 + (c - '1');
                else if (c == '0') t.Key = Key.Digit0;
                else if (c == '-') t.Key = Key.Minus;
                else return false;
                t.Letter = c;
                return true;
            }
            switch (name)
            {
                case "up": t.Key = Key.UpArrow; return true;
                case "down": t.Key = Key.DownArrow; return true;
                case "left": t.Key = Key.LeftArrow; return true;
                case "right": t.Key = Key.RightArrow; return true;
                case "esc": t.Key = Key.Escape; return true;
                case "space": t.Key = Key.Space; t.Letter = ' '; return true;
            }
            // Any other by the Input System's own name: enter, tab, backspace, f11. A number would pass as a key's index.
            return name.Length > 0 && char.IsLetter(name[0]) && Enum.TryParse(name, true, out t.Key) && t.Key != Key.None;
        }

        /// <summary>One key at a time, each let go before the next, so a key given twice running is two presses.</summary>
        void Update()
        {
            clock += Time.unscaledDeltaTime;
            if (release > 0)
            {
                if (--release == 0) InputSystem.QueueStateEvent(keys, new KeyboardState());
                return;
            }
            if (next >= taps.Count || clock < taps[next].At) return;
            Tap t = taps[next++];
            InputSystem.QueueStateEvent(keys, new KeyboardState(t.Key));
            if (t.Letter != '\0') InputSystem.QueueTextEvent(keys, t.Letter);
            release = HeldFrames;
            Debug.Log("[ScrapJockey] press " + t.Key + " at " + clock.ToString("0.00", CultureInfo.InvariantCulture) + "s, " + Game.I.State + (Game.I.State == Game.Mode.Bout ? " " + Match.I.Phase + " hp " + PlayerRig.I.Hp.ToString("0.00", CultureInfo.InvariantCulture) + " to " + Opponent.I.Hp.ToString("0.00", CultureInfo.InvariantCulture) : ""));
        }
    }
}
