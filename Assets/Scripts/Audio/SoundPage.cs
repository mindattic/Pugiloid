using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// How loud everything is (RSB-T97): master over the lot, and sound effects, music and voices under it. All are at the
    /// top until somebody turns them down, and they're remembered.
    /// </summary>
    public static class Mixer
    {
        public enum Of { Master, Effects, Music, Voice }
        public const int Top = 10;
        static readonly string[] Keys = { "scrapjockey.volume.master", "scrapjockey.volume.effects", "scrapjockey.volume.music", "scrapjockey.volume.voice" };
        static int[] at;

        static int[] At
        {
            get
            {
                if (at != null) return at;
                at = new int[Keys.Length];
                for (int i = 0; i < at.Length; i++) at[i] = Mathf.Clamp(PlayerPrefs.GetInt(Keys[i], Top), 0, Top);
                return at;
            }
        }

        public static int Get(Of w) => At[(int)w];

        /// <summary>What to multiply by. Squared, so halfway along sounds about half as loud.</summary>
        public static float Gain(Of w)
        {
            float v = At[(int)w] / (float)Top;
            return v * v;
        }

        /// <summary>True if that moved it.</summary>
        public static bool Set(Of w, int to)
        {
            to = Mathf.Clamp(to, 0, Top);
            if (At[(int)w] == to) return false;
            At[(int)w] = to;
            if (!PressKeys.On) PlayerPrefs.SetInt(Keys[(int)w], to);
            if (w == Of.Master) AudioHub.I.ApplyMaster();
            return true;
        }
    }

    /// <summary>The four sliders, over whichever menu opened them. Whoever ticks that menu ticks this instead while it's open.</summary>
    public static class SoundPage
    {
        static readonly string[] Names = { "MASTER", "SOUND EFFECTS", "MUSIC", "VOICES" };
        const int BackRow = 4;
        const float RowTop = 250f, RowStep = 62f, RowHeight = 50f, BarWidth = 400f;

        public static bool IsOpen { get; private set; }
        static int row, dragging = -1;

        public static void Open()
        {
            IsOpen = true;
            row = 0;
            dragging = -1;
        }

        public static void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            PlayerPrefs.Save();
            Game.I.Relabel();
            Debug.Log("[ScrapJockey] sound: " + AudioHub.I.Levels);
        }

        public static void Tick(GameInput gi)
        {
            // Pause first: the pad's Start is both Pause and Confirm.
            if (gi.Pause || gi.Back || gi.Confirm && row == BackRow) { Leave(); return; }
            int was = row;
            if (gi.Up) row = (row + BackRow) % (BackRow + 1);
            if (gi.Down) row = (row + 1) % (BackRow + 1);
            if (row != was) AudioHub.I.Play(Sfx.Select, 0.5f);
            if (row != BackRow && gi.Left != gi.Right) Move(row, Mixer.Get((Mixer.Of)row) + (gi.Right ? 1 : -1));
        }

        static void Leave()
        {
            Close();
            AudioHub.I.Play(Sfx.Back);
        }

        /// <summary>Moves a slider and lets you hear what it moved; the music is playing already.</summary>
        static void Move(int which, int to)
        {
            var w = (Mixer.Of)which;
            int from = Mixer.Get(w);
            if (!Mixer.Set(w, to)) return;
            if (to > from && AudioHub.I.Muted) AudioHub.I.ToggleMute();
            if (w == Mixer.Of.Voice) Ringside.I.Sample();
            else if (w != Mixer.Of.Music) AudioHub.I.Play(Sfx.Hit);
        }

        static Rect Row(int i) => new Rect(Ui.Width * 0.5f - 400f, RowTop + i * RowStep, 800f, RowHeight);
        static Rect Bar(int i) => new Rect(Ui.Width * 0.5f - 90f, RowTop + i * RowStep + 13f, BarWidth, RowHeight - 26f);

        public static void Draw()
        {
            Mouse(Event.current);
            if (Event.current.type != EventType.Repaint) return;
            float W = Ui.Width;
            Ui.Fill(new Rect(0f, 0f, W, Ui.Height), new Color(0f, 0f, 0f, 0.95f));
            Ui.Text(new Rect(0f, 120f, W, 80f), "SOUND", 64, Pal.Bright);
            for (int i = 0; i <= BackRow; i++)
            {
                bool sel = i == row;
                Rect r = Row(i);
                Color c = sel ? Pal.Bright : Pal.Mid;
                if (sel)
                {
                    Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.65f));
                    Ui.Frame(r, Pal.Bright);
                }
                if (i == BackRow) { Ui.Text(r, "BACK", 26, c); continue; }
                int v = Mixer.Get((Mixer.Of)i);
                Ui.Text(new Rect(r.x + 20f, r.y, 280f, r.height), Names[i], 26, c, TextAnchor.MiddleLeft);
                Ui.Segments(Bar(i), v / (float)Mixer.Top, Mixer.Top, c, new Color(0.2f, 0f, 0f, 1f));
                Ui.Text(new Rect(r.xMax - 90f, r.y, 74f, r.height), v * 100 / Mixer.Top + "%", 22, c, TextAnchor.MiddleRight);
            }
            Ui.Text(new Rect(0f, 590f, W, 30f), AudioHub.I.Muted ? "ALL SOUND IS OFF.  M TURNS IT BACK ON" : "LEFT / RIGHT  LOUDER OR QUIETER          M  ALL SOUND OFF", 18, AudioHub.I.Muted ? Pal.Bright : Pal.Mid);
        }

        static void Mouse(Event e)
        {
            if (!e.isMouse) return;
            if (e.type == EventType.MouseUp) dragging = -1;
            if (e.type == EventType.MouseDown && e.button == 0)
                for (int i = 0; i <= BackRow; i++)
                {
                    if (!Row(i).Contains(e.mousePosition)) continue;
                    row = i;
                    if (i == BackRow) Leave();
                    else if (e.mousePosition.x > Bar(i).x - 20f) dragging = i;
                    break;
                }
            if (dragging >= 0 && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
                Move(dragging, Mathf.RoundToInt((e.mousePosition.x - Bar(dragging).x) / BarWidth * Mixer.Top));
            e.Use();        // the menu underneath doesn't hear it
        }
    }
}
