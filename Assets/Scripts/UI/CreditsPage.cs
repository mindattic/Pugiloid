using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// Who the fighting was learned from and what the game was made with (RSB-T136), over the title and at the end of the story. It's the
    /// same list as ATTRIBUTIONS.md: a new one goes in both.
    /// </summary>
    public static class CreditsPage
    {
        static readonly string[,] Learned =
        {
            { "COACH JONNIE SALMON", "Hold the Phone! Boxing Catch and Counter Drill", "YOUTUBE" },
            { "TONY JEFFRIES", "How to Keep Balance in Boxing when Throwing Long Combinations", "YOUTUBE" },
            { "EXPERTBOXING", "7 Easy Boxing Counters", "EXPERTBOXING.COM" },
            { "EXPERTBOXING", "10 Counters for the Right Hand", "EXPERTBOXING.COM" },
            { "MYBOXINGCOACH", "Counter Punching", "MYBOXINGCOACH.COM" },
            { "UNIVERSITY OF LINCOLN", "On trunk rotation in punching", "SAS.BLOGS.LINCOLN.AC.UK" },
            { "CUNY PRESSBOOKS", "Basic Boxing Punches for Beginners", "PRESSBOOKS.CUNY.EDU" },
        };

        static readonly string[,] Made =
        {
            { "CLAUDE OPUS 5.6", "Programming, with MindAttic", "ANTHROPIC" },
            { "KOKORO-82M BY HEXGRAD", "The announcers' voices", "APACHE 2.0" },
            { "MIDJOURNEY", "The stills of the people, the places and the crowd", "" },
            { "UNITY", "The engine", "" },
        };

        public static bool IsOpen { get; private set; }
        public static void Open() => IsOpen = true;
        public static void Close() => IsOpen = false;

        public static void Tick(GameInput gi)
        {
            if (!gi.Pause && !gi.Back && !gi.Confirm) return;
            Close();
            AudioHub.I.Play(Sfx.Back);
        }

        public static void Draw()
        {
            if (Event.current.type == EventType.MouseDown) { Close(); Event.current.Use(); return; }
            if (Event.current.isMouse) { Event.current.Use(); return; }
            if (Event.current.type != EventType.Repaint) return;
            Ui.Fill(new Rect(0f, 0f, Ui.Width, Ui.Height), new Color(0f, 0f, 0f, 0.95f));
            Ui.Text(new Rect(0f, 40f, Ui.Width, 70f), "CREDITS", 56, Pal.Bright);
            Lists(136f);
            Ui.Text(new Rect(0f, Ui.Height - 60f, Ui.Width, 30f), "ENTER / ESC  BACK", 20, Pal.Mid);
        }

        /// <summary>Both lists from that height down, 440 tall.</summary>
        public static void Lists(float y)
        {
            y = List("THE BOXING WAS LEARNED FROM", Learned, y) + 18f;
            y = List("MADE WITH", Made, y);
            Ui.Text(new Rect(0f, y + 8f, Ui.Width, 24f), "None of the coaches and authors above took part in this game or endorse it.", 16, Pal.Mid);
        }

        static float List(string title, string[,] rows, float y)
        {
            float x = Ui.Width * 0.5f - 590f;
            Ui.Text(new Rect(x, y, 900f, 30f), title, 20, Pal.Bright, TextAnchor.MiddleLeft);
            y += 34f;
            for (int i = 0; i < rows.GetLength(0); i++, y += 28f)
            {
                Ui.Text(new Rect(x, y, 300f, 26f), rows[i, 0], 17, Pal.Bright, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x + 300f, y, 640f, 26f), rows[i, 1], 17, Pal.Mid, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x + 930f, y, 250f, 26f), rows[i, 2], 15, Pal.Mid, TextAnchor.MiddleRight);
            }
            return y;
        }
    }
}
