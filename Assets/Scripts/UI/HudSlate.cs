using UnityEngine;

namespace ScrapJockey
{
    /// <summary>The slate (RSB-T86): the page before a bout that pays, and how the bets are going during it.</summary>
    public sealed partial class Hud
    {
        void DrawSlate(Game g)
        {
            float W = Ui.Width, x = W * 0.5f - 460f, wide = 920f;
            Slate s = Slate.I;
            Ui.Fill(new Rect(0, 0, W, Ui.Height), new Color(0, 0, 0, 0.82f));
            Ui.Text(new Rect(0, 34f, W, 60f), "THE SLATE", 52, Pal.Bright);
            Ui.Text(new Rect(0, 96f, W, 28f), "BY THE SIDE DOOR OF THE WELL. THE CLERK DOESN'T SEE IT.", 18, Pal.Mid);
            Ui.Text(new Rect(x, 142f, wide, 30f), g.SlateFor, 24, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, 142f, wide, 30f), "SCRAP  " + Garage.Scrap, 20, Pal.Mid, TextAnchor.MiddleRight);
            Ui.Text(new Rect(x, 172f, wide, 26f), "THE PURSE     WIN " + s.IfWon + "     LOSE " + s.IfLost, 20, Pal.Mid, TextAnchor.MiddleLeft);
            Event e = Event.current;
            int hit = -1;
            for (int i = 0; i < s.Bets.Length; i++)
            {
                SideBet b = s.Bets[i];
                var r = new Rect(x, 214f + i * 96f, wide, 84f);
                bool on = i == s.Row;
                if (b.Taken) Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.7f));
                Ui.Frame(r, on ? Pal.Bright : b.Taken ? Pal.Mid : Pal.Dark, on ? 3f : 2f);
                Color c = on || b.Taken ? Pal.Bright : Pal.Mid;
                Ui.Text(new Rect(r.x + 24f, r.y + 10f, 560f, 36f), b.Name, 28, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x + 24f, r.y + 46f, 560f, 26f), b.Line, 18, Pal.Mid, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.xMax - 330f, r.y + 10f, 180f, 36f), "WINS " + b.Pays, 26, c, TextAnchor.MiddleRight);
                Ui.Text(new Rect(r.xMax - 330f, r.y + 46f, 180f, 26f), "COSTS " + b.Stake, 18, Pal.Mid, TextAnchor.MiddleRight);
                Ui.Text(new Rect(r.xMax - 130f, r.y, 110f, r.height), b.Taken ? "TAKEN" : "-", 22, c, TextAnchor.MiddleRight);
                if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) hit = i;
            }
            var go = new Rect(x, 214f + s.Bets.Length * 96f + 8f, wide, 60f);
            bool ring = s.Row >= s.Bets.Length;
            Ui.Frame(go, ring ? Pal.Bright : Pal.Dark, ring ? 3f : 2f);
            Ui.Text(go, "TO THE RING", 30, ring ? (Blink() ? Pal.Bright : Pal.Mid) : Pal.Mid);
            if (e.type == EventType.MouseDown && go.Contains(e.mousePosition)) hit = s.Bets.Length;
            Ui.Text(new Rect(0, 584f, W, 26f), "A LOST BET COMES OUT OF THE PURSE, NEVER OUT OF YOUR POCKET", 17, Pal.Mid);
            Ui.Text(new Rect(0, Ui.Height - 60f, W, 30f), "UP / DOWN  CHOOSE     LEFT / RIGHT  TAKE IT OR LEAVE IT     ENTER  TO THE RING", 18, Pal.Mid);
            if (hit < 0) return;
            e.Use();
            g.SlateClick(hit);
        }

        /// <summary>Under your battery: the bets you took, and how each is going.</summary>
        static void DrawBets()
        {
            if (Slate.I == null) return;
            float y = 108f;
            foreach (SideBet b in Slate.I.Bets)
            {
                if (!b.Taken) continue;
                Color c = b.State == BetState.Won ? Pal.Bright : b.State == BetState.Lost ? Pal.Dark : Pal.Mid;
                string how = b.State == BetState.Won ? "WON  +" + b.Pays : b.State == BetState.Lost ? "LOST" : b.Need > 1 ? b.Done + "/" + b.Need : "ON";
                Ui.Fill(new Rect(16f, y, 330f, 20f), new Color(0, 0, 0, 0.6f));
                Ui.Text(new Rect(24f, y, 240f, 20f), b.Name, 14, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(24f, y, 314f, 20f), how, 14, c, TextAnchor.MiddleRight);
                y += 22f;
            }
        }
    }
}
