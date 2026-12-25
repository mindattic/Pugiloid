using UnityEngine;

namespace ScrapFighter
{
    /// <summary>The page between title defences (RSB-T72): who's next, what they bring, and how long the run is.</summary>
    public sealed partial class Hud
    {
        static string Times(int n) => n == 1 ? "1 DEFENCE" : n + " DEFENCES";

        void DrawDefence(Game g)
        {
            float W = Ui.Width, x = W * 0.5f - 420f;
            RobotDef d = Defences.Challenger;
            if (d == null) return;
            Ui.Fill(new Rect(0, 0, W, Ui.Height), new Color(0, 0, 0, 0.7f));
            Ui.Text(new Rect(0, 40f, W, 60f), "TITLE DEFENCE " + (Defences.Run + 1), 52, Pal.Bright);
            Ui.Text(new Rect(0, 100f, W, 30f), "THIS RUN  " + Defences.Run + "          LONGEST  " + Defences.Best + (Defences.Record ? "  (NEW)" : ""), 22, Pal.Mid);
            Ui.Frame(new Rect(x, 150f, 840f, 400f), Pal.Mid);
            Ui.Text(new Rect(x + 30f, 166f, 780f, 26f), "THE CHALLENGER", 20, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x + 30f, 194f, 780f, 74f), d.Name, 62, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x + 30f, 270f, 780f, 28f), d.Tagline.ToUpperInvariant(), 18, Pal.Mid, TextAnchor.MiddleLeft);
            Stat(x + 30f, 312f, "DIFFICULTY", Defences.Hardness / 10f);
            Stat(x + 30f, 342f, "ARMOR", d.Hp / Designs.MostHp);
            Stat(x + 30f, 372f, "POWER", d.Damage / Designs.MostDamage);
            Stat(x + 30f, 402f, "SPEED", Designs.QuickestWindup / d.Windup);
            Moveset m = Movesets.Of(d);
            Ui.Text(new Rect(x + 30f, 446f, 780f, 28f), "SPECIAL  " + m.Special.Name, 22, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x + 30f, 476f, 780f, 26f), m.Special.Advice.ToUpperInvariant(), 17, Pal.Mid, TextAnchor.MiddleLeft);
            var go = new Rect(x, 580f, 840f, 56f);
            Ui.Text(go, "ENTER  FIGHT          ESC  TITLE", 26, Blink() ? Pal.Bright : Pal.Mid);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && go.Contains(e.mousePosition)) { e.Use(); g.DefenceClick(); }
        }
    }
}
