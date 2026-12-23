using UnityEngine;

namespace ScrapFighter
{
    /// <summary>The readouts for somebody watching an online bout (RSB-T57): both robots the same, and nobody's own gauges.</summary>
    public sealed partial class Hud
    {
        static string leftName, rightName;

        /// <summary>Who's in each corner of an online bout; null goes back to the pilot's own robot and the fighter's name.</summary>
        public static void Names(string left, string right)
        {
            leftName = left?.ToUpperInvariant();
            rightName = right?.ToUpperInvariant();
        }

        void DrawRingside()
        {
            Match m = Match.I;
            Opponent a = OnlineMode.I.Robot(0), b = OnlineMode.I.Robot(1);
            if (a == null || b == null) return;
            float W = Ui.Width, half = W * 0.5f - 150f;
            Ui.Fill(new Rect(0, 0, W, 100f), new Color(0, 0, 0, 0.55f));
            Ui.Fill(new Rect(0, 100f, W, 2f), Pal.Dark);
            Ui.Text(new Rect(24f, 8f, half, 30f), leftName ?? "", 22, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(W - 24f - half, 8f, half, 30f), rightName ?? "", 22, Pal.Bright, TextAnchor.MiddleRight);
            Ui.Segments(new Rect(24f, 42f, half, 22f), a.Hp / a.MaxHp, 20, Pal.Bright, Pal.Dark);
            Ui.Segments(new Rect(W * 0.5f + 126f, 42f, half, 22f), b.Hp / b.MaxHp, 20, Pal.Bright, Pal.Dark, true);
            Battery(new Rect(24f, 69f, W * 0.25f, 10f), a.Charge, false);
            Battery(new Rect(W * 0.75f - 24f, 69f, W * 0.25f, 10f), b.Charge, true);
            Pips(24f, 82f, m.PlayerKnockdowns, false);
            Pips(W - 24f, 82f, m.OppKnockdowns, true);
            Ui.Text(new Rect(W * 0.5f - 100f, 4f, 200f, 24f), "ROUND " + m.Round, 18, Pal.Mid);
            Ui.Text(new Rect(W * 0.5f - 100f, 24f, 200f, 60f), Clock(m.TimeLeft), 50, m.TimeLeft < 10f && Blink(4f) ? Pal.Mid : Pal.Bright);
            if ((m.Phase == Match.Ph.OppDown || m.Phase == Match.Ph.PlayerDown) && m.Count > 0) Ui.Text(new Rect(0, 150f, W, 160f), m.Count.ToString(), 150, Pal.Bright);
        }
    }
}
