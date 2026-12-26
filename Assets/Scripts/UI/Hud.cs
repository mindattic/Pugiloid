using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// Every screen's 2D layer (RSB-T2), in the same four reds as the ring: the title and its menu, the circuit ladder,
    /// the bout readouts (health, clock, rush meter, knockdown pips), the ten-count, results, pause, controls and the
    /// champion's ending; then the hit flash and the scanline overlay over everything.
    /// </summary>
    public sealed partial class Hud : MonoBehaviour
    {
        /// <summary>The pilot's robot, whatever it has been called in the workshop (RSB-T35).</summary>
        public static string PilotName => Garage.Name;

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
            // The sliders are over everything, so they get the mouse first (RSB-T97).
            if (CreditsPage.IsOpen && Event.current.type != EventType.Repaint) { CreditsPage.Draw(); Ui.Reset(); return; }
            if (BindsPage.IsOpen && Event.current.type != EventType.Repaint) { BindsPage.Draw(); Ui.Reset(); return; }
            if (SoundPage.IsOpen && Event.current.type != EventType.Repaint) { SoundPage.Draw(); Ui.Reset(); return; }

            switch (g.State)
            {
                case Game.Mode.Title: DrawTitle(g); break;
                case Game.Mode.Controls: DrawControls(); break;
                case Game.Mode.Ladder: DrawLadder(g); break;
                case Game.Mode.Slate: DrawSlate(g); break;
                case Game.Mode.Story: StoryMode.I.Draw(); break;
                case Game.Mode.Online:
                    if (OnlineMode.I.Boxing)
                    {
                        if (OnlineMode.I.InRing) DrawFight();
                        else DrawRingside();
                        DrawOverlays();
                    }
                    OnlineMode.I.Draw();
                    break;
                case Game.Mode.Bout:
                    if (StoryMode.I.InCorner) StoryMode.I.DrawCorner();     // between rounds of a story bout (RSB-T49)
                    else
                    {
                        DrawFight();
                        DrawOverlays();
                    }
                    if (Match.I.Phase == Match.Ph.Result) DrawResult(true);
                    if (g.Paused) DrawPause(g);
                    break;
                case Game.Mode.Retry:
                    DrawFight();
                    DrawResult(false);
                    if (g.Defending)
                    {
                        Ui.Band(112f, 50f, 0.8f);
                        Ui.Text(new Rect(0, 120f, Ui.Width, 34f), "THE BELT IS GONE.  " + Times(Defences.Run) + (Defences.Record ? ", YOUR LONGEST RUN" : "          LONGEST " + Defences.Best), 24, Pal.Bright);
                    }
                    DrawMenu(g, 520f, 34);
                    break;
                case Game.Mode.Champion: DrawChampion(g); break;
                case Game.Mode.Defence: DrawDefence(g); break;
                case Game.Mode.Workshop: WorkshopScreen.I.Draw(); break;
                case Game.Mode.Gym:
                    DrawGym();
                    DrawOverlays();
                    if (g.Paused) DrawPause(g);
                    break;
            }

            if (CreditsPage.IsOpen) CreditsPage.Draw();
            if (BindsPage.IsOpen) BindsPage.Draw();
            if (SoundPage.IsOpen) SoundPage.Draw();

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
            Ui.Text(new Rect(0, 104f + 5f, W, 120f), "SCRAP JOCKEY", 112, Pal.Dark);
            Ui.Text(new Rect(0, 104f, W, 120f), "SCRAP JOCKEY", 112, Pal.Bright);
            Ui.Text(new Rect(0, 222f, W, 40f), "BUILT FROM SCRAP.  NOBODY BLEEDS.", 28, Pal.Mid);
            int n = g.MenuItems.Length;      // room for one more line than there is now
            Ui.Fill(new Rect(W * 0.5f - 300f, 292f, 600f, Ui.Height - 292f), new Color(0, 0, 0, 0.72f));   // or the robot behind shines through the words
            DrawMenu(g, n > 8 ? 272f : 312f, n > 10 ? 18 : n > 9 ? 20 : n > 8 ? 22 : n > 7 ? 24 : 28, n > 10 ? 12f : 16f);
            Ui.Text(new Rect(0, Ui.Height - 74f, W, 30f), "RECORD  " + g.Wins + " W  -  " + g.Losses + " L", 20, Pal.Mid);
            Ui.Text(new Rect(0, Ui.Height - 44f, W, 30f), "M SOUND   C SCANLINES   V PIXELS   F FULLSCREEN", 18, Pal.Mid);
        }

        void DrawMenu(Game g, float top, int size, float gap = 16f)
        {
            float W = Ui.Width;
            float rowH = size + gap;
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
            Ui.Text(new Rect(0, 22f, W, 56f), "CONTROLS", 48, Pal.Bright);
            float x0 = W * 0.5f - 600f;
            string K(Act a) => Binds.KeyName(a);
            string P(Act a) => Binds.PadName(a);
            string dodge = "HOLD " + P(Act.Dodge) + ",  ", keys = K(Act.Dodge) + " + ";
            string[,] rows =
            {
                { "LEFT / RIGHT HAND", "KEYBOARD", "PAD: BUTTONS", "PAD: STICKS, ONE A HAND" },
                { "JAB  /  CROSS", K(Act.Jab) + "  /  " + K(Act.Cross), P(Act.Jab) + "  /  " + P(Act.Cross), "FLICK UP" },
                { "HOOK", K(Act.LeftHook) + "  /  " + K(Act.RightHook), P(Act.LeftHook) + "  /  " + P(Act.RightHook), "FLICK OUTWARD" },
                { "UPPERCUT TO BODY", K(Act.LeftUpper) + "  /  " + K(Act.RightUpper), P(Act.LeftUpper) + "  /  " + P(Act.RightUpper), "FLICK DOWN" },
                { "HOLD THE PHONE", K(Act.LeftPhone) + "  /  " + K(Act.RightPhone), P(Act.LeftPhone) + "  /  " + P(Act.RightPhone), "FLICK INWARD: QUICK BLOCK" },
                { "BLOCK (HOLD)", K(Act.Block) + " + THOSE KEYS", P(Act.BlockLeft) + "  /  " + P(Act.BlockRight) + ",  STICK FOR HEIGHT", "HOLD " + P(Act.Block) + ",  PUSH EITHER" },
                { "DODGE  /  ROLL", keys + K(Act.LeftHook) + " / " + K(Act.LeftPhone), "", dodge + "FLICK LEFT / RIGHT" },
                { "DUCK", keys + K(Act.LeftUpper), "", dodge + "HOLD DOWN" },
                { "STEP BACK", keys + K(Act.Jab), "", dodge + "FLICK UP" },
                { "WEIGHT", K(Act.LeadFoot) + "  /  " + K(Act.RearFoot), "", "" },
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float y = 86f + i * 28f;
                Ui.Text(new Rect(x0, y, 230f, 28f), rows[i, 0], 18, Pal.Bright, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x0 + 230f, y, 260f, 28f), rows[i, 1], 18, i == 0 ? Pal.Bright : Pal.Mid, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x0 + 490f, y, 350f, 28f), rows[i, 2], 18, i == 0 ? Pal.Bright : Pal.Mid, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x0 + 850f, y, 350f, 28f), rows[i, 3], 18, i == 0 ? Pal.Bright : Pal.Mid, TextAnchor.MiddleLeft);
            }

            string[] rules =
            {
                "BALANCE. A right-hand punch turns your feet left, a left-hand punch turns them right. Balance is the average.",
                "Cycle your hands and it stays centred. Throw one side again and again and it goes: weak punches, open chin.",
                "COMBOS. Every punch landed in a row adds power, and the bonus is worth as much as your balance.",
                "ONE-TWO-THREE-TWO  jab, cross, left hook, cross          DOUBLE JAB, CROSS  jab, jab, cross",
                "FOUR CORNERS  left hook, right hook, left uppercut, right          DIG AND HOOK  uppercut, other-hand hook",
                "WINDING. Each punch winds the other hand, and the wound hand glows. A lean or a roll winds that side too.",
                "FEET. They look after themselves: in, out and round. Only a dodge or a step back is yours.",
                "THEIR TELLS. Pulled straight back JAB, swung wide HOOK (duck or roll), dropped to the hip UPPERCUT (lean, or",
                "block with both), cocked low BODY BLOW (block low or lean). Hit early in a wind-up to COUNTER.",
            };
            for (int i = 0; i < rules.Length; i++)
                Ui.Text(new Rect(x0, 374f + i * 31f, 1200f, 28f), rules[i], 17, i < 5 ? Pal.Bright : Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(0, Ui.Height - 46f, W, 30f), "LEFT / RIGHT  " + Prompts.Item + "     ENTER  CHANGE THE CONTROLS     ESC  BACK     BEST WITH A CONTROLLER", 18, Blink() ? Pal.Bright : Pal.Mid);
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
                bool beaten = g.WonOnLadder(i);
                bool cur = i == g.Current;
                var r = new Rect(x0, 100f + i * 57f, 460f, 50f);      // ten of them (RSB-T38)
                if (cur) { Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.6f)); Ui.Frame(r, Blink() ? Pal.Bright : Pal.Mid); }
                else Ui.Frame(r, Pal.Dark);
                Color c = cur ? Pal.Bright : beaten ? Pal.Dark : Pal.Mid;
                Ui.Text(new Rect(r.x + 16f, r.y + 2f, 60f, 46f), (i + 1).ToString(), 30, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x + 70f, r.y + 1f, 300f, 28f), d.Name, 24, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(r.x + 70f, r.y + 26f, 360f, 22f), d.Tagline, 15, cur ? Pal.Mid : Pal.Dark, TextAnchor.MiddleLeft);
                if (beaten) Ui.Text(new Rect(r.xMax - 110f, r.y, 100f, 50f), "WON", 22, Pal.Mid, TextAnchor.MiddleRight);
            }

            RobotDef def = Roster.All[Mathf.Clamp(g.Current, 0, Roster.All.Length - 1)];
            float px = x0 + 520f;
            Ui.Frame(new Rect(px, 110f, 600f, 440f), Pal.Mid);
            Ui.Text(new Rect(px + 24f, 126f, 560f, 30f), "BOUT " + (g.Current + 1) + " OF " + Roster.All.Length, 20, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(px + 24f, 156f, 560f, 70f), def.Name, 60, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(px + 24f, 222f, 560f, 30f), def.Tagline.ToUpperInvariant(), 20, Pal.Mid, TextAnchor.MiddleLeft);
            Stat(px + 24f, 264f, "ARMOR", def.Hp / 140f);
            Stat(px + 24f, 294f, "POWER", def.Damage / 14f);
            Stat(px + 24f, 324f, "SPEED", 0.42f / def.Windup);
            Moveset moves = Movesets.Of(def);
            Stat(px + 24f, 354f, "CUNNING", (def.Feint + def.Slip + def.Counter + def.Baits + def.Breaks + moves.Punish * 0.5f) * 1.2f + (def.Smart ? 0.3f : 0f) + moves.Longest * 0.08f);
            Ui.Text(new Rect(px + 24f, 390f, 560f, 24f), moves.Summary.ToUpperInvariant(), 17, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(px + 24f, 414f, 560f, 26f), "SPECIAL  " + moves.Special.Name, 20, Pal.Bright, TextAnchor.MiddleLeft);
            // Its habit is for the player to find; once it's beaten, it's written down.
            if (Career.Beat(g.Current)) Ui.Text(new Rect(px + 24f, 440f, 560f, 24f), "QUIRK  " + moves.Quirk.Name, 17, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(px + 24f, 468f, 560f, 48f), def.Tip.Replace(". ", ".\n"), 17, Pal.Bright, TextAnchor.UpperLeft);
            float best = PlayerPrefs.GetFloat(Game.BestKey(g.Current), 0f);
            if (best > 0f) Ui.Text(new Rect(px + 24f, 520f, 560f, 24f), "BEST WIN  " + Clock(best), 18, Pal.Mid, TextAnchor.MiddleLeft);

            var go = new Rect(px, 580f, 600f, 56f);
            Ui.Text(go, "ENTER  FIGHT          ESC  TITLE", 26, Blink() ? Pal.Bright : Pal.Mid);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && (go.Contains(e.mousePosition) || new Rect(px, 110f, 600f, 440f).Contains(e.mousePosition)))
            {
                g.LadderClick();
                e.Use();
            }
            var shop = new Rect(px, 640f, 600f, 34f);
            Ui.Text(shop, Binds.Either(Act.Skip) + "  WORKSHOP" + (Garage.HasNews ? "  (NEW PARTS)" : ""), 20, Garage.HasNews ? Pal.Bright : Pal.Mid);
            if (e.type == EventType.MouseDown && shop.Contains(e.mousePosition)) { e.Use(); g.LadderWorkshop(); }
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

            Ui.Fill(new Rect(0, 0, W, 100f), new Color(0, 0, 0, 0.55f));
            Ui.Fill(new Rect(0, 100f, W, 2f), Pal.Dark);
            Ui.Text(new Rect(24f, 8f, 400f, 30f), leftName ?? Hud.PilotName, leftName != null && leftName.Length > 26 ? 18 : 24, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Segments(new Rect(24f, 42f, W * 0.5f - 150f, 22f), pl.Hp / pl.MaxHp, 20, Pal.Bright, Pal.Dark);
            Ui.Text(new Rect(W - 424f, 8f, 400f, 30f), rightName ?? (op.Def != null ? op.Def.Name : ""), rightName != null && rightName.Length > 26 ? 18 : 24, Pal.Bright, TextAnchor.MiddleRight);
            Ui.Segments(new Rect(W * 0.5f + 126f, 42f, W * 0.5f - 150f, 22f), op.MaxHp > 0 ? op.Hp / op.MaxHp : 0f, 20, Pal.Bright, Pal.Dark, true);
            Battery(new Rect(24f, 69f, W * 0.25f, 10f), pl.Charge, false);
            Battery(new Rect(W * 0.75f - 24f, 69f, W * 0.25f, 10f), op.Charge, true);
            Pips(24f, 82f, m.PlayerKnockdowns, false);
            Pips(W - 24f, 82f, m.OppKnockdowns, true);
            if (op.Def != null && op.Plated && !op.Driven)
                Ui.Text(new Rect(W * 0.5f + 126f, 10f, 260f, 24f), op.PlateOn ? "FACE PLATE  ON" : "FACE PLATE  CRACKED", 15, op.PlateOn ? Pal.Mid : Pal.Bright, TextAnchor.MiddleLeft);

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
            DrawStance(pl);
            DrawCombo(pl);
            if (!m.Driven) DrawBets();
            Ringside.I.Draw();
            DrawOpening();
            DrawSpecial(op);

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

        /// <summary>What's left in a fighter's battery (RSB-T39), under its armour. It blinks when there's no punch left in it.</summary>
        static void Battery(Rect r, Charge c, bool right)
        {
            Ui.Segments(r, c.Fraction, 25, c.Low && Blink(5f) ? Pal.Dark : Pal.Mid, Pal.Dark, right);
            if (c.Low) Ui.Text(new Rect(right ? r.x - 170f : r.xMax + 10f, r.y - 8f, 160f, 24f), "LOW CHARGE", 15, Pal.Bright, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
        }

        /// <summary>
        /// Bottom left: the feet as they turn, the average of their turns (balance is keeping it in the lit middle), which
        /// hand is wound, and the range.
        /// </summary>
        static void DrawStance(PlayerRig pl)
        {
            float x = 24f, y = Ui.Height - 142f, gx = x + 104f, w = 230f;
            Ui.Fill(new Rect(x - 8f, y - 6f, 350f, 134f), new Color(0, 0, 0, 0.88f));
            Ui.Frame(new Rect(x - 8f, y - 6f, 350f, 134f), Pal.Dark);
            Feet feet = pl.Feet;
            Color foot = pl.OffBalance ? (Blink(6f) ? Pal.Bright : Pal.Dark) : feet.Planted ? Pal.Bright : Pal.Mid;
            // An orthodox stance: the lead (left) foot ahead, the rear one behind and to the right.
            Ui.Foot(new Vector2(x + 24f, y + 42f), 12f + feet.Yaw(0) * 48f, foot);
            Ui.Foot(new Vector2(x + 62f, y + 82f), 28f + feet.Yaw(1) * 48f, foot);

            string state = pl.OffBalance ? "OFF BALANCE" : "BALANCE";
            Ui.Text(new Rect(gx, y, w, 22f), state, 16, pl.OffBalance && Blink(6f) ? Pal.Bright : Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(gx, y, w, 22f), Mathf.RoundToInt(pl.Balance * 100f) + "%", 18, pl.Balance >= Feet.GoodBalance ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
            var turn = new Rect(gx, y + 28f, w, 12f);
            Gauge(turn, Mathf.Clamp(feet.Average / 0.75f, -1f, 1f), "LEFT", "RIGHT", false, false, 0.4f * feet.Forgiveness);
            Gauge(new Rect(gx, y + 66f, w, 12f), pl.Coil, "LEAD WOUND", "REAR WOUND", pl.Loaded(0), pl.Loaded(1));
            string range = pl.RangeName;
            Ui.Text(new Rect(gx, y + 102f, w, 22f), "RANGE  " + range, 16, range == "MID" ? Pal.Mid : Pal.Bright, TextAnchor.MiddleLeft);
        }

        /// <summary>Bottom right: the punches landed in a row and what they add at this balance.</summary>
        static void DrawCombo(PlayerRig pl)
        {
            // The score so far, over the count: what the combinations have made the purse worth (RSB-T129).
            if (pl.Pay.Count > 0)
            {
                Ui.Fill(new Rect(Ui.Width - 192f, Ui.Height - 160f, 176f, 32f), new Color(0, 0, 0, 0.88f));
                Ui.Text(new Rect(Ui.Width - 324f, Ui.Height - 158f, 300f, 28f), "PURSE " + pl.Pay.Label, 22, Pal.Bright, TextAnchor.MiddleRight);
            }
            if (pl.Combo < 2) return;
            float w = 260f, x = Ui.Width - 24f - w, y = Ui.Height - 116f;
            Ui.Fill(new Rect(x - 8f, y - 6f, w + 16f, 104f), new Color(0, 0, 0, 0.88f));
            Ui.Frame(new Rect(x - 8f, y - 6f, w + 16f, 104f), Pal.Dark);
            Ui.Text(new Rect(x, y, w, 56f), pl.Combo + " HITS", 48, Pal.Bright, TextAnchor.MiddleRight);
            Ui.Text(new Rect(x, y + 60f, w, 28f), "POWER +" + Mathf.RoundToInt(pl.ComboBonus * 100f) + "%", 22,
                    pl.Balance >= Feet.GoodBalance ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
        }

        /// <summary>
        /// The special it's winding up, called by name under the clock, with the time left in it (RSB-T37). The answer is
        /// spelled out on the early fighters, and on the others once it has caught you.
        /// </summary>
        static void DrawSpecial(Opponent op)
        {
            SpecialMove s = op.Special;
            if (s == null || op.State != Opponent.St.Windup) return;
            float W = Ui.Width, bar = 420f * op.SpecialLeft;
            bool told = s.Teach || op.SpecialCaught > 0;
            // Tight under the clock and see-through: raised fists come up behind it.
            Ui.Fill(new Rect(W * 0.5f - 270f, 103f, 540f, told ? 74f : 48f), new Color(0, 0, 0, 0.45f));
            Ui.Text(new Rect(0, 102f, W, 38f), s.Name, 34, Blink(8f) ? Pal.Bright : Pal.Mid);
            if (told) Ui.Text(new Rect(0, 139f, W, 26f), s.Hint, 21, Pal.Bright);
            Ui.Fill(new Rect(W * 0.5f - bar * 0.5f, told ? 168f : 142f, bar, 6f), Pal.Bright);
        }

        /// <summary>
        /// Brackets on the gap the robot has left, closing in as it runs out, with the punch that fits beside them (RSB-T27). The
        /// all-in gap, when there is one, is a diamond, with its label on the other side (RSB-T67).
        /// </summary>
        static void DrawOpening()
        {
            Opponent op = Opponent.I;
            Spot s = op.OpenSpot, all = op.AllInSpot;
            PromptLevel say = op.Prompt;
            if (s == Spot.None) return;
            if (say == PromptLevel.Pose)
            {
                // It's in how it stands (RSB-T68); an all-in only glints.
                if (all != Spot.None && OnScreen(op.PosOf(all), out Vector2 glint)) Diamond(glint, Blink(9f) ? 5f : 2f, Pal.Bright);
                return;
            }
            bool keys = say == PromptLevel.Keys;
            if (op.Baiting)
            {
                // Bait (RSB-T69): the marks shiver and don't close.
                if (OnScreen(op.PosOf(s), out Vector2 b)) { Brackets(b, 84f, Blink(12f) ? Pal.Mid : Pal.Dark); if (keys) GapLabel(b, false, "WAIT", ""); }
                return;
            }
            // The label goes to the side the hand comes from, or out of the way of the other one.
            bool onLeft = s == Spot.HeadLeft || s == Spot.BodyLeft;
            if (all != Spot.None)
            {
                bool allLeft = all == Spot.HeadLeft || all == Spot.BodyLeft || all == Spot.Face && !onLeft;
                onLeft = !allLeft;
                if (OnScreen(op.PosOf(all), out Vector2 at))
                {
                    Diamond(at, 15f + 26f * op.AllInLeft, op.AllInLeft > 0.3f || Blink(12f) ? Pal.Bright : Pal.Dark);
                    GapLabel(at, allLeft, keys ? OpeningKeys.Of(all) : "", "ALL IN");
                }
            }
            // Past the arm it threw there are two ways in (RSB-T105).
            Spot other = op.BesideSpot;
            if (other != Spot.None && OnScreen(op.PosOf(other), out Vector2 q))
            {
                Brackets(q, 26f + 34f * op.OpenLeft, op.OpenLeft > 0.3f || Blink(12f) ? Pal.Bright : Pal.Dark);
                if (keys) GapLabel(q, other == Spot.BodyLeft, OpeningKeys.Of(other), "OR " + Openings.NameOf(other));
            }
            if (!OnScreen(op.PosOf(s), out Vector2 p)) return;
            Brackets(p, 30f + 46f * op.OpenLeft, op.OpenLeft > 0.3f || Blink(12f) ? Pal.Bright : Pal.Dark);
            if (keys) GapLabel(p, onLeft, op.OnlyHand >= 0 ? GameInput.I.PunchLabel(op.OnlyHand, PunchType.Straight) : OpeningKeys.Of(s), Openings.NameOf(s) + "  " + (op.Chain + 1) + "/" + op.ChainMax);
        }

        static bool OnScreen(Vector3 world, out Vector2 at)
        {
            Vector3 v = PlayerRig.I.Cam.WorldToViewportPoint(world);
            at = new Vector2(v.x * Ui.Width, (1f - v.y) * Ui.Height);
            return v.z > 0f;
        }

        static void GapLabel(Vector2 p, bool onLeft, string keys, string under)
        {
            const float lw = 230f;
            var at = new Rect(onLeft ? p.x - 88f - lw : p.x + 88f, p.y - 26f, lw, 54f);
            TextAnchor to = onLeft ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            Ui.Text(new Rect(at.x, at.y, lw, 32f), keys, 28, Pal.Bright, to);
            Ui.Text(new Rect(at.x, at.y + 30f, lw, 22f), under, 20, Pal.Bright, to);
        }

        static void Brackets(Vector2 p, float r, Color c)
        {
            const float arm = 16f, w = 4f;
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f, cx = p.x + sx * r, cy = p.y + sy * r;
                for (int shade = 1; shade >= 0; shade--)
                {
                    float g = shade * 2f;   // a black edge, so it reads over bright armour
                    Color k = shade == 1 ? Color.black : c;
                    Ui.Fill(new Rect(Mathf.Min(cx, cx - sx * arm) - g, cy - w * 0.5f - g, arm + g * 2f, w + g * 2f), k);
                    Ui.Fill(new Rect(cx - w * 0.5f - g, Mathf.Min(cy, cy - sy * arm) - g, w + g * 2f, arm + g * 2f), k);
                }
            }
        }

        static void Diamond(Vector2 p, float r, Color c)
        {
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(p, Quaternion.Euler(0f, 0f, 45f), Vector3.one);
            Ui.Frame(new Rect(-r - 2f, -r - 2f, r * 2f + 4f, r * 2f + 4f), Color.black, 9f);
            Ui.Frame(new Rect(-r, -r, r * 2f, r * 2f), c, 5f);
            GUI.matrix = old;
        }

        /// <summary>The gym: the lesson across the top, the pilot's readouts below.</summary>
        void DrawGym()
        {
            Gym gym = Gym.I;
            float W = Ui.Width;
            Ui.Fill(new Rect(0, 0, W, 150f), new Color(0, 0, 0, 0.7f));
            Ui.Fill(new Rect(0, 150f, W, 2f), Pal.Dark);
            Ui.Text(new Rect(24f, 8f, 400f, 26f), gym.Header, 18, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(W - 524f, 8f, 500f, 26f), Binds.Either(Act.Skip) + "  SKIP     ESC / START  PAUSE", 16, Pal.Mid, TextAnchor.MiddleRight);
            Ui.Text(new Rect(0, 26f, W, 44f), gym.Title, 36, gym.Passed && Blink(5f) ? Pal.Mid : Pal.Bright);
            Ui.Text(new Rect(0, 68f, W, 26f), gym.Body, 18, Pal.Mid);
            Ui.Text(new Rect(0, 92f, W, 28f), gym.Keys, 20, Pal.Bright);
            if (gym.Goal > 0)
                Ui.Segments(new Rect(W * 0.5f - 150f, 126f, 300f, 14f), gym.Progress / (float)gym.Goal, gym.Goal, Pal.Bright, Pal.Dark);
            DrawStance(PlayerRig.I);
            DrawCombo(PlayerRig.I);
            DrawOpening();
        }

        /// <summary>A centred track from -1 to +1 with a marker; an end lights when that side is wound.</summary>
        static void Gauge(Rect r, float v, string left, string right, bool leftLit, bool rightLit, float middle = 0f)
        {
            Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.5f));
            if (middle > 0f) Ui.Fill(new Rect(r.center.x - r.width * middle * 0.5f, r.y, r.width * middle, r.height), Pal.Mid);
            Ui.Fill(new Rect(r.center.x - 1f, r.y - 2f, 2f, r.height + 4f), Pal.Dark);
            if (leftLit) Ui.Fill(new Rect(r.x, r.y, r.width * 0.22f, r.height), Pal.Mid);
            if (rightLit) Ui.Fill(new Rect(r.xMax - r.width * 0.22f, r.y, r.width * 0.22f, r.height), Pal.Mid);
            float mx = r.x + (Mathf.Clamp(v, -1f, 1f) * 0.5f + 0.5f) * r.width;
            Ui.Fill(new Rect(mx - 5f, r.y - 3f, 10f, r.height + 6f), Pal.Bright);
            Ui.Text(new Rect(r.x, r.yMax + 1f, r.width, 16f), left, 14, leftLit ? Pal.Bright : Pal.Mid, TextAnchor.UpperLeft);
            Ui.Text(new Rect(r.x, r.yMax + 1f, r.width, 16f), right, 14, rightLit ? Pal.Bright : Pal.Mid, TextAnchor.UpperRight);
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
            Ui.Band(170f, m.Won ? 320f : 336f, 0.8f);
            Ui.Text(new Rect(0, 186f, W, 100f), m.ResultTitle, 90, Pal.Bright);
            Ui.Text(new Rect(0, 284f, W, 50f), m.Won ? "YOU WIN" : "YOU LOSE", 44, Blink(3f) ? Pal.Bright : Pal.Mid);
            Ui.Text(new Rect(0, 336f, W, 30f), m.ResultSub.ToUpperInvariant(), 22, Pal.Mid);
            string stats = "LANDED " + pl.Landed + "/" + pl.Thrown + "    BLOCKS " + pl.Blocks + "    EVADES " + pl.Evades + "    TIME " + Clock(m.FightSeconds);
            Ui.Text(new Rect(0, 380f, W, 30f), stats, 20, Pal.Mid);
            Ui.Text(new Rect(0, 408f, W, 30f), "BEST COMBO " + pl.BestCombo + "    BALANCE " + Mathf.RoundToInt(pl.AverageBalance * 100f) + "%", 20, Pal.Bright);
            if (prompt && m.Won && !string.IsNullOrEmpty(Game.I.PrizeTitle))
            {
                // What the win was worth (RSB-T34).
                Ui.Band(500f, 76f, 0.85f);
                bool some = Game.I.PrizeLine != "";
                Ui.Text(new Rect(0, some ? 506f : 522f, W, 28f), Game.I.PrizeTitle, 20, Pal.Mid);
                Ui.Text(new Rect(0, 534f, W, 36f), Game.I.PrizeLine, 28, Pal.Bright);
            }
            if (prompt && !string.IsNullOrEmpty(Game.I.FeeLine))
            {
                Ui.Band(580f, 34f, 0.85f);
                Ui.Text(new Rect(0, 584f, W, 26f), Game.I.FeeLine, 18, Pal.Mid);
            }
            if (!m.Won)
            {
                pl.Post.Say(out string what, out string answer);
                Ui.Text(new Rect(0, 438f, W, 26f), what, 20, Pal.Bright);
                Ui.Text(new Rect(0, 462f, W, 26f), answer, 20, Pal.Bright);
            }
            if (prompt && m.PhaseTime > 1.6f)
                Ui.Text(new Rect(0, m.Won ? 446f : 512f, W, 30f), "ENTER  CONTINUE" + (Game.I.CanRematch ? "          " + Binds.Either(Act.Skip) + "  REMATCH" : ""), 20, Blink() ? Pal.Bright : Pal.Dark);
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
            Ui.Text(new Rect(0, 438f, W, 30f), "NOW EVERYONE WANTS IT.", 22, Pal.Mid);
            if (g.ModeTime > 1.2f) DrawMenu(g, 520f, 32);
        }

        // ---------------------------------------------------------------- scanlines

        void DrawScanlines()
        {
            if (Event.current.type != EventType.Repaint) return;
            int k = Mathf.Max(2, Mathf.RoundToInt(Screen.height / PixelView.Lines));
            if (scanTex == null || scanK != k)
            {
                scanK = k;
                if (scanTex != null) Destroy(scanTex);
                scanTex = new Texture2D(1, k, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                for (int y = 0; y < k; y++) scanTex.SetPixel(0, y, new Color(0, 0, 0, y == 0 ? 0.22f : 0f));
                scanTex.Apply();
            }
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, Screen.width, Screen.height), scanTex, new Rect(0, 0, 1, Screen.height / (float)k));
        }
    }
}
