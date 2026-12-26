using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>The online pages (RSB-T60, RSB-T61): what can be picked on each, and how they look.</summary>
    public sealed partial class OnlineMode
    {
        sealed class Row
        {
            public string Label = "", Value = "";
            public Action Do;
            public Listed Room;
            public RobotPlan Robot;
            public Rect At;
        }

        readonly List<Row> rows = new List<Row>();
        int pick, roomTop, robotTop, clicked = -1;     // clicked: taken on the next tick, not in the middle of drawing
        const int RoomsShown = 9, RobotsShown = 13;
        const float Left = 40f;

        Listed PickedRoom => page == Page.Lobby && pick < rows.Count ? rows[pick].Room : null;

        void Add(string label, Action act, string value = "") => rows.Add(new Row { Label = label, Value = value, Do = act });

        void BuildRows()
        {
            rows.Clear();
            switch (page)
            {
                case Page.Waiting: Add("CANCEL", () => leaving = true); break;
                case Page.Lost:
                    if (ServerAddress.Url != "") Add("TRY AGAIN", Connect);
                    Add("TITLE", () => leaving = true);
                    break;
                case Page.Lobby:
                    Add("OPEN A ROOM", () => { hostField.Text = hostPass.Text = ""; Go(Page.Host); });
                    Add("JOIN BY NUMBER", () => { Go(Page.Number); Edit(numberField, ""); });
                    Add("YOUR NAME", () => { Go(Page.Name); Edit(nameField, player); }, player);
                    Add("TITLE", () => leaving = true);
                    foreach (Listed r in rooms)
                    {
                        Listed it = r;
                        rows.Add(new Row { Room = r, Do = () => { wanted = it; Go(Page.Choice); } });
                    }
                    break;
                case Page.Choice:
                    if (wanted.People.Count < 2) Add("BOX", () => AskFor(wanted, false));
                    Add("WATCH", () => AskFor(wanted, true));
                    Add("BACK", () => Go(Page.Lobby));
                    break;
                case Page.Host:
                    Add("NAME", () => Edit(hostField, null), hostField.Text == "" ? player + "'S ROOM" : hostField.Text);
                    Add("PASSWORD", () => Edit(hostPass, null), hostPass.Text == "" ? "NONE" : hostPass.Text);
                    Add("OPEN IT", Host);
                    Add("BACK", () => Go(Page.Lobby));
                    break;
                case Page.Room:
                    if (Seat >= 0)
                    {
                        Corner me = room?.Corners[Seat];
                        bool ready = me != null && me.Ready;
                        Add(ready ? "NOT READY" : room != null && room.Last != "" ? "REMATCH" : "READY", () => net?.Ready(!ready));
                        Add("CHANGE ROBOT", () => Go(Page.Robots));
                    }
                    Add("LEAVE", () => net?.Leave());
                    break;
                case Page.Robots:
                    RobotRow(Garage.Robot, "YOUR ROBOT");
                    RobotFiles.Refresh();
                    foreach (RobotFile f in RobotFiles.All) if (f.Plan != null) RobotRow(f.Plan, "DESIGNED");
                    foreach (RobotDef d in Roster.All) RobotRow(new RobotPlan { name = d.Name, @base = d.Name }, "CIRCUIT");
                    Add("BACK", () => Go(Page.Room));
                    break;
                case Page.Bout:
                    Add(Seat >= 0 ? "KEEP BOXING" : "KEEP WATCHING", () => leaveMenu = false);
                    Add(GameInput.I != null && GameInput.I.StickPunches ? "PAD PUNCHES  STICKS" : "PAD PUNCHES  BUTTONS", () => { GameInput.I.TogglePadPunches(); BuildRows(); });
                    Add("SOUND", SoundPage.Open);
                    Add(Seat >= 0 ? "GIVE UP THE BOUT" : "LEAVE", () => { if (net != null) net.Leave(); else { backToken = ""; Lose("You left while the line was down."); } });
                    break;
            }
            pick = Mathf.Clamp(pick, 0, Mathf.Max(0, rows.Count - 1));
        }

        void RobotRow(RobotPlan p, string from) => rows.Add(new Row
        {
            Label = p.name, Value = from, Robot = p,
            Do = () => { mine = p; net?.UseRobot(p); Go(Page.Room); }
        });

        void Navigate(GameInput gi)
        {
            if (SoundPage.IsOpen) { SoundPage.Tick(gi); return; }
            if (page == Page.Bout)
            {
                if (!leaveMenu)
                {
                    if (bout != null && bout.Over && gi.Confirm) { bout.Skip(); return; }
                    if (bout != null && bout.Watching && gi.Left != gi.Right) { bout.Switch(gi.Right ? 1 : -1); AudioHub.I.Play(Sfx.Select, 0.5f); }
                    if (gi.Pause || bout != null && bout.Watching && gi.Back) { leaveMenu = true; pick = 0; BuildRows(); AudioHub.I.Play(Sfx.Select); }
                    return;
                }
                if (gi.Pause || gi.Back) { leaveMenu = false; AudioHub.I.Play(Sfx.Back); return; }
            }
            if (rows.Count == 0) return;
            if (clicked >= 0)
            {
                int c = clicked;
                clicked = -1;
                Choose(c);
                return;
            }
            int was = pick;
            if (page == Page.Lobby)
            {
                // Two columns: what can be done, and the rooms.
                const int Deeds = 4;
                bool inRooms = pick >= Deeds;
                int from = inRooms ? Deeds : 0, n = inRooms ? rows.Count - Deeds : Deeds;
                if (gi.Up) pick = from + (pick - from + n - 1) % n;
                if (gi.Down) pick = from + (pick - from + 1) % n;
                if (gi.Right && !inRooms && rows.Count > Deeds) pick = Deeds + roomTop;
                if (gi.Left && inRooms) pick = 0;
            }
            else
            {
                bool across = page == Page.Room;
                if (gi.Up || across && gi.Left) pick = (pick + rows.Count - 1) % rows.Count;
                if (gi.Down || across && gi.Right) pick = (pick + 1) % rows.Count;
            }
            if (pick != was) AudioHub.I.Play(Sfx.Select, 0.5f);
            if (since < 0.15f) return;                     // the press that opened this page isn't also an answer on it
            if (gi.Confirm) Choose(pick);
            else if (gi.Back && page != Page.Bout) Back();
        }

        void Choose(int i)
        {
            if (i < 0 || i >= rows.Count) return;
            pick = i;
            AudioHub.I.Play(Sfx.Select);
            rows[i].Do?.Invoke();
            if (page == Page.Room || page == Page.Host) BuildRows();
        }

        void Back()
        {
            AudioHub.I.Play(Sfx.Back);
            switch (page)
            {
                case Page.Choice: case Page.Host: Go(Page.Lobby); break;
                case Page.Robots: Go(Page.Room); break;
                case Page.Room: net?.Leave(); break;
                default: leaving = true; break;
            }
        }

        // ---------------------------------------------------------------- drawing

        static bool Blink(float rate = 2.5f) => Mathf.Repeat(Time.unscaledTime * rate, 1f) < 0.6f;

        void DrawRow(int i, Rect r, int size = 20, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            Row w = rows[i];
            bool sel = i == pick && typing == null;
            w.At = r;
            if (sel) Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.65f));
            Ui.Frame(r, sel ? Pal.Bright : Pal.Dark, sel ? 2f : 1f);
            var inside = new Rect(r.x + 14f, r.y, r.width - 28f, r.height);
            Ui.Text(inside, w.Label, size, sel ? Pal.Bright : Pal.Mid, anchor);
            if (w.Value != "") Ui.Text(inside, w.Value, size - 4, sel ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
            Event e = Event.current;
            if (typing == null && e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { clicked = i; e.Use(); }
        }

        public void Draw()
        {
            float W = Ui.Width;
            if (page == Page.Bout)
            {
                bout?.Draw();
                DrawLine();
                if (leaveMenu)
                {
                    Ui.Fill(new Rect(0f, 0f, W, Ui.Height), new Color(0f, 0f, 0f, 0.55f));
                    Ui.Text(new Rect(0f, 230f, W, 40f), "THE BOUT GOES ON", 30, Pal.Bright);
                    for (int i = 0; i < rows.Count; i++) DrawRow(i, new Rect(W * 0.5f - 220f, 300f + i * 52f, 440f, 44f), 22, TextAnchor.MiddleCenter);
                }
                return;
            }
            Ui.Fill(new Rect(0f, 0f, W, Ui.Height), new Color(0f, 0f, 0f, page == Page.Room || page == Page.Robots ? 1f : 0.93f));
            if (page != Page.Room && page != Page.Robots)
            {
                Ui.Text(new Rect(Left, 18f, 500f, 60f), "ONLINE VS", 48, Pal.Bright, TextAnchor.MiddleLeft);
                if (welcomed && net != null && net.PingMs >= 0) Ui.Text(new Rect(W - Left - 400f, 18f, 400f, 60f), player + "   PING " + net.PingMs, 18, Pal.Mid, TextAnchor.MiddleRight);
                Ui.Fill(new Rect(0f, 84f, W, 2f), Pal.Dark);
            }
            switch (page)
            {
                case Page.Waiting: Middle("CALLING THE SERVER" + new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3), ""); break;
                case Page.Lost: Middle(lost, ""); break;
                case Page.Lobby: DrawLobby(); break;
                case Page.Choice: Middle("ROOM " + wanted.Id + "   " + wanted.Title, Who(wanted)); break;
                case Page.Host: Middle("OPEN A ROOM", "Your robot is " + mine.name + ". You can change it inside."); break;
                case Page.Room: DrawRoom(); break;
                case Page.Robots: DrawRobots(); break;
            }
            if (typing != null) DrawTyping();
            if (Time.unscaledTime < noteUntil) Ui.Text(new Rect(0f, 682f, W, 28f), note, 18, Pal.Bright);
            DrawLine();
        }

        void DrawLine()
        {
            int left = BackIn;
            if (left < 0) return;
            float W = Ui.Width;
            Ui.Band(250f, 130f, 0.88f);
            Ui.Text(new Rect(0f, 262f, W, 50f), "YOUR LINE DROPPED", 40, Pal.Bright);
            Ui.Text(new Rect(0f, 318f, W, 40f), "CALLING BACK   " + left, 26, Blink() ? Pal.Bright : Pal.Mid);
        }

        /// <summary>A line, a smaller one, and the choices under them.</summary>
        void Middle(string title, string sub)
        {
            float W = Ui.Width;
            Ui.Text(new Rect(0f, 200f, W, 50f), title, title.Length > 44 ? 22 : 32, Pal.Bright);
            if (sub != "") Ui.Text(new Rect(0f, 252f, W, 30f), sub.ToUpperInvariant(), 18, Pal.Mid);
            bool wide = page == Page.Host;
            float w = wide ? 640f : 420f;
            for (int i = 0; i < rows.Count; i++) DrawRow(i, new Rect((W - w) * 0.5f, 320f + i * 54f, w, 46f), 22, wide && rows[i].Value != "" ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
        }

        static string Who(Listed r) => (r.People.Count == 0 ? "NOBODY IN IT" : string.Join("  V  ", r.People)) + (r.Fighting ? "   BOXING NOW" : r.People.Count == 1 ? "   ONE CORNER FREE" : "")
                                       + (r.Locked ? "   LOCKED" : "");

        void DrawLobby()
        {
            float W = Ui.Width, x = 430f, w = W - x - Left;
            for (int i = 0; i < 4; i++) DrawRow(i, new Rect(Left, 130f + i * 56f, 350f, 46f), 20);
            Ui.Text(new Rect(Left, 380f, 350f, 24f), "YOU BRING " + mine.name, 16, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, 96f, w, 28f), rooms.Count == 0 ? "ROOMS" : "ROOMS  " + rooms.Count, 18, Pal.Mid, TextAnchor.MiddleLeft);
            if (rooms.Count == 0)
            {
                Ui.Frame(new Rect(x, 130f, w, 120f), Pal.Dark, 1f);
                Ui.Text(new Rect(x, 150f, w, 40f), "NOBODY HAS A ROOM OPEN", 24, Pal.Mid);
                Ui.Text(new Rect(x, 192f, w, 30f), "OPEN ONE AND TELL A FRIEND ITS NUMBER", 16, Pal.Mid);
                return;
            }
            int at = pick - 4;
            if (at >= 0) roomTop = Mathf.Clamp(roomTop, at - RoomsShown + 1, at);
            roomTop = Mathf.Clamp(roomTop, 0, Mathf.Max(0, rooms.Count - RoomsShown));
            for (int i = 0; i < RoomsShown && roomTop + i < rooms.Count; i++)
            {
                Listed r = rooms[roomTop + i];
                var box = new Rect(x, 130f + i * 59f, w, 53f);
                DrawRow(4 + roomTop + i, box);
                Color c = pick == 4 + roomTop + i ? Pal.Bright : Pal.Mid;
                Ui.Text(new Rect(box.x + 14f, box.y, 70f, box.height), r.Id, 28, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(box.x + 96f, box.y + 3f, w - 110f, 26f), r.Title, 19, c, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(box.x + 96f, box.y + 27f, w - 110f, 22f), Who(r), 14, Pal.Mid, TextAnchor.MiddleLeft);
                if (r.Watching > 0) Ui.Text(new Rect(box.x, box.y + 3f, w - 14f, 26f), r.Watching + " WATCHING", 14, Pal.Mid, TextAnchor.MiddleRight);
            }
            if (rooms.Count > RoomsShown) Ui.Text(new Rect(x, 130f + RoomsShown * 59f, w, 22f), (roomTop + 1) + " TO " + Mathf.Min(rooms.Count, roomTop + RoomsShown) + " OF " + rooms.Count, 14, Pal.Mid, TextAnchor.MiddleRight);
        }

        void DrawRoom()
        {
            float W = Ui.Width;
            if (room == null) return;
            var stage = new Rect(0f, 78f, W, 392f);
            pair.Show(room.Corners[0]?.Robot, room.Corners[1]?.Robot, stage);
            pair.Draw();
            Ui.Text(new Rect(Left, 8f, W * 0.6f, 38f), "ROOM " + room.Id, 34, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(Left, 44f, W * 0.6f, 26f), room.Title + (room.Locked ? "   -   LOCKED" : ""), 17, Pal.Mid, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(W - Left - 400f, 8f, 400f, 38f), room.Watching == 0 ? "NOBODY WATCHING" : room.Watching + " WATCHING", 18, Pal.Mid, TextAnchor.MiddleRight);
            if (Seat < 0) Ui.Text(new Rect(W - Left - 400f, 44f, 400f, 26f), "YOU'RE AT RINGSIDE", 17, Pal.Bright, TextAnchor.MiddleRight);
            Ui.Fill(new Rect(0f, 76f, W, 2f), Pal.Dark);
            if (room.Last != "") Ui.Text(new Rect(0f, 84f, W, 28f), "LAST BOUT: " + room.Last, 18, Pal.Bright);
            Ui.Text(new Rect(0f, 240f, W, 70f), "V", 60, Pal.Mid);
            for (int s = 0; s < 2; s++) DrawCorner(s, new Rect(s == 0 ? Left : W * 0.5f + 20f, 474f, W * 0.5f - Left - 20f, 136f));
            float w = 250f, gap = 16f, x = (W - rows.Count * (w + gap) + gap) * 0.5f;
            for (int i = 0; i < rows.Count; i++) DrawRow(i, new Rect(x + i * (w + gap), 626f, w, 46f), 20, TextAnchor.MiddleCenter);
        }

        void DrawCorner(int s, Rect r)
        {
            Corner c = room.Corners[s];
            Ui.Fill(r, new Color(0f, 0f, 0f, 0.8f));
            Ui.Frame(r, c != null && c.Ready ? Pal.Bright : Pal.Dark, c != null && c.Ready ? 3f : 1f);
            if (c == null)
            {
                Ui.Text(new Rect(r.x, r.y + 28f, r.width, 40f), "THIS CORNER IS FREE", 24, Blink(1f) ? Pal.Mid : Pal.Dark);
                Ui.Text(new Rect(r.x, r.y + 70f, r.width, 28f), "TELL SOMEBODY: ROOM " + room.Id, 17, Pal.Mid);
                return;
            }
            float x = r.x + 16f, w = r.width - 32f;
            Ui.Text(new Rect(x, r.y + 6f, w, 34f), c.Name + (s == Seat ? "  (YOU)" : ""), 24, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, r.y + 6f, w, 34f), c.Away ? "LINE DOWN" : c.Ready ? "READY" : "NOT READY", 20, c.Ready || c.Away && Blink() ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
            Ui.Text(new Rect(x, r.y + 38f, w, 24f), c.Robot != null ? c.Robot.name : "", 18, Pal.Mid, TextAnchor.MiddleLeft);
            if (c.Ping >= 0) Ui.Text(new Rect(x, r.y + 38f, w, 24f), "PING " + c.Ping, 15, Pal.Mid, TextAnchor.MiddleRight);
            DrawStats(c.Stats, new Rect(x, r.y + 72f, w, 52f));
        }

        static void DrawStats(RobotStats stats, Rect r)
        {
            float w = r.width / 5f;
            for (int i = 0; i < 5; i++)
            {
                var bar = new Rect(r.x + i * w, r.y + 24f, w - 12f, 12f);
                Ui.Text(new Rect(bar.x, r.y, bar.width, 20f), RobotStats.Names[i], 13, Pal.Mid, TextAnchor.MiddleLeft);
                Ui.Segments(bar, Mathf.InverseLerp(PartStats.Least - 0.1f, PartStats.Most, stats[i]), 10, Pal.Bright, Pal.Dark);
            }
        }

        void DrawRobots()
        {
            float W = Ui.Width, x = 500f;
            Ui.Text(new Rect(Left, 14f, 600f, 50f), "WHICH ROBOT?", 38, Pal.Bright, TextAnchor.MiddleLeft);
            robotTop = Mathf.Clamp(robotTop, Mathf.Max(0, pick - RobotsShown + 1), Mathf.Min(pick, Mathf.Max(0, rows.Count - RobotsShown)));
            for (int i = 0; i < RobotsShown && robotTop + i < rows.Count; i++) DrawRow(robotTop + i, new Rect(Left, 84f + i * 45f, 430f, 39f), 18);
            RobotPlan p = rows[pick].Robot ?? mine;
            pair.Show(p, null, new Rect(x, 70f, W - x - Left, 470f), true);
            pair.Draw();
            Ui.Text(new Rect(x, 546f, W - x - Left, 36f), p.name, 28, Pal.Bright);
            DrawStats(PartStats.Of(p), new Rect(x + 30f, 594f, W - x - Left - 60f, 52f));
        }

        void DrawTyping()
        {
            float W = Ui.Width, w = 760f, x = (W - w) * 0.5f;
            var box = new Rect(x, 150f, w, 430f);
            Ui.Fill(box, new Color(0f, 0f, 0f, 0.97f));
            Ui.Frame(box, Pal.Bright, 2f);
            Ui.Text(new Rect(x, 164f, w, 36f), typing.Label, 26, Pal.Bright);
            Ui.Text(new Rect(x, 200f, w, 26f), typing.Hint.ToUpperInvariant(), 16, Pal.Mid);
            float cell = Mathf.Min(30f, (w - 60f) / typing.Most), left = x + (w - cell * typing.Most) * 0.5f;
            for (int i = 0; i < typing.Most; i++)
            {
                var c = new Rect(left + i * cell, 240f, cell, 40f);
                bool at = i == Mathf.Min(typing.Text.Length, typing.Most - 1);
                Ui.Fill(new Rect(c.x + 2f, c.yMax, cell - 4f, 3f), at && Blink() ? Pal.Bright : Pal.Dark);
                if (i < typing.Text.Length) Ui.Text(c, typing.Text[i].ToString(), 28, Pal.Bright);
            }
            string g = Grid;
            const float k = 50f;
            float gx = x + (w - k * Across) * 0.5f;
            for (int i = 0; i < g.Length; i++)
            {
                var r = new Rect(gx + i % Across * k, 312f + i / Across * k, k - 6f, k - 6f);
                bool on = i == letter && UnityEngine.InputSystem.Gamepad.current != null;
                Ui.Frame(r, on ? Pal.Bright : Pal.Dark, on ? 2f : 1f);
                Ui.Text(r, g[i] == ' ' ? "SPC" : g[i].ToString(), g[i] == ' ' ? 13 : 22, on ? Pal.Bright : Pal.Mid);
                Event e = Event.current;
                if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { letter = i; Typed(g[i]); e.Use(); }
            }
            bool pad = UnityEngine.InputSystem.Gamepad.current != null;
            Ui.Text(new Rect(x, 540f, w, 28f), pad ? GameInput.Pad("CROSS ADDS   SQUARE DELETES   START DONE   CIRCLE BACK") : "TYPE IT   ENTER DONE   ESC BACK", 16, Pal.Mid);
        }
    }
}
