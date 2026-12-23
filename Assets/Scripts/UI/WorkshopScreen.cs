using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pugiloid
{
    /// <summary>
    /// The workshop (RSB-T35): the pilot's own robot on a stand, its slots down the left as Robot Studio groups them, whose
    /// part could go in the picked one on the right, and what that would do to its stats. Moving along the parts tries each
    /// one on; confirming fits it, if it has been won. Everything is saved as it's fitted. Game ticks it and Hud draws it.
    /// </summary>
    public sealed class WorkshopScreen : MonoBehaviour
    {
        public static WorkshopScreen I { get; private set; }

        enum Act { None, Random, Stock, Rename, Sides, Leave }

        sealed class Row
        {
            public string Slot;       // null for a heading or something to do
            public string Label;
            public Act Act;
            public bool Heading => Slot == null && Act == Act.None;
        }

        /// <summary>One part of the robot on the stand.</summary>
        sealed class Piece
        {
            public GameObject Go;
            public MetalPart M;
            public PartSpec Spec;
            public Vector3 At, Out;   // where it sits, and which way it flies in from
            public float Fly;         // 1 just picked .. 0 seated
        }

        const float RowH = 22f, Top = 82f, Bottom = 660f, LeftX = 24f, LeftW = 300f, RightW = 372f, TurnSpeed = 110f, IdleTurn = 14f;
        static readonly Vector3 Stand = new Vector3(400f, 0f, 0f);     // well away from the ring
        const string Letters = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-";

        readonly List<Row> rows = new List<Row>();
        readonly List<Piece> pieces = new List<Piece>();
        List<string> donors = new List<string>();
        int row, donor, scroll;
        bool pairs = true, leaving, open;
        RobotStats now, next;
        string note = "";
        float noteUntil;

        GameObject stage;
        Transform turntable;
        Camera cam;
        RenderTexture rt;
        float yaw, turned, tall = 2.1f, eye = 2.1f;
        Vector2 mouseWas;
        bool dragging;

        Vector2Int heldWas;
        float repeatIn;

        /// <summary>The name is being typed: the keyboard is letters, not commands.</summary>
        public bool Naming => letters != null;
        StringBuilder letters;
        int cursor;

        void Awake() => I = this;

        void OnDestroy() => Close();

        Row Now => rows[row];
        string Candidate => Now.Slot != null && donor < donors.Count ? donors[donor] : null;
        float StageX => LeftX + LeftW + 12f;
        Rect StageRect => new Rect(StageX, Top - 6f, Mathf.Max(120f, Ui.Width - 24f - RightW - 12f - StageX), Bottom - Top + 6f);

        // ---------------------------------------------------------------- in and out

        public void Open()
        {
            if (stage == null) BuildStage();
            stage.SetActive(true);
            open = true;
            leaving = dragging = false;
            note = "";
            yaw = -24f;
            turned = 0f;
            heldWas = Held();       // whatever opened the screen doesn't also move it
            repeatIn = 0.4f;
            BuildRows(null);
        }

        public void Close()
        {
            StopNaming(false);
            open = false;
            if (stage != null) stage.SetActive(false);
            if (rt == null) return;
            if (cam != null) cam.targetTexture = null;
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        void BuildStage()
        {
            stage = new GameObject("Workshop");
            stage.transform.SetParent(transform, false);
            stage.transform.position = Stand;
            turntable = new GameObject("Turntable").transform;
            turntable.SetParent(stage.transform, false);
            var floor = new ShapeBuilder();
            floor.Circle(Vector3.zero, Vector3.right, Vector3.forward, 0.8f, 40, 2);
            floor.Circle(Vector3.zero, Vector3.right, Vector3.forward, 0.86f, 40, 1);
            for (int i = 0; i < 24; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward;
                floor.Line(d * (i % 6 == 0 ? 0.6f : 0.72f), d * 0.8f, i % 6 == 0 ? 2 : 1);
            }
            floor.Make("Stand", turntable);
            var go = new GameObject("WorkshopCamera");
            go.transform.SetParent(stage.transform, false);
            cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.fieldOfView = 26f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.depth = -20;
            cam.enabled = false;    // until it has somewhere to draw
        }

        // ---------------------------------------------------------------- the list

        void BuildRows(string keep)
        {
            rows.Clear();
            foreach (var g in Garage.Groups)
            {
                rows.Add(new Row { Label = g.Name });
                foreach (string stem in g.Stems)
                {
                    bool two = stem != Workshop.Plate && !System.Enum.IsDefined(typeof(Anchor), stem);
                    if (!two) rows.Add(new Row { Slot = stem, Label = Garage.LabelOf(stem).ToUpperInvariant() });
                    else if (pairs) rows.Add(new Row { Slot = stem + "1", Label = Garage.LabelOf(stem).ToUpperInvariant() });
                    else
                        foreach (string s in new[] { "1", "0" }) rows.Add(new Row { Slot = stem + s, Label = Workshop.LabelOf(stem + s).ToUpperInvariant() });
                }
            }
            rows.Add(new Row { Label = "WHOLE ROBOT" });
            rows.Add(new Row { Act = Act.Sides, Label = "BOTH SIDES AT ONCE  " + (pairs ? "ON" : "OFF") });
            rows.Add(new Row { Act = Act.Random, Label = "RANDOMISE" });
            rows.Add(new Row { Act = Act.Stock, Label = "PUT BACK STOCK" });
            rows.Add(new Row { Act = Act.Rename, Label = "RENAME" });
            rows.Add(new Row { Act = Act.Leave, Label = "DONE" });
            int at = rows.FindIndex(r => r.Slot != null && r.Slot == keep);
            Pick(at >= 0 ? at : keep == "sides" ? rows.FindIndex(r => r.Act == Act.Sides) : rows.FindIndex(r => r.Slot != null));
        }

        void Pick(int i)
        {
            row = Mathf.Clamp(i, 0, rows.Count - 1);
            donors = Now.Slot != null ? Garage.DonorsFor(Now.Slot) : new List<string>();
            donor = Now.Slot != null ? Mathf.Max(0, donors.IndexOf(Garage.Fitted(Now.Slot))) : 0;
            // Keep it, and the heading over it, in sight.
            int shown = Mathf.FloorToInt((Bottom - Top) / RowH), first = row > 0 && rows[row - 1].Heading ? row - 1 : row;
            if (first < scroll) scroll = first;
            if (row >= scroll + shown) scroll = row - shown + 1;
            scroll = Mathf.Clamp(scroll, 0, Mathf.Max(0, rows.Count - shown));
            Look();
        }

        void Step(int by)
        {
            int i = row;
            do i = (i + by + rows.Count) % rows.Count; while (rows[i].Heading);
            AudioHub.I.Play(Sfx.Select, 0.4f);
            Pick(i);
        }

        void Try(int i)
        {
            if (donors.Count == 0) return;
            donor = (i + donors.Count) % donors.Count;
            Look();
        }

        /// <summary>The robot as it would be with the part being tried on, and what each comes to.</summary>
        void Look()
        {
            RobotPlan plan = Garage.Robot;
            if (Candidate != null)
            {
                if (Candidate != Garage.Fitted(Now.Slot)) plan = Garage.With(plan, Now.Slot, pairs, Candidate);
                Garage.Seen(Now.Slot, Candidate);
            }
            else if (Now.Act == Act.Stock) plan = Garage.StockRobot(Garage.Name);
            now = PartStats.Of(Garage.Robot);
            next = PartStats.Of(plan);
            Show(plan);
        }

        void Say(string text)
        {
            note = text;
            noteUntil = Time.unscaledTime + 2.2f;
        }

        // ---------------------------------------------------------------- doing things

        void Confirm()
        {
            if (Now.Slot != null) FitIt();
            else Do(Now.Act);
        }

        void FitIt()
        {
            if (Candidate == null) return;
            if (!Garage.Fit(Now.Slot, pairs, Candidate))
            {
                AudioHub.I.Play(Sfx.Back);
                Say("LOCKED. BEAT " + Candidate + " TO WIN ITS PARTS");
                return;
            }
            AudioHub.I.Play(Sfx.Clink);
            Say(Candidate == "" ? "TAKEN OFF" : "FITTED");
            Look();
        }

        void Do(Act act)
        {
            AudioHub.I.Play(act == Act.Random || act == Act.Stock ? Sfx.Clink : Sfx.Select);
            switch (act)
            {
                case Act.Random:
                    Garage.Randomise(pairs);
                    Say("BUILT FROM WHAT YOU OWN");
                    Look();
                    break;
                case Act.Stock:
                    Garage.Use(Garage.StockRobot(Garage.Name));
                    Say("BACK TO " + Garage.Stock + "'S PARTS");
                    Look();
                    break;
                case Act.Rename: StartNaming(); break;
                case Act.Sides: Sides(true); break;
                case Act.Leave: leaving = true; break;
            }
        }

        /// <summary>One part for both sides, or a left and a right of their own.</summary>
        void Sides(bool fromRow)
        {
            string keep = fromRow ? "sides" : Now.Slot;
            pairs = !pairs;
            if (keep != null && pairs && keep.EndsWith("0")) keep = PartStats.StemOf(keep) + "1";
            BuildRows(keep);
        }

        // ---------------------------------------------------------------- the name

        void StartNaming()
        {
            letters = new StringBuilder(Garage.Name);
            cursor = letters.Length;
            if (Keyboard.current != null) Keyboard.current.onTextInput += Typed;
        }

        void StopNaming(bool keep)
        {
            if (letters == null) return;
            if (Keyboard.current != null) Keyboard.current.onTextInput -= Typed;
            if (keep) Garage.Rename(letters.ToString());
            letters = null;
            heldWas = Held();
        }

        void Typed(char c)
        {
            c = char.ToUpperInvariant(c);
            if (letters == null || Letters.IndexOf(c) < 0 || letters.Length >= Garage.NameLength) return;
            letters.Insert(cursor++, c);
        }

        void NameTick(Vector2Int move)
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if ((kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) ||
                (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)))
            {
                AudioHub.I.Play(Sfx.Clink);
                StopNaming(true);
                return;
            }
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
            {
                AudioHub.I.Play(Sfx.Back);
                StopNaming(false);
                return;
            }
            if (((kb != null && kb.backspaceKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame)) && cursor > 0)
                letters.Remove(--cursor, 1);
            if (move.x != 0) cursor = Mathf.Clamp(cursor + move.x, 0, letters.Length);
            if (move.y == 0) return;
            if (cursor == letters.Length)
            {
                if (letters.Length >= Garage.NameLength) return;
                letters.Append(move.y > 0 ? 'Z' : 'A');
                return;
            }
            int at = Mathf.Max(0, Letters.IndexOf(letters[cursor]));
            letters[cursor] = Letters[(at - move.y + Letters.Length) % Letters.Length];
        }

        // ---------------------------------------------------------------- per frame

        /// <summary>Which way the arrows, WASD, D-pad or left stick point: x right, y up.</summary>
        Vector2Int Held()
        {
            var v = Vector2Int.zero;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                bool wasd = !Naming;
                if (kb.leftArrowKey.isPressed || (wasd && kb.aKey.isPressed)) v.x = -1;
                if (kb.rightArrowKey.isPressed || (wasd && kb.dKey.isPressed)) v.x = 1;
                if (kb.upArrowKey.isPressed || (wasd && kb.wKey.isPressed)) v.y = 1;
                if (kb.downArrowKey.isPressed || (wasd && kb.sKey.isPressed)) v.y = -1;
            }
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 s = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
                // One way at a time: a stick pushed down shouldn't also change the part.
                if (Mathf.Abs(s.y) > 0.5f && Mathf.Abs(s.y) >= Mathf.Abs(s.x)) v.y = s.y > 0f ? 1 : -1;
                else if (Mathf.Abs(s.x) > 0.5f) v.x = s.x > 0f ? 1 : -1;
            }
            return v;
        }

        /// <summary>A press, then a repeat while it's held.</summary>
        Vector2Int Moved(float dt)
        {
            Vector2Int h = Held(), m = Vector2Int.zero;
            if (h != heldWas)
            {
                if (h.x != heldWas.x) m.x = h.x;
                if (h.y != heldWas.y) m.y = h.y;
                repeatIn = 0.4f;
            }
            else if (h != Vector2Int.zero && (repeatIn -= dt) <= 0f)
            {
                m = h;
                repeatIn = 0.09f;
            }
            heldWas = h;
            return m;
        }

        /// <summary>Runs the screen for a frame; true when the pilot is done with it.</summary>
        public bool Tick(GameInput gi)
        {
            float dt = Time.unscaledDeltaTime;
            Vector2Int move = Moved(dt);
            Turn(dt);
            if (Naming)
            {
                NameTick(move);
                return false;
            }
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.leftShoulder.wasPressedThisFrame) move.x = -1;
                if (pad.rightShoulder.wasPressedThisFrame) move.x = 1;
            }
            if (move.y != 0) Step(-move.y);
            else if (move.x != 0 && Now.Slot != null)
            {
                AudioHub.I.Play(Sfx.Select, 0.5f);
                Try(donor + move.x);
            }
            if (gi.Skip)
            {
                AudioHub.I.Play(Sfx.Select);
                Sides(false);
            }
            if (gi.Confirm) Confirm();
            else if (gi.Back)
            {
                AudioHub.I.Play(Sfx.Back);
                // Back first puts down a part that's only being tried on.
                if (Candidate != null && Candidate != Garage.Fitted(Now.Slot)) Pick(row);
                else leaving = true;
            }
            return leaving;
        }

        void Turn(float dt)
        {
            float by = 0f;
            Keyboard kb = Keyboard.current;
            if (kb != null && !Naming) by = (kb.eKey.isPressed ? 1f : 0f) - (kb.qKey.isPressed ? 1f : 0f);
            Gamepad pad = Gamepad.current;
            if (pad != null && Mathf.Abs(pad.rightStick.ReadValue().x) > 0.2f) by = pad.rightStick.ReadValue().x;
            if (by != 0f)
            {
                yaw -= by * TurnSpeed * dt;
                turned = 4f;
            }
            else if (dragging) turned = 4f;
            else if (turned > 0f) turned -= dt;
            else yaw -= IdleTurn * dt;    // left alone, it goes round by itself
        }

        // ---------------------------------------------------------------- the robot on the stand

        void Show(RobotPlan plan)
        {
            RobotDef d = Workshop.Make(plan);
            if (d == null) return;
            Pose p = Rigging.Stand(d, true);
            for (int i = 0; i < Mathf.Max(d.Parts.Count, pieces.Count); i++)
            {
                if (i >= pieces.Count)
                {
                    var go = new GameObject("Part");
                    go.transform.SetParent(turntable, false);
                    pieces.Add(new Piece { Go = go, M = MetalPart.Add(go, d.Parts[i].Shape) });
                }
                Piece piece = pieces[i];
                bool on = i < d.Parts.Count;
                piece.Go.SetActive(on);
                if (!on) { piece.Spec = null; continue; }
                PartSpec spec = d.Parts[i];
                if (piece.Spec != spec)
                {
                    // Out from the middle of the robot and a little toward the front.
                    if (piece.Spec != null) piece.Fly = 1f;
                    piece.M.Show(spec.Shape);
                    piece.Spec = spec;
                }
                int a = (int)spec.Anchor;
                piece.At = p.Pos[a];
                piece.Out = new Vector3(piece.At.x * 1.2f, 0.06f, -0.3f);
                piece.Go.transform.localRotation = p.Rot[a];
                piece.Go.transform.localScale = p.ScaleOf(spec);
            }
            tall = p.Pos[(int)Anchor.Head].y + 0.34f;
        }

        void LateUpdate()
        {
            if (!open) return;
            float dt = Time.unscaledDeltaTime;
            Rect r = StageRect;
            // As coarse as the ring's picture, or as fine when pixels are off.
            bool chunky = PixelView.I == null || PixelView.I.On;
            int k = chunky ? Mathf.Max(1, Mathf.RoundToInt(Screen.height / PixelView.Lines)) : 1;
            int w = Mathf.Max(32, Mathf.RoundToInt(r.width * Ui.Scale / k)), h = Mathf.Max(32, Mathf.RoundToInt(r.height * Ui.Scale / k));
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, antiAliasing = 1, name = "Workshop" };
                rt.Create();
                cam.targetTexture = rt;
                cam.enabled = true;
            }
            eye = Mathf.Lerp(eye, tall, 1f - Mathf.Exp(-dt * 8f));
            float half = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = 0.95f / (half * w / h);
            float away = Mathf.Max(eye * 0.56f / half, wide) + 0.5f;
            cam.transform.localPosition = new Vector3(0f, eye * 0.5f + 0.25f, -away);
            cam.transform.LookAt(stage.transform.position + Vector3.up * (eye * 0.49f));

            turntable.localRotation = Quaternion.Euler(0f, yaw, 0f);
            bool locked = Candidate != null && !Garage.Owns(Now.Slot, Candidate);
            float pulse = 1.12f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f);
            foreach (Piece piece in pieces)
            {
                if (piece.Spec == null) continue;
                piece.Fly = Mathf.MoveTowards(piece.Fly, 0f, dt * 5f);
                piece.Go.transform.localPosition = piece.At + piece.Out * (piece.Fly * piece.Fly);
                piece.M.Tint = Picked(piece.Spec) ? (locked ? 0.45f : pulse) : 1f;
            }
        }

        /// <summary>The part, or the pair, that the list is on.</summary>
        bool Picked(PartSpec spec)
        {
            if (Now.Slot == null) return false;
            string slot = Workshop.SlotOf(spec);
            return slot == Now.Slot || (pairs && PartStats.StemOf(slot) == PartStats.StemOf(Now.Slot));
        }

        // ---------------------------------------------------------------- drawing

        static bool Blink(float rate) => Mathf.Repeat(Time.unscaledTime * rate, 1f) < 0.6f;

        public void Draw()
        {
            if (!open || rows.Count == 0) return;
            float W = Ui.Width;
            Event e = Event.current;
            // Only a mouse that moves points at things, so one left lying on the list doesn't fight the pad.
            bool pointing = e.type == EventType.Repaint && (e.mousePosition - mouseWas).sqrMagnitude > 1f;
            if (e.type == EventType.Repaint) mouseWas = e.mousePosition;
            bool click = e.type == EventType.MouseDown && e.button == 0 && !Naming;

            Ui.Fill(new Rect(0, 0, W, Ui.Height), Pal.Black);
            Rect st = StageRect;
            if (rt != null && e.type == EventType.Repaint) GUI.DrawTexture(st, rt, ScaleMode.StretchToFill, false);
            Ui.Fill(new Rect(0, 62f, W, 2f), Pal.Dark);
            Ui.Text(new Rect(LeftX, 10f, 300f, 48f), "WORKSHOP", 40, Pal.Bright, TextAnchor.MiddleLeft);
            string count = Garage.Unlocked ? "ALL PARTS OPEN, NOTHING SAVED" : "PARTS WON  " + Garage.Owned + " / " + Garage.Winnable;
            Ui.Text(new Rect(W - 424f, 14f, 400f, 40f), count, 18, Pal.Mid, TextAnchor.MiddleRight);
            DrawName(st);

            DrawRows(e, click);
            float x = W - 24f - RightW;
            if (Now.Slot != null) DrawParts(e, x, pointing, click);
            else DrawAct(x);
            DrawStats(x);
            DrawHints(W);

            if (Naming) return;
            if (click && st.Contains(e.mousePosition)) { dragging = true; e.Use(); }
            else if (e.type == EventType.MouseDrag && dragging) { yaw -= e.delta.x * 0.5f; e.Use(); }
            else if (e.rawType == EventType.MouseUp) dragging = false;
        }

        void DrawName(Rect st)
        {
            var r = new Rect(st.x - 60f, 8f, st.width + 120f, 50f);
            if (!Naming) { Ui.Text(r, Garage.Name, 36, Pal.Bright); return; }
            // A cell for each letter, so the one being changed can be marked.
            float cell = 26f, x = r.center.x - cell * Garage.NameLength * 0.5f;
            for (int i = 0; i < Garage.NameLength; i++)
            {
                var c = new Rect(x + i * cell, r.y, cell, 44f);
                bool at = i == cursor || (i == Garage.NameLength - 1 && cursor == Garage.NameLength);
                Ui.Fill(new Rect(c.x + 2f, c.yMax, cell - 4f, 3f), at && Blink(2.5f) ? Pal.Bright : Pal.Dark);
                if (i < letters.Length) Ui.Text(c, letters[i].ToString(), 36, at ? Pal.Bright : Pal.Mid);
            }
        }

        void DrawRows(Event e, bool click)
        {
            int shown = Mathf.FloorToInt((Bottom - Top) / RowH), hit = -1;
            for (int i = scroll; i < Mathf.Min(rows.Count, scroll + shown); i++)
            {
                Row w = rows[i];
                var r = new Rect(LeftX, Top + (i - scroll) * RowH, LeftW, RowH);
                if (w.Heading)
                {
                    Ui.Text(r, w.Label, 14, Pal.Mid, TextAnchor.LowerLeft);
                    Ui.Fill(new Rect(r.x, r.yMax - 1f, r.width, 1f), Pal.Dark);
                    continue;
                }
                bool sel = i == row;
                if (sel)
                {
                    Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.8f));
                    Ui.Frame(r, Pal.Bright, 1f);
                }
                var inside = new Rect(r.x + 10f, r.y, r.width - 20f, r.height);
                Ui.Text(inside, w.Label, 16, sel ? Pal.Bright : Pal.Mid, TextAnchor.MiddleLeft);
                if (w.Slot != null)
                {
                    string from = Garage.Fitted(w.Slot);
                    bool swapped = from != "" && from != Garage.Stock;
                    Ui.Text(inside, (HasNews(w.Slot) ? "NEW  " : "") + (from == "" ? "NONE" : from), 14, sel || swapped ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
                }
                if (click && r.Contains(e.mousePosition)) hit = i;
            }
            if (scroll > 0) Ui.Text(new Rect(LeftX, Top - 16f, LeftW, 14f), "MORE ABOVE", 12, Pal.Mid, TextAnchor.MiddleRight);
            if (scroll + shown < rows.Count) Ui.Text(new Rect(LeftX, Bottom - 2f, LeftW, 14f), "MORE BELOW", 12, Pal.Mid, TextAnchor.MiddleRight);
            if (e.type == EventType.ScrollWheel && !Naming && new Rect(LeftX, Top, LeftW, Bottom - Top).Contains(e.mousePosition))
            {
                scroll = Mathf.Clamp(scroll + (e.delta.y > 0f ? 2 : -2), 0, Mathf.Max(0, rows.Count - shown));
                e.Use();
            }
            if (hit < 0) return;
            e.Use();
            Act act = rows[hit].Act;
            if (act == Act.None) AudioHub.I.Play(Sfx.Select, 0.5f);
            Pick(hit);
            if (act != Act.None) Do(act);
        }

        static bool HasNews(string slot)
        {
            if (!Garage.HasNews) return false;
            foreach (RobotDef d in Roster.All) if (Garage.IsNew(slot, d.Name)) return true;
            return false;
        }

        /// <summary>Whose parts could go in the slot, and which of them have been won.</summary>
        void DrawParts(Event e, float x, bool pointing, bool click)
        {
            Ui.Text(new Rect(x, Top - 8f, RightW, 34f), Now.Label, 28, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, Top + 24f, RightW, 20f), PartStats.JobOf(PartStats.StemOf(Now.Slot)).ToUpperInvariant(), 15, Pal.Mid, TextAnchor.MiddleLeft);
            string fitted = Garage.Fitted(Now.Slot);
            float top = Top + 50f, h = Mathf.Min(30f, 270f / Mathf.Max(1, donors.Count));
            int over = -1;
            bool pressed = false;
            for (int i = 0; i < donors.Count; i++)
            {
                string who = donors[i];
                var r = new Rect(x, top + i * h, RightW, h - 3f);
                bool sel = i == donor, owned = Garage.Owns(Now.Slot, who), on = who == fitted;
                if (sel) Ui.Fill(r, new Color(0.33f, 0f, 0f, owned ? 0.8f : 0.35f));
                Ui.Frame(r, sel ? Pal.Bright : Pal.Dark, sel ? 2f : 1f);
                if (on) Ui.Fill(new Rect(r.x + 8f, r.center.y - 4f, 8f, 8f), Pal.Bright);
                Color c = sel ? Pal.Bright : owned ? Pal.Mid : Pal.Dark;
                Ui.Text(new Rect(r.x + 26f, r.y, 200f, r.height), who == "" ? "NONE" : who, 17, c, TextAnchor.MiddleLeft);
                string tag = on ? "FITTED" : !owned ? "LOCKED" : Garage.IsNew(Now.Slot, who) ? "NEW" : who == Garage.Stock ? "STOCK" : who == "" ? "" : "OWNED";
                Ui.Text(new Rect(r.x, r.y, r.width - 10f, r.height), tag, 14, c, TextAnchor.MiddleRight);
                if (!r.Contains(e.mousePosition) || Naming) continue;
                if (click) { over = i; pressed = true; }
                else if (pointing) over = i;
            }
            // The words under the list: what just happened, or whose part this is.
            string line = "", more = "";
            if (Time.unscaledTime < noteUntil) line = note;
            else if (!string.IsNullOrEmpty(Candidate))
            {
                line = PartStats.CharacterLine(Candidate).ToUpperInvariant();
                if (!Garage.Owns(Now.Slot, Candidate)) more = "LOCKED. BEAT " + Candidate + " TO WIN ITS PARTS";
            }
            float y = top + donors.Count * h + 4f;
            Ui.Text(new Rect(x, y, RightW, 20f), line, 15, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, y + 20f, RightW, 20f), more, 15, Pal.Mid, TextAnchor.MiddleLeft);

            if (over < 0) return;
            if (over != donor) Try(over);
            if (!pressed) return;
            e.Use();
            FitIt();
        }

        void DrawAct(float x)
        {
            string[] says;
            switch (Now.Act)
            {
                case Act.Random: says = new[] { "RANDOMISE", "A robot thrown together from the", "parts you own." }; break;
                case Act.Stock: says = new[] { "STOCK", "Every slot back to " + Garage.Stock + "'s part.", "The parts you've won are kept." }; break;
                case Act.Rename: says = Naming ? new[] { "RENAME", "Type it, or up and down for a letter", "and left and right to move along." }
                                               : new[] { "RENAME", "What the announcer calls your robot.", "Up to " + Garage.NameLength + " letters." }; break;
                case Act.Sides: says = new[] { "BOTH SIDES", pairs ? "Each part goes on left and right" : "Left and right are chosen", pairs ? "together." : "one at a time." }; break;
                default: says = new[] { "DONE", "Your robot is saved as you build it.", "" }; break;
            }
            Ui.Text(new Rect(x, Top - 8f, RightW, 34f), says[0], 28, Pal.Bright, TextAnchor.MiddleLeft);
            for (int i = 1; i < says.Length; i++) Ui.Text(new Rect(x, Top + 10f + i * 24f, RightW, 24f), says[i], 17, Pal.Mid, TextAnchor.MiddleLeft);
            if (Time.unscaledTime < noteUntil) Ui.Text(new Rect(x, Top + 100f, RightW, 24f), note, 16, Pal.Bright, TextAnchor.MiddleLeft);
        }

        /// <summary>
        /// The five stats as bars from 70 to 135, with a notch at 100 where a stock robot stands. What the part being tried on
        /// adds blinks at the end of its bar; what it would lose is left as an outline.
        /// </summary>
        void DrawStats(float x)
        {
            const float Low = 0.7f, High = 1.35f, Rh = 32f;
            float top = Bottom - RobotStats.Names.Length * Rh - 26f, bx = x + 92f, bw = RightW - 92f - 116f;
            Ui.Fill(new Rect(x, top - 10f, RightW, 2f), Pal.Dark);
            float At(float v) => bw * Mathf.Clamp01((v - Low) / (High - Low));
            for (int i = 0; i < RobotStats.Names.Length; i++)
            {
                float a = now[i], b = next[i], y = top + i * Rh;
                var bar = new Rect(bx, y + 8f, bw, 14f);
                Ui.Text(new Rect(x, y, 90f, 30f), RobotStats.Names[i], 17, Pal.Mid, TextAnchor.MiddleLeft);
                Ui.Fill(bar, new Color(0.33f, 0f, 0f, 0.45f));
                float from = At(Mathf.Min(a, b)), to = At(Mathf.Max(a, b));
                Ui.Fill(new Rect(bar.x, bar.y, from, bar.height), Pal.Mid);
                if (to - from > 0.5f)
                {
                    var part = new Rect(bar.x + from, bar.y, to - from, bar.height);
                    if (b > a) Ui.Fill(part, Blink(3f) ? Pal.Bright : Pal.Mid);
                    else { Ui.Fill(part, Pal.Black); Ui.Frame(part, Pal.Mid, 1f); }
                }
                Ui.Fill(new Rect(bar.x + At(1f) - 1f, bar.y - 3f, 2f, bar.height + 6f), Pal.Bright);
                Ui.Text(new Rect(bar.xMax + 6f, y, 44f, 30f), Mathf.RoundToInt(b * 100f).ToString(), 20, Pal.Bright, TextAnchor.MiddleRight);
                float d = (b - a) * 100f;
                if (Mathf.Abs(d) >= 0.05f) Ui.Text(new Rect(bar.xMax + 52f, y, 64f, 30f), Signed(d), 17, d > 0f ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
            }
            float c = (next.Clear - now.Clear) * 100f;
            Ui.Text(new Rect(x, Bottom - 22f, RightW, 22f), "HEAD CLEARS AT " + Mathf.RoundToInt(next.Clear * 100f) + "%" + (Mathf.Abs(c) >= 0.05f ? "   " + Signed(c) : ""), 14, Pal.Mid, TextAnchor.MiddleLeft);
        }

        static string Signed(float v) => (v > 0f ? "+" : "-") + Mathf.Abs(v).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

        void DrawHints(float W)
        {
            bool pad = Gamepad.current != null;
            string s = Naming ? (pad ? "UP / DOWN  LETTER    X  KEEP    CIRCLE  CANCEL    SQUARE  RUB OUT" : "TYPE    ENTER  KEEP    ESC  CANCEL")
                     : pad ? "D-PAD  SLOT    L1 / R1  PART    X  FIT    CIRCLE  BACK    RIGHT STICK  TURN    SELECT  SIDES"
                           : "UP / DOWN  SLOT    LEFT / RIGHT  PART    ENTER  FIT    ESC  BACK    Q / E OR DRAG  TURN    TAB  SIDES";
            Ui.Fill(new Rect(0, Ui.Height - 40f, W, 2f), Pal.Dark);
            Ui.Text(new Rect(0, Ui.Height - 36f, W, 30f), s, 16, Pal.Mid);
        }
    }
}
