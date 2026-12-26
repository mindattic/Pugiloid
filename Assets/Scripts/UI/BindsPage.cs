using UnityEngine;
using UnityEngine.InputSystem;

namespace ScrapJockey
{
    /// <summary>
    /// Where the controls are rebound (RSB-T142), over whichever menu opened it: every action with its key and its pad button. Pick one,
    /// press the new one. The last four are switches: the sticks swapped, block and dodge that stay on, everything back as it was, and out.
    /// </summary>
    public static class BindsPage
    {
        const int Tall = 14, Swap = 24, Latch = 25, Reset = 26, Back = 27;
        const float Top = 104f, Step = 38f;
        public static bool IsOpen { get; private set; }
        /// <summary>Waiting for the new key or button: nothing else hears it.</summary>
        public static bool Listening { get; private set; }
        static int row, col, openedIn;

        static int At => (col / 2) * Tall + row;
        static bool OnPad => col % 2 == 1;

        public static void Open()
        {
            IsOpen = true;
            Listening = false;
            row = 0;
            col = Gamepad.current != null ? 1 : 0;
            openedIn = Time.frameCount;
        }

        public static void Close() => IsOpen = Listening = false;

        public static void Tick(GameInput gi)
        {
            if (Time.frameCount == openedIn) return;
            if (Listening) { Listen(); return; }
            if (gi.Back || gi.Pause) { Leave(); return; }
            int was = row * 4 + col;
            if (gi.Up) row = (row + Tall - 1) % Tall;
            if (gi.Down) row = (row + 1) % Tall;
            if (gi.Left) col = (col + 3) % 4;
            if (gi.Right) col = (col + 1) % 4;
            if (row * 4 + col != was) AudioHub.I.Play(Sfx.Select, 0.5f);
            else if (gi.Confirm) Choose();
            else if (At < Binds.Count && Keyboard.current != null && Keyboard.current.deleteKey.wasPressedThisFrame) Give(Key.None, Binds.None);
        }

        static void Leave()
        {
            Close();
            AudioHub.I.Play(Sfx.Back);
        }

        static void Choose()
        {
            AudioHub.I.Play(Sfx.Select);
            if (At == Swap) Binds.SwapSticks = !Binds.SwapSticks;
            else if (At == Latch) Binds.Latch = !Binds.Latch;
            else if (At == Reset) Binds.Reset();
            else if (At == Back) Leave();
            else { Listening = true; openedIn = Time.frameCount; }
        }

        static void Listen()
        {
            bool stop = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame || Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
            if (stop || OnPad && Gamepad.current == null) { Listening = false; AudioHub.I.Play(Sfx.Back); return; }
            Key k = OnPad ? Key.None : Binds.AnyKey();
            int b = OnPad ? Binds.AnyPad() : Binds.None;
            if (k == Key.None && b == Binds.None) return;
            Give(k, b);
            Listening = false;
        }

        static void Give(Key k, int b)
        {
            if (OnPad) Binds.SetPad((Act)At, b); else Binds.SetKey((Act)At, k);
            AudioHub.I.Play(Sfx.Advance);
            Debug.Log("[ScrapJockey] controls: " + Binds.Names[At] + " is " + Binds.KeyName((Act)At) + " and " + Binds.PadName((Act)At));
        }

        static float X(int side) => Ui.Width * 0.5f + (side == 0 ? -610f : 20f);
        static Rect Cell(int i, bool pad) => new Rect(X(i / Tall) + (pad ? 420f : 250f), Top + i % Tall * Step, 160f, 32f);
        static Rect Whole(int i) => new Rect(X(1), Top + i % Tall * Step, 580f, 32f);

        public static void Draw()
        {
            Mouse(Event.current);
            if (Event.current.type != EventType.Repaint) return;
            float W = Ui.Width;
            Ui.Fill(new Rect(0f, 0f, W, Ui.Height), new Color(0f, 0f, 0f, 0.96f));
            Ui.Text(new Rect(0f, 8f, W, 56f), "YOUR CONTROLS", 44, Pal.Bright);
            for (int side = 0; side < 2; side++)
            {
                Ui.Text(new Rect(X(side) + 250f, 70f, 160f, 28f), "KEY", 17, Pal.Mid);
                Ui.Text(new Rect(X(side) + 420f, 70f, 160f, 28f), "PAD", 17, Pal.Mid);
            }
            for (int i = 0; i < Tall * 2; i++)
            {
                if (i >= Binds.Count)
                {
                    string s = i == Swap ? "STICKS   " + (Binds.SwapSticks ? "SWAPPED" : "LEFT STICK IS THE LEFT HAND") : i == Latch ? "BLOCK AND DODGE   " + (Binds.Latch ? "PRESS ON, PRESS OFF" : "WHILE HELD") :
                               i == Reset ? "PUT THEM ALL BACK" : "DONE";
                    Box(Whole(i), s, i == At);
                    continue;
                }
                bool here = i == At;
                Ui.Text(new Rect(X(i / Tall), Top + i % Tall * Step, 246f, 32f), Binds.Names[i], 18, here ? Pal.Bright : Pal.Mid, TextAnchor.MiddleLeft);
                for (int p = 0; p < 2; p++)
                {
                    bool sel = here && OnPad == (p == 1);
                    Box(Cell(i, p == 1), sel && Listening ? "PRESS IT" : p == 1 ? Binds.PadName((Act)i) : Binds.KeyName((Act)i), sel);
                }
            }
            string say = Listening ? (OnPad ? "PRESS THE NEW BUTTON          START  LEAVE IT" : "PRESS THE NEW KEY          ESC  LEAVE IT")
                                   : "ENTER  CHANGE IT          DELETE  TAKE IT OFF          ESC  DONE";
            Ui.Text(new Rect(0f, Ui.Height - 72f, W, 28f), say, 19, Pal.Bright);
            Ui.Text(new Rect(0f, Ui.Height - 42f, W, 26f), "A flick of a stick punches too. Esc and Start always pause, and the menus keep their own keys.", 16, Pal.Mid);
        }

        static void Box(Rect r, string s, bool sel)
        {
            if (sel) Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.65f));
            Ui.Frame(r, sel ? Pal.Bright : Pal.Dark);
            Ui.Text(r, s, 17, sel ? Pal.Bright : Pal.Mid);
        }

        static void Mouse(Event e)
        {
            if (!e.isMouse) return;
            if (e.type == EventType.MouseDown && e.button == 0 && !Listening)
                for (int i = 0; i < Tall * 2; i++)
                    for (int p = 0; p < 2; p++)
                        if ((i >= Binds.Count ? Whole(i) : Cell(i, p == 1)).Contains(e.mousePosition))
                        {
                            row = i % Tall;
                            col = i / Tall * 2 + p;
                            Choose();
                            e.Use();
                            return;
                        }
            e.Use();
        }
    }
}
