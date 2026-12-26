using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>The flotilla's page in the story (RSB-T87): the hundred, with you climbing it, and the twelve ships.</summary>
    public sealed partial class StoryMode
    {
        const int BoardRows = 21;
        bool ships;
        int boardAt, boardTop;

        void OpenBoard()
        {
            Still(Page.Board);
            ships = false;
            int place = Flotilla.PlaceOf(state.at);
            boardAt = place > 0 ? place - 1 : 99;
            Reach();
        }

        int BoardCount => ships ? Flotilla.Data.ships.Length : Flotilla.Board(state.at).Count;

        void Reach()
        {
            boardAt = Mathf.Clamp(boardAt, 0, Mathf.Max(0, BoardCount - 1));
            if (boardAt < boardTop) boardTop = boardAt;
            if (boardAt >= boardTop + BoardRows) boardTop = boardAt - BoardRows + 1;
            boardTop = Mathf.Clamp(boardTop, 0, Mathf.Max(0, BoardCount - BoardRows));
        }

        void TickBoard(GameInput gi)
        {
            if (gi.Back || gi.Confirm && still > 0.35f) { AudioHub.I.Play(Sfx.Back); Season(); return; }
            if (gi.Left || gi.Right) { ships = !ships; boardAt = boardTop = 0; AudioHub.I.Play(Sfx.Select, 0.6f); }
            else if (gi.Up) { boardAt--; AudioHub.I.Play(Sfx.Select, 0.4f); }
            else if (gi.Down) { boardAt++; AudioHub.I.Play(Sfx.Select, 0.4f); }
            else if (gi.Skip) { boardAt += BoardRows - 1; if (boardAt >= BoardCount + BoardRows - 2) boardAt = 0; }
            Reach();
        }

        void DrawBoard()
        {
            float W = Ui.Width, x = Mathf.Max(24f, W * 0.5f - 600f), wide = Mathf.Min(1200f, W - 48f), px = x + wide * 0.6f, pw = wide * 0.4f;
            Ui.Fill(new Rect(0f, 0f, W, Ui.Height), new Color(0f, 0f, 0f, 0.86f));
            Ui.Text(new Rect(x, 6f, 800f, 44f), "THE TAU CETI EXPEDITION", 34, Pal.Bright, TextAnchor.MiddleLeft);
            for (int i = 0; i < 2; i++)
            {
                var r = new Rect(x + i * 214f, 54f, 208f, 28f);
                bool on = ships == (i == 1);
                if (on) Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.8f));
                Ui.Frame(r, on ? Pal.Bright : Pal.Dark);
                Ui.Text(r, i == 0 ? "THE HUNDRED" : "THE TWELVE SHIPS", 17, on ? Pal.Bright : Pal.Mid);
                if (!on && Clicked(r)) { Event.current.Use(); ships = !ships; boardAt = boardTop = 0; }
            }
            if (ships) DrawShips(x, wide * 0.57f, px, pw); else DrawHundred(x, wide * 0.57f, px, pw);
            Ui.Text(new Rect(x, 684f, wide, 26f), "UP / DOWN  LOOK     LEFT / RIGHT  JOCKEYS OR SHIPS     TAB  FURTHER DOWN     ENTER  BACK TO THE DOCKET", 15, Pal.Mid, TextAnchor.MiddleLeft);
        }

        bool BoardRow(int i, float x, float y, float w, float h, bool lit)
        {
            var r = new Rect(x - 8f, y, w + 8f, h);
            if (lit) Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.4f));
            if (i == boardAt) Ui.Frame(r, Pal.Bright);
            if (Clicked(r)) { Event.current.Use(); boardAt = i; }
            return i == boardAt;
        }

        void DrawHundred(float x, float w, float px, float pw)
        {
            List<FlotillaData.Jockey> all = Flotilla.Board(state.at);
            const float H = 27f;
            for (int i = boardTop; i < Mathf.Min(all.Count, boardTop + BoardRows); i++)
            {
                FlotillaData.Jockey j = all[i];
                bool you = j.name == "";
                float y = 96f + (i - boardTop) * H;
                bool on = BoardRow(i, x, y, w, H - 1f, you);
                Color c = on || you ? Pal.Bright : Pal.Mid;
                Ui.Text(new Rect(x, y, 44f, H), (i + 1).ToString(), 17, c, TextAnchor.MiddleRight);
                Ui.Text(new Rect(x + 60f, y, 200f, H), j.scrapper, 17, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x + 250f, y, 280f, H), JockeyName(j), 14, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x, y, w - 8f, H), j.won + "-" + (you ? state.appeals : j.lost), 15, c, TextAnchor.MiddleRight);
            }
            if (boardAt >= all.Count) return;
            FlotillaData.Jockey p = all[boardAt];
            float at = 96f;
            Ui.Text(new Rect(px, at, pw, 50f), p.scrapper, 40, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(px, at + 50f, pw, 26f), JockeyName(p) + (p.age > 0 && !Hidden(p) ? ", " + p.age : ""), 19, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(px, at + 78f, pw, 22f), Flotilla.ArcName(p.arc) + "     " + p.keeps + "     GEN " + (p.name == "" ? 3 : p.gen), 15, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(px, at + 102f, pw, 22f), "WON " + p.won + "     LOST " + (p.name == "" ? state.appeals : p.lost), 15, Pal.Mid, TextAnchor.MiddleLeft);
            Lines(px, at + 138f, pw, Hidden(p) ? "Drives for the Watch. Nobody at the Well has seen the face." : p.line);
        }

        // Who drives VESPER is for the ninth fight to say.
        bool Hidden(FlotillaData.Jockey j) => j.scrapper == "VESPER" && state.at < 9;
        string JockeyName(FlotillaData.Jockey j) => j.name == "" ? "NINE" : Hidden(j) ? "NAME WITHHELD" : j.name.ToUpperInvariant();

        static void Lines(float x, float y, float w, string text)
        {
            string line = "";
            int most = Mathf.FloorToInt(w / 9.4f);
            foreach (string word in (text ?? "").Split(' '))
            {
                if (line.Length + word.Length + 1 > most)
                {
                    Ui.Text(new Rect(x, y, w, 24f), line, 17, Pal.Mid, TextAnchor.MiddleLeft);
                    y += 24f;
                    line = "";
                }
                line += (line == "" ? "" : " ") + word;
            }
            Ui.Text(new Rect(x, y, w, 24f), line, 17, Pal.Mid, TextAnchor.MiddleLeft);
        }

        void DrawShips(float x, float w, float px, float pw)
        {
            FlotillaData.Ship[] all = Flotilla.Data.ships;
            const float H = 47f;
            for (int i = 0; i < all.Length; i++)
            {
                float y = 96f + i * H;
                bool on = BoardRow(i, x, y, w, H - 3f, all[i].arc == 9);
                Color c = on ? Pal.Bright : Pal.Mid;
                Ui.Text(new Rect(x, y, 120f, H - 3f), Flotilla.ArcName(all[i].arc), 16, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x + 122f, y + 2f, 420f, 24f), all[i].name.ToUpperInvariant(), 19, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x + 122f, y + 23f, 460f, 18f), all[i].known, 13, Pal.Mid, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x, y, w - 8f, H - 3f), all[i].people.ToString(), 17, c, TextAnchor.MiddleRight);
            }
            if (boardAt >= all.Length) return;
            FlotillaData.Ship s = all[boardAt];
            Ui.Text(new Rect(px, 96f, pw, 44f), s.name.ToUpperInvariant(), 28, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(px, 138f, pw, 22f), s.people + " ABOARD     " + s.crew + " OF THEM CREW", 15, Pal.Mid, TextAnchor.MiddleLeft);
            for (int i = 0; i < s.bridge.Length; i++)
            {
                float y = 176f + i * 42f;
                Ui.Text(new Rect(px, y, pw, 20f), s.bridge[i].name + ", " + s.bridge[i].age + ", GEN " + s.bridge[i].gen, 17, Pal.Bright, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(px, y + 18f, pw, 18f), s.bridge[i].post, 13, Pal.Mid, TextAnchor.MiddleLeft);
            }
            Lines(px, 176f + s.bridge.Length * 42f + 12f, pw, s.quarrel);
        }
    }
}
