using UnityEngine;

namespace ScrapJockey
{
    /// <summary>What the story draws over its pictures (RSB-T49): words, names, prompts, the log, the season and the menus.</summary>
    public sealed partial class StoryMode
    {
        const int WordSize = 26;
        const float TextTop = 576f, LineTall = 34f;

        /// <summary>A slow swell between two reds, for whatever is waiting to be pressed.</summary>
        static Color Waiting => Color.Lerp(Pal.Mid, Pal.Bright, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f));

        static float Left => Mathf.Max(40f, Ui.Width * 0.5f - 460f);

        public void Draw()
        {
            StoryStage.I.Draw(page == Page.Scene ? fade : Mathf.Max(fade, page == Page.Credits ? 0.55f : 0f));
            switch (page)
            {
                case Page.Scene: DrawWords(); break;
                case Page.Front: DrawFront(); break;
                case Page.Season: DrawSeason(); break;
                case Page.Credits: DrawCredits(); break;
                case Page.Board: DrawBoard(); break;
            }
            if (page == Page.Scene && !menuOpen && !logOpen && Clicked(new Rect(0f, 0f, Ui.Width, Ui.Height)))
            {
                Event.current.Use();
                Press();
            }
            if (menuOpen) DrawMenu();
            if (logOpen) DrawLog();
        }

