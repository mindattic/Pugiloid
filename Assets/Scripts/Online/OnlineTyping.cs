using UnityEngine;
using UnityEngine.InputSystem;

namespace ScrapFighter
{
    /// <summary>
    /// Names, passwords and room numbers (RSB-T60): typed, or picked off a grid of letters with the pad. Everything is in
    /// capitals, passwords too, so one read out over the phone works.
    /// </summary>
    public sealed partial class OnlineMode
    {
        sealed class Field
        {
            public string Label, Hint, Text = "";
            public int Most;
            public bool Digits;
        }

        readonly Field nameField = new Field { Label = "WHAT SHOULD WE CALL YOU?", Hint = "The other pilots see this.", Most = Protocol.NameLength };
        readonly Field hostField = new Field { Label = "WHAT'S THE ROOM CALLED?", Hint = "Leave it empty and it's named after you.", Most = 24 };
        readonly Field hostPass = new Field { Label = "PASSWORD", Hint = "Leave it empty and anyone can come in.", Most = 24 };
        readonly Field passField = new Field { Label = "THIS ROOM HAS A PASSWORD", Hint = "Ask whoever opened it.", Most = 24 };
        readonly Field numberField = new Field { Label = "WHICH ROOM?", Hint = "The three digits at the top of their screen.", Most = 3, Digits = true };

        const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 -.'!?", Numbers = "0123456789";
        const int Across = 11;
        Field typing;
        string before = "";
        int letter;
        bool listening;

        string Grid => typing != null && typing.Digits ? Numbers : Letters;

        void Edit(Field f, string text)
        {
            typing = f;
            before = f.Text;
            f.Text = text ?? f.Text;
            letter = 0;
            if (!listening && Keyboard.current != null) { Keyboard.current.onTextInput += Typed; listening = true; }
        }

        void StopTyping()
        {
            typing = null;
            if (listening && Keyboard.current != null) Keyboard.current.onTextInput -= Typed;
            listening = false;
        }

        void Typed(char c)
        {
            if (typing == null || typing.Text.Length >= typing.Most || char.IsControl(c) || c == '<' || c == '>' || char.IsSurrogate(c)) return;
            if (typing.Digits && (c < '0' || c > '9')) return;
            if (c == ' ' && typing.Text == "") return;
            typing.Text += char.ToUpperInvariant(c);
            AudioHub.I.Play(Sfx.Select, 0.35f);
        }

        void TypingTick()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            GameInput gi = GameInput.I;
            if ((kb != null && kb.backspaceKey.wasPressedThisFrame || pad != null && pad.buttonWest.wasPressedThisFrame) && typing.Text.Length > 0)
            {
                typing.Text = typing.Text.Substring(0, typing.Text.Length - 1);
                AudioHub.I.Play(Sfx.Select, 0.35f);
            }
            if (kb != null && kb.escapeKey.wasPressedThisFrame || pad != null && pad.buttonEast.wasPressedThisFrame) { Finish(false); return; }
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) || pad != null && pad.startButton.wasPressedThisFrame) { Finish(true); return; }
            if (pad != null && pad.buttonSouth.wasPressedThisFrame) Typed(Grid[letter]);
            // W and S are letters here, so only the arrows and the pad move.
            bool wasd = kb != null && (kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame);
            int x = (gi.Right ? 1 : 0) - (gi.Left ? 1 : 0), y = wasd ? 0 : (gi.Down ? 1 : 0) - (gi.Up ? 1 : 0);
            if (x == 0 && y == 0) return;
            letter = Mathf.Clamp(letter + x + y * Across, 0, Grid.Length - 1);
            AudioHub.I.Play(Sfx.Select, 0.3f);
        }

        void Finish(bool keep)
        {
            Field f = typing;
            string text = f.Text.Trim();
            if (keep && f == nameField && text == "") return;
            if (keep && f == numberField && text.Length != 3) { Say("A ROOM'S NUMBER IS THREE DIGITS."); return; }
            StopTyping();
            f.Text = keep ? text : before;
            AudioHub.I.Play(keep ? Sfx.Clink : Sfx.Back);
            if (f == nameField)
            {
                if (!keep) { if (player == "") leaving = true; else Go(Page.Lobby); return; }
                player = Protocol.CleanName(text, Protocol.NameLength, "PILOT");
                if (!nameGiven && !PressKeys.On && !Flagged) { PlayerPrefs.SetString(NameKey, player); PlayerPrefs.Save(); }
                nameGiven |= PressKeys.On || Flagged;
                Connect();                     // a line has the name it began with
            }
            else if (f == numberField)
            {
                if (!keep) { Go(Page.Lobby); return; }
                Listed r = rooms.Find(x => x.Id == text);
                if (r == null) { Say("THERE'S NO ROOM " + text + "."); Go(Page.Lobby); return; }
                wanted = r;
                Go(Page.Choice);
            }
            else if (f == passField)
            {
                Go(Page.Lobby);
                if (keep) Ask(wantedId, wantWatch, f.Text);
                f.Text = "";
            }
            else BuildRows();
        }
    }
}
