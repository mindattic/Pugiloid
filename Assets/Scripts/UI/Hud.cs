using System.Collections.Generic;
using UnityEngine;

namespace ServoBout
{
    /// <summary>
    /// Every screen's 2D layer (RSB-T2), in the same four reds as the ring: the title and its menu, the circuit ladder,
    /// the bout readouts (health, clock, rush meter, knockdown pips), the ten-count, results, pause, controls and the
    /// champion's ending; then the hit flash and the scanline overlay over everything.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        public const string PilotName = "ARC-9";

        static string bannerTitle = "", bannerSub = "";
        static float bannerUntil, bannerLength = 1f;
        static string callout = "";
        static float calloutAt = -10f;
        static readonly List<(string text, float at)> popups = new List<(string, float)>();

        Texture2D scanTex;
        int scanK;

        public static void Banner(string title, string sub, float seconds)
        {
            bannerTitle = title;
            bannerSub = sub;
            bannerLength = seconds;
            bannerUntil = Time.unscaledTime + seconds;
        }

        public static void Callout(string text)
        {
            callout = text;
            calloutAt = Time.unscaledTime;
        }

        public static void Popup(string text)
        {
            popups.Add((text, Time.unscaledTime));
            if (popups.Count > 4) popups.RemoveAt(0);
        }

        /// <summary>Drops any callout and popups still showing (e.g. from the title's demo bout).</summary>
        public static void ClearTransient()
        {
            callout = "";
            calloutAt = -10f;
            popups.Clear();
        }

        static bool Blink(float rate = 2.5f) => Mathf.Repeat(Time.unscaledTime * rate, 1f) < 0.6f;

        void OnGUI()
        {
            if (PixelView.I != null) PixelView.I.Draw();
            Ui.Begin();
            Game g = Game.I;
            if (g == null) return;

            switch (g.State)
            {
                case Game.Mode.Title: DrawTitle(g); break;
                case Game.Mode.Controls: DrawControls(); break;
                case Game.Mode.Ladder: DrawLadder(g); break;
                case Game.Mode.Bout:
                    DrawFight();
                    DrawOverlays();
                    if (Match.I.Phase == Match.Ph.Result) DrawResult(true);
                    if (g.Paused) DrawPause(g);
                    break;
                case Game.Mode.Retry:
                    DrawFight();
                    DrawResult(false);
                    DrawMenu(g, 520f, 34);
                    break;
                case Game.Mode.Champion: DrawChampion(g); break;
            }

            float flash = Juice.I != null ? Juice.I.FlashAlpha : 0f;
            if (flash > 0.01f) Ui.Fill(new Rect(0, 0, Ui.Width, Ui.Height), new Color(1f, 0f, 0f, flash * 0.35f));
            Ui.Reset();
            if (g.Scanlines) DrawScanlines();
        }

        // ---------------------------------------------------------------- title, menus

        void DrawTitle(Game g)
        {
            float W = Ui.Width;
            Ui.Fill(new Rect(0, 0, W, Ui.Height), new Color(0, 0, 0, 0.35f));
            Ui.Band(92f, 200f, 0.8f);
            Ui.Text(new Rect(0, 104f + 5f, W, 120f), "SERVOBOUT", 112, Pal.Dark);
            Ui.Text(new Rect(0, 104f, W, 120f), "SERVOBOUT", 112, Pal.Bright);
            Ui.Text(new Rect(0, 222f, W, 40f), "REMOTE ROBOT BOXING CIRCUIT", 28, Pal.Mid);
            DrawMenu(g, 350f, 34);
            Ui.Text(new Rect(0, Ui.Height - 74f, W, 30f), "RECORD  " + g.Wins + " W  -  " + g.Losses + " L", 20, Pal.Mid);
            Ui.Text(new Rect(0, Ui.Height - 44f, W, 30f), "M SOUND   C SCANLINES   V PIXELS   F FULLSCREEN", 18, Pal.Dark);
        }