        static bool Clicked(Rect r) => Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition);

        // ---------------------------------------------------------------- scenes

        void DrawWords()
        {
            float W = Ui.Width, x = Left;
            if (captionText != "" && caption < 4.4f)
            {
                float a = Mathf.Clamp01(Mathf.Min(caption * 1.6f - 0.3f, (4.4f - caption) * 1.6f));
                Ui.Text(new Rect(x, StoryStage.Top + StoryStage.Tall - 44f, W - x * 2f, 30f), captionText, 22, new Color(1f, 0f, 0f, a), TextAnchor.MiddleLeft);
            }
            if (now == null || fading) return;
            switch (now.Kind)
            {
                case BeatKind.Say:
                    DrawSpeech(x);
                    if (!Typing) Ui.Text(new Rect(W - x - 120f, 684f, 120f, 26f), "ENTER", 16, Waiting, TextAnchor.MiddleRight);
                    break;
                case BeatKind.Do:
                    Button(new Rect(W * 0.5f - 300f, 592f, 600f, 58f), now.Text, 26, true, null);
                    Ui.Text(new Rect(0f, 656f, W, 26f), "ENTER", 16, Pal.Mid);
                    break;
                case BeatKind.Choose:
                    string[] ways = now.Text.Split('|');
                    for (int i = 0; i < ways.Length; i++)
                    {
                        int which = i;
                        Button(new Rect(W * 0.5f - 410f + i * 420f, 592f, 400f, 62f), ways[i], 28, choice == i, () =>
                        {
                            if (choice == which && waited > 0.8f) Decide(which);
                            else Turn(which);
                        });
                    }
                    Ui.Text(new Rect(0f, 662f, W, 26f), "LEFT / RIGHT          ENTER", 16, Pal.Mid);
                    return;
            }
            Ui.Text(new Rect(x, 684f, 600f, 26f), "TAB  SKIP SCENE     UP  WHAT WAS SAID     ESC  MENU", 15, Pal.Dark, TextAnchor.MiddleLeft);
        }

        void DrawSpeech(float x)
        {
            string name = StoryScript.NameOf(now.Who), role = StoryScript.RoleOf(now.Who);
            float wide = name.Length * 13.4f + 32f;
            var plate = new Rect(x - 16f, StoryStage.Top + StoryStage.Tall - 17f, wide, 34f);
            Ui.Fill(plate, Color.black);
            Ui.Frame(plate, Pal.Mid);
            Ui.Text(plate, name, 22, Pal.Bright);
            if (role != "") Ui.Text(new Rect(plate.xMax + 14f, StoryStage.Top + StoryStage.Tall + 1f, 500f, 24f), role, 15, Pal.Mid, TextAnchor.MiddleLeft);
            int left = Typing ? (int)letters : length;
            for (int i = 0; i < lines.Length && left > 0; i++)
            {
                string l = lines[i];
                Ui.Text(new Rect(x, TextTop + i * LineTall, 960f, LineTall), left >= l.Length ? l : l.Substring(0, left), WordSize, Pal.Bright, TextAnchor.MiddleLeft);
                left -= l.Length + 1;
            }
        }

        static void Button(Rect r, string text, int size, bool on, System.Action click)
        {
            Ui.Fill(r, on ? new Color(0.33f, 0f, 0f, 0.65f) : new Color(0f, 0f, 0f, 0.65f));
            Ui.Frame(r, on ? Waiting : Pal.Dark);
            Ui.Text(r, text, size, on ? Pal.Bright : Pal.Mid);
            if (click == null || !Clicked(r)) return;
            Event.current.Use();
            click();
        }

        /// <summary>Between rounds: your corner, what it has to say, and the advice the ring would have given.</summary>
        public void DrawCorner()
        {
            float W = Ui.Width;
            StoryStage.I.Draw(fade);
            if (now == null) return;
            DrawSpeech(Left);
            Ui.Text(new Rect(0f, 6f, W, 28f), "END OF ROUND " + Match.I.Round, 20, Pal.Mid);
            if (Match.I.Advice != "") Ui.Text(new Rect(Left, 650f, W - Left * 2f, 28f), Match.I.Advice.ToUpperInvariant(), 17, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(W - Left - 260f, 684f, 260f, 26f), "ENTER  ROUND " + (Match.I.Round + 1), 16, Waiting, TextAnchor.MiddleRight);
        }

        // ---------------------------------------------------------------- menus

        void DrawItems(float top, int size, bool across)
        {
            string[] items = Items;
            float W = Ui.Width, w = across ? (items.Length > 3 ? Mathf.Min(320f, (W - 60f) / items.Length - 12f) : 320f) : 420f, h = size + 20f;
            for (int i = 0; i < items.Length; i++)
            {
                int which = i;
                Rect r = across ? new Rect(W * 0.5f - (items.Length * (w + 12f) - 12f) * 0.5f + i * (w + 12f), top, w, h)
                                : new Rect(W * 0.5f - w * 0.5f, top + i * (h + 6f), w, h);
                Button(r, items[i], size, i == menu, () => Pick(which));
            }
        }

        void DrawMenu()
        {
            Ui.Fill(new Rect(0f, 0f, Ui.Width, Ui.Height), new Color(0f, 0f, 0f, 0.72f));
            DrawItems(250f, 28, false);
        }

        void DrawFront()
        {
            float W = Ui.Width;
            Ui.Text(new Rect(0f, 66f, W, 70f), "THE STORY", 56, Pal.Bright);
            string where = state.Step == Step.Done ? "THE DOCKET IS CLEAR" : state.at == 0 && (state.Step == Step.Opening || state.Step == Step.Spar) ? "THE OPENING" :
                           (state.Step == Step.Lost || state.Step == Step.Appeal ? "ON APPEAL:  " : "FIGHT " + Mathf.Min(state.at + 1, 10) + " OF 10, FOR:  ") + Matter.Matter.ToUpperInvariant();
            Ui.Text(new Rect(0f, 568f, W, 30f), sure ? "THIS GIVES UP THE DOCKET SO FAR. PARTS YOU'VE WON ARE KEPT." : where, 20, Pal.Mid);
            DrawItems(604f, 24, true);
        }

        void DrawCredits()
        {
            float W = Ui.Width;
            Ui.Text(new Rect(0f, 40f, W, 90f), "SCRAP JOCKEY", 72, Pal.Bright);
            Ui.Text(new Rect(0f, 128f, W, 36f), "IT IS SETTLED.", 26, Pal.Mid);
            CreditsPage.Lists(186f);
            if (still > 2.5f) Ui.Text(new Rect(0f, 670f, W, 30f), "ENTER  TITLE", 20, Waiting);
        }

        void DrawLog()
        {
            float W = Ui.Width, x = Left;
            Ui.Fill(new Rect(0f, 0f, W, Ui.Height), new Color(0f, 0f, 0f, 0.93f));
            Ui.Text(new Rect(x, 16f, 600f, 34f), "WHAT WAS SAID", 24, Pal.Bright, TextAnchor.MiddleLeft);
            // From the bottom up, as many as there's room for.
            float y = 670f;
            for (int i = log.Count - 1 - logUp; i >= 0; i--)
            {
                string[] words = StoryScript.Wrap(log[i].Text);
                bool act = log[i].Who == "";
                float tall = words.Length * 24f + 10f;
                y -= tall;
                if (y < 62f) break;
                if (!act) Ui.Text(new Rect(x, y, 200f, 24f), log[i].Who, 16, Pal.Mid, TextAnchor.MiddleLeft);
                for (int k = 0; k < words.Length; k++)
                    Ui.Text(new Rect(x + 210f, y + k * 24f, 800f, 24f), words[k], 18, act ? Pal.Mid : Pal.Bright, TextAnchor.MiddleLeft);
            }
            Ui.Text(new Rect(x, 684f, 600f, 26f), "UP / DOWN     ENTER  BACK", 15, Pal.Mid, TextAnchor.MiddleLeft);
            if (Clicked(new Rect(0f, 0f, W, Ui.Height))) { Event.current.Use(); logOpen = false; }
        }

        // ---------------------------------------------------------------- the season

        /// <summary>
        /// Tau Ceti is 11.9 light years off, and the engines never make light speed. They burn all the way: 120 years speeding up, then
        /// the Flotilla turns round and spends 120 slowing down. A steady push covers half the road by half time, so the average is 11.9 / 240
        /// and the most, at Turnover, is twice that: 9.9% of the speed of light. The docket is fought in the last seventy days before it.
        /// </summary>
        const float Crossing = 240f, LightYears = 11.9f, TopSpeed = 2f * LightYears / Crossing;
        const int DocketDays = 70, DaysAFight = 7;

        int DaysToTurnover => Mathf.Max(3, DocketDays - DaysAFight * state.at);

        void DrawSeason()
        {
            float W = Ui.Width, x = Mathf.Max(24f, W * 0.5f - 600f), wide = Mathf.Min(1200f, W - 48f), right = x + wide * 0.62f;
            Ui.Fill(new Rect(0f, StoryStage.Top, W, StoryStage.Tall), new Color(0f, 0f, 0f, 0.74f));
            Ui.Text(new Rect(x, 6f, 700f, 44f), "THE DOCKET", 34, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, 6f, wide, 44f), state.appeals == 0 ? "" : state.appeals == 1 ? "1 APPEAL" : state.appeals + " APPEALS", 18, Pal.Mid, TextAnchor.MiddleRight);

            Settlement[] all = StoryScript.Season;
            for (int i = 0; i < all.Length; i++)
            {
                bool past = i < state.at, next = i == state.at;
                float y = 60f + i * 43f;
                if (next)
                {
                    var r = new Rect(x - 8f, y - 2f, wide * 0.6f + 8f, 42f);
                    Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.5f));
                    Ui.Frame(r, Pal.Mid);
                }
                Color c = next ? Pal.Bright : past ? Pal.Mid : Pal.Dark;
                Ui.Text(new Rect(x, y, 70f, 38f), (1907 + i).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture), 18, c, TextAnchor.MiddleLeft);
                if (!past && !next) { Ui.Text(new Rect(x + 76f, y, 400f, 38f), "NOT YET READ", 16, c, TextAnchor.MiddleLeft); continue; }
                Ui.Text(new Rect(x + 76f, y - 1f, 620f, 22f), past ? all[i].Settled : "Fight for: " + all[i].Matter, 18, past ? Pal.Bright : c, TextAnchor.MiddleLeft);
                string who = past && all[i].Jockey == Who.Sunniva ? "SUNNIVA ROAKE" : all[i].JockeyName;
                string lost = next && (state.Step == Step.Appeal || state.Step == Step.Lost) ? "     SETTLED AGAINST YOU, FOR NOW" : "";
                Ui.Text(new Rect(x + 76f, y + 19f, 620f, 18f), all[i].Fighter + "     " + who + ", FOR " + all[i].For + (lost != "" ? lost : "     YOU: FOR " + all[i].Client), 13, Pal.Mid, TextAnchor.MiddleLeft);
            }

            Ui.Text(new Rect(right, 60f, 420f, 26f), "WITH YOU", 18, Pal.Mid, TextAnchor.MiddleLeft);
            float at = 88f;
            Stands(right, ref at, "BETTANY ROAKE", "trains you");
            Stands(right, ref at, "OSSIAN PELL", "keeps ARC-9 in one piece");
            Stands(right, ref at, "WREN ADEYEMI-STRAND", "carries the water, asks why");
            for (int i = 0; i < state.at && i < all.Length; i++) Stands(right, ref at, all[i].Jockey == Who.Sunniva ? "SUNNIVA ROAKE" : all[i].JockeyName, all[i].Role);

            DrawVoyage(x, wide);
            DrawItems(656f, 20, true);
        }

        static void Stands(float x, ref float y, string name, string role)
        {
            Ui.Text(new Rect(x, y, 440f, 18f), name, 15, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, y + 14f, 440f, 16f), role, 13, Pal.Mid, TextAnchor.MiddleLeft);
            y += 33f;
        }

        /// <summary>The whole crossing, as a line from the Sun to Tau Ceti: half of it done, and where the Flotilla turns round.</summary>
        void DrawVoyage(float x, float wide)
        {
            bool turned = state.Step == Step.Done;
            const float Y = 562f;
            float from = x + 150f, to = x + wide - 130f, gone = 0.5f;
            Ui.Text(new Rect(x, Y - 12f, 150f, 24f), "THE SUN", 14, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Fill(new Rect(from, Y - 1f, to - from, 2f), Pal.Dark);
            Ui.Fill(new Rect(from, Y - 2f, (to - from) * gone, 4f), Pal.Bright);
            float ship = from + (to - from) * gone;
            Ui.Fill(new Rect(ship - 3f, Y - 10f, 6f, 20f), Pal.Bright);
            const float s = 5f;
            Ui.Fill(new Rect(to - s, Y - s, s * 2f, s * 2f), Pal.Bright);
            Ui.Fill(new Rect(to - s * 3f, Y - 1f, s * 6f, 2f), Pal.Bright);
            Ui.Fill(new Rect(to - 1f, Y - s * 3f, 2f, s * 6f), Pal.Bright);
            Ui.Text(new Rect(to + 24f, Y - 12f, 110f, 24f), "TAU CETI", 14, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(ship - 90f, Y - 32f, 180f, 20f), turned ? "TURNED ROUND" : "TURNOVER", 13, Pal.Mid);
            var plain = System.Globalization.CultureInfo.InvariantCulture;
            string say = "THE TAU CETI EXPEDITION          YEAR " + Mathf.RoundToInt(Crossing * 0.5f) + " OF " + Mathf.RoundToInt(Crossing) + "          " +
                (TopSpeed * 100f).ToString("0.0", plain) + "% OF THE SPEED OF LIGHT          " +
                (turned ? "SLOWING DOWN, ALL TWELVE SHIPS" : DaysToTurnover + " DAYS TO TURNOVER");
            Ui.Text(new Rect(x, 584f, wide, 24f), say, 16, Pal.Mid);
            if (state.Step == Step.Appeal) Ui.Text(new Rect(x, 612f, wide, 26f), "THE CLERK HAS ENTERED YOUR APPEAL.", 18, Pal.Bright);
        }
    }
}
