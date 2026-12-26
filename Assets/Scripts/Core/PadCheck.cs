using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ScrapJockey
{
    /// <summary>Works the three layers with a pad and a keyboard that aren't there, and logs what each one came to (RSB-T124). Part of -shots.</summary>
    public static class PadCheck
    {
        public static IEnumerator Run()
        {
            // A window that isn't in front has its keyboard switched off, and somebody may be using the machine meanwhile.
            var behaviour = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            bool kept = Binds.Keep;
            Binds.Keep = false;
            Binds.Reset();
            Gamepad pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            GamepadState none = new GamepadState();
            GamepadState Sticks(float lx, float ly, float rx, float ry, params GamepadButton[] held)
            {
                var s = new GamepadState { leftStick = new Vector2(lx, ly), rightStick = new Vector2(rx, ry) };
                foreach (GamepadButton b in held) s = s.WithButton(b);
                return s;
            }
            const GamepadButton lb = GamepadButton.LeftShoulder, rb = GamepadButton.RightShoulder;
            var tries = new (string Name, GamepadState Do, Func<PilotInput, bool> Ok)[]
            {
                ("left stick up jabs", Sticks(0, 1, 0, 0), p => p.Straight0),
                ("right stick up crosses", Sticks(0, 0, 0, 1), p => p.Straight1),
                ("left stick left hooks", Sticks(-1, 0, 0, 0), p => p.Hook0),
                ("right stick right hooks", Sticks(0, 0, 1, 0), p => p.Hook1),
                ("right stick down uppercuts", Sticks(0, 0, 0, -1), p => p.Upper1),
                ("left stick right holds the phone", Sticks(1, 0, 0, 0), p => p.Phone0 && p.GuardHigh0 && !p.AnyPunch),
                ("right stick left holds the phone", Sticks(0, 0, -1, 0), p => p.Phone1 && p.GuardHigh1 && !p.AnyPunch),
                ("B hooks", new GamepadState().WithButton(GamepadButton.East), p => p.Hook1),
                ("RB and left stick left dodges left", Sticks(-1, 0, 0, 0, rb), p => p.LeanLeft && !p.AnyPunch),
                ("RB and right stick right dodges right", Sticks(0, 0, 1, 0, rb), p => p.LeanRight && !p.AnyPunch),
                ("RB and stick down ducks", Sticks(0, -1, 0, 0, rb), p => p.Duck && !p.AnyPunch),
                ("RB and stick up steps back", Sticks(0, 1, 0, 0, rb), p => p.Move.y < -0.5f && !p.AnyPunch),
                ("LB alone covers up lightly", new GamepadState().WithButton(lb), p => p.GuardHigh0 && p.GuardHigh1 && p.Depth(0) < 0.5f),
                ("LB and left stick blocks left only, deep", Sticks(-1, 0, 0, 0, lb), p => p.GuardHigh0 && !p.GuardHigh1 && p.Depth(0) > 0.9f && !p.AnyPunch),
                ("LB and right stick down blocks low", Sticks(0, 0, 0, -1, lb), p => p.GuardLow1 && !p.AnyPunch),
                ("half a left trigger is half a block", new GamepadState { leftTrigger = 0.5f }, p => p.GuardHigh0 && p.Depth(0) > 0.3f && p.Depth(0) < 0.7f)
            };
            int good = 0;
            foreach (Gamepad any in Gamepad.all) Debug.Log("[ScrapJockey] pad: there is " + any.name + " (" + any.displayName + ")" + (any == pad ? ", this test's" : ""));
            foreach (var t in tries)
            {
                InputSystem.QueueStateEvent(pad, none);
                yield return new WaitForSecondsRealtime(0.6f);
                bool ok = false;
                InputSystem.QueueStateEvent(pad, t.Do);
                for (int i = 0; i < 6; i++) { yield return null; ok |= t.Ok(GameInput.I.Pilot); }
                if (ok) good++;
                else Debug.Log("[ScrapJockey] pad: NOT RIGHT: " + t.Name);
            }
            Debug.Log("[ScrapJockey] pad: " + good + " of " + tries.Length + " right, labels " + GameInput.I.PunchLabel(1, PunchType.Hook));
            // Left, under to the right and the right hook, all on the right stick and one button.
            InputSystem.QueueStateEvent(pad, Sticks(-1, 0, 0, 0, rb));
            yield return new WaitForSecondsRealtime(0.12f);
            InputSystem.QueueStateEvent(pad, Sticks(1, 0, 0, 0, rb));
            yield return new WaitForSecondsRealtime(0.45f);
            InputSystem.QueueStateEvent(pad, Sticks(0, 0, 1, 0));
            float until = Time.realtimeSinceStartup + 0.6f;
            while (!PlayerRig.I.FromOutside(1) && Time.realtimeSinceStartup < until) yield return null;
            Debug.Log("[ScrapJockey] pad: RB with left then right, then a right hook, from the outside " + PlayerRig.I.FromOutside(1));
            // The jab put on B, which hands the right hook the jab's old button.
            InputSystem.QueueStateEvent(pad, none);
            yield return new WaitForSecondsRealtime(0.3f);
            Binds.SetPad(Act.Jab, (int)GamepadButton.East);
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.East));
            bool moved = false, given = false;
            for (int i = 0; i < 6; i++) { yield return null; moved |= GameInput.I.Pilot.Straight0 && !GameInput.I.Pilot.Hook1; }
            InputSystem.QueueStateEvent(pad, none);
            yield return new WaitForSecondsRealtime(0.3f);
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.DpadUp));
            for (int i = 0; i < 6; i++) { yield return null; given |= GameInput.I.Pilot.Hook1 && !GameInput.I.Pilot.Straight0; }
            Debug.Log("[ScrapJockey] pad: rebound " + moved + ", swapped " + given);
            Binds.Reset();
            InputSystem.QueueStateEvent(pad, none);
            yield return null;
            InputSystem.RemoveDevice(pad);
            yield return Keys();
            Binds.Keep = kept;
            InputSystem.settings.backgroundBehavior = behaviour;
        }

        static IEnumerator Keys()
        {
            Keyboard keys = InputSystem.AddDevice<Keyboard>();
            yield return null;
            var tries = new (string Name, Key[] Do, Func<PilotInput, bool> Ok)[]
            {
                ("W jabs", new[] { Key.W }, p => p.Straight0),
                ("A hooks", new[] { Key.A }, p => p.Hook0),
                ("S uppercuts", new[] { Key.S }, p => p.Upper0),
                ("D holds the phone", new[] { Key.D }, p => p.Phone0 && !p.AnyPunch),
                ("up crosses", new[] { Key.UpArrow }, p => p.Straight1),
                ("right hooks", new[] { Key.RightArrow }, p => p.Hook1),
                ("down uppercuts", new[] { Key.DownArrow }, p => p.Upper1),
                ("left holds the phone", new[] { Key.LeftArrow }, p => p.Phone1 && !p.AnyPunch),
                ("Ctrl covers up", new[] { Key.LeftCtrl }, p => p.GuardHigh0 && p.GuardHigh1),
                ("Ctrl and W blocks high on the left", new[] { Key.LeftCtrl, Key.W }, p => p.GuardHigh0 && p.Block0 > 0.5f && !p.GuardHigh1 && !p.AnyPunch),
                ("Ctrl and down blocks low on the right", new[] { Key.LeftCtrl, Key.DownArrow }, p => p.GuardLow1 && !p.AnyPunch),
                ("Space and A dodges left", new[] { Key.Space, Key.A }, p => p.LeanLeft && !p.AnyPunch),
                ("Space and right dodges right", new[] { Key.Space, Key.RightArrow }, p => p.LeanRight && !p.AnyPunch),
                ("Space and S ducks", new[] { Key.Space, Key.S }, p => p.Duck && !p.AnyPunch),
                ("Space and W steps back", new[] { Key.Space, Key.W }, p => p.Move.y < -0.5f && !p.AnyPunch)
            };
            int good = 0;
            foreach (var t in tries)
            {
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return new WaitForSecondsRealtime(0.6f);
                bool ok = false;
                InputSystem.QueueStateEvent(keys, new KeyboardState(t.Do));
                for (int i = 0; i < 6; i++) { yield return null; ok |= t.Ok(GameInput.I.Pilot); }
                if (ok) good++;
                else Debug.Log("[ScrapJockey] keys: NOT RIGHT: " + t.Name + (Application.isFocused ? "" : " (window not in front)"));
            }
            Debug.Log("[ScrapJockey] keys: " + good + " of " + tries.Length + " right");
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null;
            InputSystem.RemoveDevice(keys);
        }
    }
}