        void DrawMenu(Game g, float top, int size)
        {
            float W = Ui.Width;
            float rowH = size + 16f;
            for (int i = 0; i < g.MenuItems.Length; i++)
            {
                bool sel = i == g.Menu;
                var r = new Rect(W * 0.5f - 260f, top + i * rowH, 520f, rowH);
                if (sel)
                {
                    Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.65f));
                    Ui.Frame(r, Pal.Bright);
                }
                Ui.Text(r, (sel ? "> " : "") + g.MenuItems[i] + (sel ? " <" : ""), size, sel ? Pal.Bright : Pal.Mid);
                Event e = Event.current;
                if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { g.Choose(i); e.Use(); }
            }
        }

        void DrawControls()
        {
            float W = Ui.Width;
            Ui.Fill(new Rect(0, 0, W, Ui.Height), new Color(0, 0, 0, 0.82f));
            Ui.Text(new Rect(0, 30f, W, 60f), "CONTROLS", 52, Pal.Bright);
            float x0 = W * 0.5f - 560f;
            string[,] rows =
            {
                { "", "LEFT FIST", "RIGHT FIST" },
                { "JAB (HIGH)", "W", "I  /  UP" },
                { "BODY BLOW (LOW)", "S", "K  /  DOWN" },
                { "GUARD HIGH (HOLD)", "A", "L  /  RIGHT" },
                { "GUARD LOW (HOLD)", "D", "J  /  LEFT" },
                { "PAD", "LB jab  LT body  L-stick guard", "RB jab  RT body  R-stick guard" },
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float y = 110f + i * 40f;
                Color c = i == 0 ? Pal.Bright : Pal.Mid;
                Ui.Text(new Rect(x0, y, 300f, 36f), rows[i, 0], 22, Pal.Bright, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x0 + 300f, y, 420f, 36f), rows[i, 1], 22, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x0 + 720f, y, 420f, 36f), rows[i, 2], 22, c, TextAnchor.MiddleLeft);
            }
            Ui.Text(new Rect(x0, 360f, 1120f, 34f), "DODGE  Q / E  (or U / O, d-pad)        DUCK  hold SPACE  (d-pad down, B)", 22, Pal.Mid, TextAnchor.MiddleLeft);

            string[] rules =
            {
                "Watch the wind-up. A fist pulled straight back is a JAB: guard high on that side, dodge or duck.",
                "A fist swung wide is a HOOK: guard high on that side, or duck. Dodging won't escape it.",
                "A fist dropped to the hip is an UPPERCUT: dodge, or guard high with both fists. Never duck it.",
                "A fist cocked low is a BODY BLOW: guard low on that side, or dodge.",
                "Hit the zone it isn't guarding. Hit it early in its wind-up for a COUNTER.",
                "Blocks and evasions fill RUSH. When it's full, your next punch is a ten-hit flurry.",
            };
            for (int i = 0; i < rules.Length; i++)
                Ui.Text(new Rect(x0, 420f + i * 34f, 1120f, 32f), rules[i], 19, i < 4 ? Pal.Mid : Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(0, Ui.Height - 50f, W, 30f), "ENTER / ESC  BACK", 20, Blink() ? Pal.Bright : Pal.Mid);
        }

        void DrawLadder(Game g)
        {
            float W = Ui.Width;
            Ui.Fill(new Rect(0, 0, W, Ui.Height), new Color(0, 0, 0, 0.7f));
            Ui.Text(new Rect(0, 24f, W, 60f), "THE CIRCUIT", 52, Pal.Bright);
            float x0 = W * 0.5f - 560f;
            for (int i = 0; i < Roster.All.Length; i++)
            {
                RobotDef d = Roster.All[i];
                bool beaten = i < g.Current;
                bool cur = i == g.Current;
                var r = new Rect(x0, 110f + i * 74f, 460f, 64f);
                if (cur) { Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.6f)); Ui.Frame(r, Blink() ? Pal.Bright : Pal.Mid); }
                else Ui.Frame(r, Pal.Dark);
                Color c = cur ? Pal.Bright : beaten ? Pal.Dark : Pal.Mid;
                Ui.Text(new Rect(r.x + 16f, r.y + 4f, 60f, 56f), (i + 1).ToString(), 36, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x + 70f, r.y + 4f, 300f, 34f), d.Name, 28, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x + 70f, r.y + 34f, 360f, 26f), d.Tagline, 16, cur ? Pal.Mid : Pal.Dark, TextAnchor.MiddleLeft);
                if (beaten) Ui.Text(new Rect(r.xMax - 110f, r.y, 100f, 64f), "WON", 26, Pal.Mid, TextAnchor.MiddleRight);
            }

            RobotDef def = Roster.All[Mathf.Clamp(g.Current, 0, Roster.All.Length - 1)];
            float px = x0 + 520f;
            Ui.Frame(new Rect(px, 110f, 600f, 440f), Pal.Mid);
            Ui.Text(new Rect(px + 24f, 126f, 560f, 30f), "BOUT " + (g.Current + 1) + " OF " + Roster.All.Length, 20, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(px + 24f, 156f, 560f, 70f), def.Name, 60, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(px + 24f, 222f, 560f, 30f), def.Tagline.ToUpperInvariant(), 20, Pal.Mid, TextAnchor.MiddleLeft);
            Stat(px + 24f, 280f, "ARMOR", def.Hp / 140f);
            Stat(px + 24f, 318f, "POWER", def.Damage / 14f);
            Stat(px + 24f, 356f, "SPEED", 0.42f / def.Windup);
            Stat(px + 24f, 394f, "CUNNING", (def.Feint + def.Slip + def.Counter) * 1.4f + (def.Smart ? 0.3f : 0f) + def.ComboMax * 0.12f);
            Ui.Text(new Rect(px + 24f, 444f, 560f, 60f), def.Tip, 17, Pal.Bright, TextAnchor.UpperLeft);
            float best = PlayerPrefs.GetFloat(Game.BestKey(g.Current), 0f);
            if (best > 0f) Ui.Text(new Rect(px + 24f, 510f, 560f, 26f), "BEST WIN  " + Clock(best), 18, Pal.Mid, TextAnchor.MiddleLeft);

            var go = new Rect(px, 580f, 600f, 56f);
            Ui.Text(go, "ENTER  FIGHT          ESC  TITLE", 26, Blink() ? Pal.Bright : Pal.Mid);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && (go.Contains(e.mousePosition) || new Rect(px, 110f, 600f, 440f).Contains(e.mousePosition)))
            {
                g.LadderClick();
                e.Use();
            }
        }

        static void Stat(float x, float y, string name, float v)
        {
            Ui.Text(new Rect(x, y, 160f, 30f), name, 20, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Segments(new Rect(x + 170f, y + 6f, 360f, 18f), Mathf.Clamp01(v), 12, Pal.Bright, Pal.Dark);
        }

        static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        // ---------------------------------------------------------------- the bout

        void DrawFight()
        {
            Match m = Match.I;
            if (m == null || m.Demo || m.Phase == Match.Ph.None) return;
            float W = Ui.Width;
            Opponent op = Opponent.I;
            PlayerRig pl = PlayerRig.I;

            Ui.Fill(new Rect(0, 0, W, 92f), new Color(0, 0, 0, 0.55f));
            Ui.Fill(new Rect(0, 92f, W, 2f), Pal.Dark);
            Ui.Text(new Rect(24f, 8f, 400f, 30f), Hud.PilotName, 24, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Segments(new Rect(24f, 42f, W * 0.5f - 150f, 22f), pl.Hp / pl.MaxHp, 20, Pal.Bright, Pal.Dark);
            Ui.Text(new Rect(W - 424f, 8f, 400f, 30f), op.Def != null ? op.Def.Name : "", 24, Pal.Bright, TextAnchor.MiddleRight);
            Ui.Segments(new Rect(W * 0.5f + 126f, 42f, W * 0.5f - 150f, 22f), op.MaxHp > 0 ? op.Hp / op.MaxHp : 0f, 20, Pal.Bright, Pal.Dark, true);
            Pips(24f, 70f, m.PlayerKnockdowns, false);
            Pips(W - 24f, 70f, m.OppKnockdowns, true);
            if (op.Def != null && op.Def.Special == Special.Plate)
                Ui.Text(new Rect(W - 524f, 64f, 400f, 24f), op.PlateOn ? "FACE PLATE  ON" : "FACE PLATE  CRACKED", 15, op.PlateOn ? Pal.Mid : Pal.Bright, TextAnchor.MiddleRight);

            Ui.Text(new Rect(W * 0.5f - 100f, 4f, 200f, 24f), m.Round > 0 ? "ROUND " + m.Round : "", 18, Pal.Mid);
            bool hurry = m.Phase == Match.Ph.Fight && m.TimeLeft < 10f;
            Ui.Text(new Rect(W * 0.5f - 100f, 24f, 200f, 60f), m.Round > 0 ? Clock(m.TimeLeft) : "-:--", 50, hurry && Blink(4f) ? Pal.Mid : Pal.Bright);

            // Rush meter.
            var rr = new Rect(W * 0.5f - 180f, Ui.Height - 46f, 360f, 18f);
            Ui.Fill(new Rect(rr.x - 8f, rr.y - 30f, rr.width + 16f, 56f), new Color(0, 0, 0, 0.5f));
            bool ready = pl.RushReady;
            Ui.Text(new Rect(rr.x, rr.y - 28f, rr.width, 26f), pl.Rushing ? "RUSH!" : ready ? "RUSH READY - PUNCH!" : "RUSH", 18,
                    ready && Blink(5f) ? Pal.Bright : Pal.Mid);
            Ui.Segments(rr, pl.Rush, 10, ready && !Blink(5f) ? Pal.Mid : Pal.Bright, Pal.Dark);

            // The count.
            if (m.Phase == Match.Ph.OppDown || m.Phase == Match.Ph.PlayerDown)
            {
                if (m.Count > 0)
                {
                    Ui.Text(new Rect(0, 180f + 8f, W, 200f), m.Count.ToString(), 190, Pal.Dark);
                    Ui.Text(new Rect(0, 180f, W, 200f), m.Count.ToString(), 190, Pal.Bright);
                }
                if (m.Phase == Match.Ph.PlayerDown)
                {
                    Ui.Band(420f, 120f, 0.75f);
                    Ui.Text(new Rect(0, 428f, W, 50f), "GET UP!", 44, Blink(4f) ? Pal.Bright : Pal.Mid);
                    Ui.Text(new Rect(0, 474f, W, 28f), "HAMMER THE PUNCH KEYS", 20, Pal.Mid);
                    Ui.Segments(new Rect(W * 0.5f - 200f, 508f, 400f, 18f), m.MashNeed > 0 ? m.Mash / m.MashNeed : 0f, 16, Pal.Bright, Pal.Dark);
                }
            }
        }

        static void Pips(float x, float y, int count, bool fromRight)
        {
            for (int i = 0; i < 3; i++)
            {
                float px = fromRight ? x - 16f - i * 22f : x + i * 22f;
                var r = new Rect(px, y, 16f, 12f);
                if (i < count) Ui.Fill(r, Pal.Bright); else Ui.Frame(r, Pal.Dark);
            }
        }

        void DrawOverlays()
        {
            float W = Ui.Width, now = Time.unscaledTime;
            if (now < bannerUntil)
            {
                float k = 1f - (bannerUntil - now) / bannerLength;
                float a = Mathf.Clamp01(Mathf.Min(k * 8f, (1f - k) * 6f));
                Ui.Band(240f, 150f, 0.7f * a);
                Ui.Text(new Rect(0, 252f, W, 90f), bannerTitle, 80, new Color(1f, 0f, 0f, a));
                if (!string.IsNullOrEmpty(bannerSub)) Ui.Text(new Rect(0, 338f, W, 40f), bannerSub.ToUpperInvariant(), 24, new Color(0.67f, 0f, 0f, a));
            }

            float ct = now - calloutAt;
            if (ct < 0.9f)
            {
                float s = ct < 0.1f ? Mathf.Lerp(1.6f, 1f, ct / 0.1f) : 1f;
                Color c = ct < 0.6f || Blink(10f) ? Pal.Bright : Pal.Mid;
                int size = Mathf.RoundToInt(86f * s);
                Ui.Text(new Rect(0, 270f - size * 0.1f, W, 120f), callout, size, c);
            }

            for (int i = popups.Count - 1; i >= 0; i--)
            {
                float age = now - popups[i].at;
                if (age > 0.75f) { popups.RemoveAt(i); continue; }
            }
            for (int i = 0; i < popups.Count; i++)
            {
                float age = now - popups[i].at;
                Ui.Text(new Rect(0, 420f + i * 30f - age * 30f, W, 30f), popups[i].text, 24, age < 0.45f ? Pal.Bright : Pal.Mid);
            }
        }

        void DrawResult(bool prompt)
        {
            Match m = Match.I;
            if (m == null || m.Demo) return;
            float W = Ui.Width;
            PlayerRig pl = PlayerRig.I;
            Ui.Band(170f, 320f, 0.8f);
            Ui.Text(new Rect(0, 186f, W, 100f), m.ResultTitle, 90, Pal.Bright);
            Ui.Text(new Rect(0, 284f, W, 50f), m.Won ? "YOU WIN" : "YOU LOSE", 44, Blink(3f) ? Pal.Bright : Pal.Mid);
            Ui.Text(new Rect(0, 336f, W, 30f), m.ResultSub.ToUpperInvariant(), 22, Pal.Mid);
            string stats = "LANDED " + pl.Landed + "/" + pl.Thrown + "    BLOCKS " + pl.Blocks + "    EVADES " + pl.Evades + "    TIME " + Clock(m.FightSeconds);
            Ui.Text(new Rect(0, 380f, W, 30f), stats, 20, Pal.Mid);
            if (prompt && m.PhaseTime > 1.6f) Ui.Text(new Rect(0, 430f, W, 30f), "ENTER  CONTINUE", 20, Blink() ? Pal.Bright : Pal.Dark);
        }

        void DrawPause(Game g)
        {
            float W = Ui.Width;
            Ui.Fill(new Rect(0, 0, W, Ui.Height), new Color(0, 0, 0, 0.6f));
            Ui.Text(new Rect(0, 220f, W, 90f), "PAUSED", 80, Pal.Bright);
            DrawMenu(g, 340f, 32);
        }

        void DrawChampion(Game g)
        {
            float W = Ui.Width;
            Ui.Fill(new Rect(0, 0, W, Ui.Height), new Color(0, 0, 0, 0.55f));
            Ui.Band(150f, 330f, 0.8f);
            Ui.Text(new Rect(0, 168f, W, 60f), "THE BELT GOES TO", 30, Pal.Mid);
            Ui.Text(new Rect(0, 222f, W, 120f), Hud.PilotName, 120, Blink(2f) ? Pal.Bright : Pal.Mid);
            Ui.Text(new Rect(0, 344f, W, 50f), "CIRCUIT CHAMPION", 44, Pal.Bright);
            Ui.Text(new Rect(0, 404f, W, 30f), "CAREER RECORD  " + g.Wins + " W  -  " + g.Losses + " L", 22, Pal.Mid);
            if (g.ModeTime > 2f) Ui.Text(new Rect(0, 540f, W, 30f), "ENTER  TITLE", 22, Blink() ? Pal.Bright : Pal.Dark);
        }

        // ---------------------------------------------------------------- scanlines

        void DrawScanlines()
        {
            if (Event.current.type != EventType.Repaint) return;
            int k = Mathf.Max(2, Mathf.RoundToInt(Screen.height / 260f));
            if (scanTex == null || scanK != k)
            {
                scanK = k;
                if (scanTex != null) Destroy(scanTex);
                scanTex = new Texture2D(1, k, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                for (int y = 0; y < k; y++) scanTex.SetPixel(0, y, new Color(0, 0, 0, y == 0 ? 0.42f : 0f));
                scanTex.Apply();
            }
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, Screen.width, Screen.height), scanTex, new Rect(0, 0, 1, Screen.height / (float)k));
        }
    }
}
