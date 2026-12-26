using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ScrapJockey
{
    /// <summary>
    /// The workshop (RSB-T35): the pilot's own robot on a stand, its slots down the left as Robot Studio groups them, whose
    /// part could go in the picked one on the right, and what that would do to its stats. Moving along the parts tries each
    /// one on; confirming fits it, if it has been won, or repairs it if it's already on and dented. It's also given its role
    /// here (RSB-T84). Everything is saved as it's fitted. Game ticks it and Hud draws it.
    /// Its other side (RSB-T46) lists the opponents designed here or in Robot Studio, and changes one the same way, with
    /// every fighter's parts, moves, special and quirk to hand.
    /// </summary>
    public sealed class WorkshopScreen : MonoBehaviour
    {
        public static WorkshopScreen I { get; private set; }

        enum Act { None, Random, Stock, Rename, Sides, Leave, New, Fight, Mend, Tune }
        /// <summary>The pilot's robot; the opponents; who a new one starts from; and one opponent being changed.</summary>
        enum Page { Mine, List, Start, Edit }

        sealed class Row
        {
            public string Slot;       // null for anything but a part
            public string Label;
            public Act Act;
            public Trait Trait;
            public int Stat;          // which one a Tune row works on (RSB-T85)
            public bool Role;         // the job the jockey's own robot is given
            public RobotFile File;    // an opponent in the list
            public string Fighter;    // someone to start from; "" is a random one
            public string Value;      // what's written on the right
            public bool Heading => !Role && Slot == null && Act == Act.None && Trait == Trait.None && File == null && Fighter == null;
            public bool Choice => Role || Slot != null || Trait != Trait.None;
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

        const float RowH = 21f, Top = 82f, ListTop = 110f, Bottom = 660f, LeftX = 24f, LeftW = 300f, RightW = 372f, TurnSpeed = 110f, IdleTurn = 14f;
        static readonly Vector3 Stand = new Vector3(400f, 0f, 0f);     // well away from the ring
        const string Letters = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-";

        readonly List<Row> rows = new List<Row>();
        readonly List<Piece> pieces = new List<Piece>();
        List<string> donors = new List<string>();
        int row, donor, scroll;
        bool pairs = true, leaving, open;
        Page page;
        // The opponent on the stand while it's changed. Robot Studio changes one through the same thing.
        EditSession session;
        RobotPlan rolled;             // the random one on offer
        RobotDef foe;                 // the opponent on the stand, as it would fight
        float hard, hardWas;          // how hard it is, with what's being tried on and without
        string about = "";            // and who on the ladder that's like
        int deed;                     // which button on the right
        bool sure;                    // asked whether to delete it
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

        void Awake()
        {
            I = this;
            session = new EditSession(RobotFiles.Store);
        }

        void OnDestroy() => Close();

        /// <summary>The opponent the pilot has asked to box; Game starts the bout.</summary>
        public RobotDef Bout { get; private set; }
        /// <summary>The name of the opponent the list is on, to come back to.</summary>
        public string Subject => page == Page.Edit ? session.Plan.name : rows.Count > 0 ? Now.File?.Name : null;
        bool Designing => page != Page.Mine;
        RobotPlan Plan => page == Page.Edit ? session.Plan : Garage.Robot;
        int NameMost => page == Page.Edit ? RobotStore.MaxName : Garage.NameLength;
        bool Owns(string slot, string fighter) => page == Page.Edit || slot == null || Garage.Owns(slot, fighter);

        Row Now => rows[row];
        string Candidate => Now.Choice && donor < donors.Count ? donors[donor] : null;
        float StageX => LeftX + LeftW + 12f;
        Rect StageRect => new Rect(StageX, Top - 6f, Mathf.Max(120f, Ui.Width - 24f - RightW - 12f - StageX), Bottom - Top + 6f);

        // ---------------------------------------------------------------- in and out

        /// <param name="opponents">Opens on the opponents, at the one called at.</param>
        public void Open(bool opponents = false, string at = null)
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
            Bout = null;
            Go(opponents ? Page.List : Page.Mine, at);
        }

        void Go(Page to, string keep = null)
        {
            page = to;
            scroll = deed = 0;
            sure = false;
            noteUntil = 0f;
            if (to == Page.List) RobotFiles.Refresh();
            if (to == Page.Start) Roll();
            BuildRows(keep);
        }

        void SwitchTo(bool opponents)
        {
            if (opponents == Designing) return;
            AudioHub.I.Play(Sfx.Select);
            Go(opponents ? Page.List : Page.Mine);
        }

        void Roll() => rolled = session.StartOf(n => Random.Range(0, n));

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
            if (page == Page.List) ListRows();
            else if (page == Page.Start) StartRows();
            else RobotRows();
            int at = keep == null ? -1 : rows.FindIndex(r => keep == (r.Slot ?? r.File?.Name));
            if (at < 0 && keep == "sides") at = rows.FindIndex(r => r.Act == Act.Sides);
            if (at < 0 && page == Page.List) at = rows.FindIndex(r => r.File != null);
            Pick(at >= 0 ? at : rows.FindIndex(r => !r.Heading && (page != Page.Mine || r.Slot != null)));
        }

        void ListRows()
        {
            rows.Add(new Row { Label = "YOUR OPPONENTS" });
            rows.Add(new Row { Act = Act.New, Label = "NEW OPPONENT" });
            foreach (RobotFile f in RobotFiles.All)
                rows.Add(new Row { File = f, Label = f.Name, Value = f.Plan == null ? "DAMAGED" : Readout.Grade(Readout.Of(f.Plan).Difficulty) });
            rows.Add(new Row { Act = Act.Leave, Label = "DONE" });
        }

        void StartRows()
        {
            rows.Add(new Row { Label = "START FROM" });
            rows.Add(new Row { Fighter = "", Label = "A RANDOM ONE" });
            foreach (RobotDef d in Roster.All) rows.Add(new Row { Fighter = d.Name, Label = d.Name, Value = Readout.Grade(Designs.Difficulty(d)) });
            rows.Add(new Row { Act = Act.Leave, Label = "BACK TO THE LIST" });
        }

        void RobotRows()
        {
            bool foes = page == Page.Edit;
            if (foes)
            {
                rows.Add(new Row { Label = "HOW IT FIGHTS  (FROM " + session.Plan.@base + ")" });
                rows.Add(new Row { Act = Act.Rename, Label = "NAME" });
                foreach (Trait t in Traits.All) rows.Add(new Row { Trait = t, Label = Traits.LabelOf(t) });
            }
            else
            {
                rows.Add(new Row { Label = "KEEPING IT" });
                rows.Add(new Row { Role = true, Label = "ROLE" });
                rows.Add(new Row { Act = Act.Mend, Label = "REPAIR ALL" });
                rows.Add(new Row { Label = "TUNING IT" });
                for (int i = 0; i < Tuning.Count; i++) rows.Add(new Row { Act = Act.Tune, Stat = i, Label = Tuning.NameOf(i) });
            }
            foreach (var g in Slots.Groups)
            {
                rows.Add(new Row { Label = g.Name.ToUpperInvariant() });
                foreach (string stem in g.Stems)
                {
                    bool two = Slots.Paired(stem);
                    if (!two) rows.Add(new Row { Slot = stem, Label = Slots.LabelOf(stem).ToUpperInvariant() });
                    else if (pairs) rows.Add(new Row { Slot = stem + "1", Label = Slots.LabelOf(stem).ToUpperInvariant() });
                    else
                        foreach (string s in new[] { "1", "0" }) rows.Add(new Row { Slot = stem + s, Label = Workshop.LabelOf(stem + s).ToUpperInvariant() });
                }
            }
            rows.Add(new Row { Label = foes ? "WHOLE ROBOT" : "WHOLE SCRAPPER" });
            rows.Add(new Row { Act = Act.Sides, Label = "BOTH SIDES AT ONCE  " + (pairs ? "ON" : "OFF") });
            rows.Add(new Row { Act = Act.Random, Label = foes ? "RANDOM PARTS" : "RANDOMISE" });
            rows.Add(new Row { Act = Act.Stock, Label = foes ? "BACK TO " + session.Plan.@base + "'S PARTS" : "PUT BACK STOCK" });
            if (foes) rows.Add(new Row { Act = Act.Fight, Label = "FIGHT IT" });
            else rows.Add(new Row { Act = Act.Rename, Label = "RENAME" });
            rows.Add(new Row { Act = Act.Leave, Label = "DONE" });
        }

        /// <summary>What could go in a row: whose part or way of fighting it is, or a temper's step as a number.</summary>
        List<string> ChoicesFor(Row r)
        {
            if (r.Role) return Roles.All;
            if (r.Slot == null) return Traits.ChoicesFor(r.Trait);
            List<string> list = Slots.DonorsFor(r.Slot);
            // Any of an opponent's parts can be left off, as in Robot Studio. The pilot's own robot has to box.
            if (page == Page.Edit && list[0] != "") list.Insert(0, "");
            return list;
        }

        /// <summary>What's in a row now.</summary>
        string Fitted(Row r) => r.Role ? Garage.Role : r.Slot != null ? Slots.On(Plan, r.Slot) : Traits.On(Plan, r.Trait);

        /// <summary>The robot with something else in a row.</summary>
        RobotPlan With(Row r, string choice) => r.Slot != null ? Slots.With(Plan, r.Slot, pairs, choice) : Traits.With(Plan, r.Trait, choice);

        /// <summary>What a choice is called in its row.</summary>
        static string NameOf(Row r, string choice) => r.Role ? choice : r.Slot == null ? Traits.NameOf(r.Trait, choice) : choice == "" ? "NONE" : choice;

        void Pick(int i)
        {
            row = Mathf.Clamp(i, 0, rows.Count - 1);
            deed = 0;
            sure = false;
            donors = ChoicesFor(Now);
            donor = Mathf.Max(0, donors.IndexOf(Fitted(Now)));
            // Keep it, and the heading over it, in sight.
            int shown = Shown, first = row > 0 && rows[row - 1].Heading ? row - 1 : row;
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
            if (page == Page.List || page == Page.Start)
            {
                RobotPlan on = Now.File != null ? Now.File.Plan : Now.Fighter == "" ? rolled : Now.Fighter != null ? new RobotPlan { name = Now.Fighter, @base = Now.Fighter } : null;
                Readout it = Readout.Of(on);
                foe = it?.Def;
                Show(on);
                if (it == null) return;
                now = next = it.Stats;
                hard = hardWas = it.Difficulty;
                about = it.About;
                return;
            }
            RobotPlan plan = Plan;
            if (page == Page.Mine && (Now.Role || Now.Act == Act.Mend || Now.Act == Act.Tune || Repairable))
            {
                now = Garage.Stats;
                next = Now.Act == Act.Tune ? Garage.StatsTuned(Now.Stat) : Now.Role ? Garage.StatsOf(plan, Candidate) : Repairable ? Garage.StatsWithout(Now.Slot) : Garage.StatsOf(plan, Garage.Role, true);
                if (Now.Slot != null) Garage.Seen(Now.Slot, Candidate);
                Show(plan);
                return;
            }
            if (Candidate != null)
            {
                if (Candidate != Fitted(Now)) plan = With(Now, Candidate);
                if (page == Page.Mine) Garage.Seen(Now.Slot, Candidate);
            }
            else if (Now.Act == Act.Stock) plan = Stripped();
            now = page == Page.Mine ? Garage.Stats : PartStats.Of(Plan);
            next = page == Page.Mine ? Garage.StatsOf(plan, Garage.Role) : PartStats.Of(plan);
            if (page == Page.Edit)
            {
                Readout it = Readout.Of(plan);
                foe = it.Def;
                hard = it.Difficulty;
                about = it.About;
                hardWas = Readout.Of(session.Plan).Difficulty;
            }
            Show(plan);
        }

        /// <summary>The list is on the part that's fitted, and it's dented: confirming repairs it.</summary>
        bool Repairable => page == Page.Mine && Now.Slot != null && Candidate == Fitted(Now) && Candidate != "" && Garage.DentsOn(Now.Slot) > 0;

        /// <summary>Repairs a slot, or everything for null.</summary>
        void Mend(string slot)
        {
            int due = slot == null ? Garage.RepairCost : Garage.DentsOn(slot), cost = Garage.Repair(slot);
            AudioHub.I.Play(cost > 0 ? Sfx.Clink : Sfx.Back);
            Say(due == 0 ? "NOTHING TO REPAIR" : cost == 0 ? "NO SCRAP. ANY BOUT PAYS" : cost < due ? "REPAIRED AS FAR AS THE SCRAP WENT" : "GOOD AS NEW");
            Look();
        }

        /// <summary>Buys the next level of the stat the list is on (RSB-T85).</summary>
        void TuneIt()
        {
            int cost = Garage.TuneCost(Now.Stat);
            bool done = Garage.Tune(Now.Stat);
            AudioHub.I.Play(done ? Sfx.Ready : Sfx.Back, 0.7f);
            Say(done ? "TUNED" : cost == 0 ? "AS GOOD AS IT GETS" : (cost - Garage.Scrap) + " SCRAP SHORT");
            Look();
        }

        /// <summary>The robot back in its base's own parts.</summary>
        RobotPlan Stripped() => EditSession.Stock(Plan);

        void Say(string text)
        {
            note = text;
            noteUntil = Time.unscaledTime + 2.2f;
        }

        // ---------------------------------------------------------------- doing things

        void Confirm()
        {
            if (Now.Choice) FitIt();
            else if (Deeds.Length > 0) DoDeed();
            else Do(Now.Act);
        }

        // The buttons on the right for whoever the list is on.
        static readonly string[] Usual = { "FIGHT", "EDIT", "COPY", "DELETE" }, Damaged = { "DELETE" }, Sure = { "NO, KEEP IT", "YES, DELETE IT" },
                                 Begin = { "START FROM THIS ONE" }, Again = { "START FROM THIS ONE", "ROLL AGAIN" }, None = { };
        string[] Deeds => Now.File != null ? (sure ? Sure : Now.File.Plan == null ? Damaged : Usual) : Now.Fighter == null ? None : Now.Fighter == "" ? Again : Begin;

        void DoDeed()
        {
            string what = Deeds[deed];
            RobotFile f = Now.File;
            AudioHub.I.Play(Sfx.Select);
            if (what == "FIGHT") Box(f.Plan);
            else if (what == "EDIT") Edit(f.Plan, f.Name);
            else if (what == "COPY")
            {
                string problem = RobotFiles.Store.Copy(f, out string name);
                BuildRows(problem == null ? name : f.Name);
                Say(problem ?? "COPIED TO " + name);
            }
            else if (what == "DELETE")
            {
                sure = true;
                deed = 0;
            }
            else if (what == Sure[0]) Pick(row);
            else if (what == Sure[1])
            {
                int at = row;
                string problem = RobotFiles.Store.Delete(f);
                BuildRows(null);
                if (RobotFiles.All.Count > 0) Pick(Mathf.Min(at, RobotFiles.All.Count + 1));
                Say(problem ?? f.Name + " IS GONE");
            }
            else if (what == Again[1])
            {
                Roll();
                Look();
            }
            else
            {
                session.Open(Now.Fighter == "" ? rolled : session.StartOf(Now.Fighter), null);
                if (session.Save(false, out string problem) != EditSession.Outcome.Saved) { Say(problem); return; }
                Go(Page.Edit);
            }
        }

        void Edit(RobotPlan plan, string file)
        {
            session.Open(plan, file);
            Go(Page.Edit);
        }

        void Box(RobotPlan plan)
        {
            Bout = Designs.Make(plan);
            leaving = Bout != null;
        }

        /// <summary>Saves the opponent as it has just been changed, and shows it.</summary>
        void Keep(string say)
        {
            session.Save(false, out string problem);
            Say(problem ?? say);
            Look();
        }

        /// <summary>A step back or forward for an opponent.</summary>
        void Rewind(bool back)
        {
            string what = back ? session.Undo() : session.Redo();
            AudioHub.I.Play(what == null ? Sfx.Back : Sfx.Clink);
            if (what == null) { Say(back ? "NOTHING TO UNDO" : "NOTHING TO REDO"); return; }
            // Another robot has taken the name this step would put back.
            if (session.Save(false, out string problem) == EditSession.Outcome.Exists) what = back ? session.Redo() : session.Undo();
            Pick(row);
            Say(problem ?? (back ? "UNDID " : "REDID ") + what);
        }

        void Leave()
        {
            if (page == Page.Edit) Go(Page.List, session.File ?? session.Plan.name);
            else if (page == Page.Start) Go(Page.List);
            else leaving = true;
        }

        void FitIt()
        {
            if (Candidate == null) return;
            if (page == Page.Edit)
            {
                AudioHub.I.Play(Sfx.Clink);
                if (Now.Slot != null) session.SetPart(Now.Slot, pairs, Candidate);
                else session.SetTrait(Now.Trait, Candidate);
                Keep(Candidate == "" ? "TAKEN OFF" : Now.Slot != null ? "FITTED" : "SET");
                return;
            }
            if (Now.Role)
            {
                AudioHub.I.Play(Sfx.Clink);
                Garage.Assign(Candidate);
                Say("THAT'S ITS JOB NOW");
                Look();
                return;
            }
            if (Repairable) { Mend(Now.Slot); return; }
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
            if (act == Act.Mend) { Mend(null); return; }
            if (act == Act.Tune) { TuneIt(); return; }
            AudioHub.I.Play(act == Act.Random || act == Act.Stock ? Sfx.Clink : Sfx.Select);
            switch (act)
            {
                case Act.Random when page == Page.Edit:
                    session.Mix(pairs, n => Random.Range(0, n));
                    Keep("BUILT FROM ANYTHING");
                    break;
                case Act.Stock when page == Page.Edit:
                    session.ResetParts();
                    Keep("BACK TO " + session.Plan.@base + "'S PARTS");
                    break;
                case Act.New: Go(Page.Start); break;
                case Act.Fight: Box(session.Plan); break;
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
                case Act.Leave: Leave(); break;
            }
        }

        /// <summary>One part for both sides, or a left and a right of their own.</summary>
        void Sides(bool fromRow)
        {
            string keep = fromRow ? "sides" : Now.Slot;
            pairs = !pairs;
            if (keep != null && pairs && keep.EndsWith("0")) keep = PartStats.StemOf(keep) + "1";
            Trait way = Now.Trait;
            BuildRows(keep);
            if (way != Trait.None) Pick(rows.FindIndex(r => r.Trait == way));
        }

        // ---------------------------------------------------------------- the name

        void StartNaming()
        {
            letters = new StringBuilder(Plan.name);
            cursor = letters.Length;
            if (Keyboard.current != null) Keyboard.current.onTextInput += Typed;
        }

        void StopNaming(bool keep)
        {
            if (letters == null) return;
            if (keep && page == Page.Edit)
            {
                // A name that won't do as a file's is said, and stays up to be put right.
                string was = session.Plan.name, problem = session.Rename(letters.ToString());
                if (problem == null && session.Save(false, out problem) != EditSession.Outcome.Saved && session.Plan.name != was) session.Undo();
                if (problem != null && session.Plan.name == was) { Say(problem); return; }
                if (problem != null) Say(problem);
            }
            else if (keep) Garage.Rename(letters.ToString());
            if (Keyboard.current != null) Keyboard.current.onTextInput -= Typed;
            letters = null;
            heldWas = Held();
        }

        void Typed(char c)
        {
            c = char.ToUpperInvariant(c);
            if (letters == null || Letters.IndexOf(c) < 0 || letters.Length >= NameMost) return;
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
                if (letters.Length >= NameMost) return;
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
            Keyboard kb = Keyboard.current;
            if ((kb != null && kb.digit1Key.wasPressedThisFrame) || (pad != null && pad.leftTrigger.wasPressedThisFrame)) { SwitchTo(false); return false; }
            if ((kb != null && kb.digit2Key.wasPressedThisFrame) || (pad != null && pad.rightTrigger.wasPressedThisFrame)) { SwitchTo(true); return false; }
            if (page == Page.Edit)
            {
                bool back = (kb != null && kb.zKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
                if (back || (kb != null && kb.yKey.wasPressedThisFrame) || (pad != null && pad.leftStickButton.wasPressedThisFrame)) { Rewind(back); return false; }
            }
            if (move.y != 0) Step(-move.y);
            else if (move.x != 0 && Now.Choice)
            {
                AudioHub.I.Play(Sfx.Select, 0.5f);
                Try(donor + move.x);
            }
            else if (move.x != 0 && Deeds.Length > 1)
            {
                AudioHub.I.Play(Sfx.Select, 0.5f);
                deed = (deed + move.x + Deeds.Length) % Deeds.Length;
            }
            if (gi.Skip && (page == Page.Mine || page == Page.Edit))
            {
                AudioHub.I.Play(Sfx.Select);
                Sides(false);
            }
            if (gi.Confirm) Confirm();
            else if (gi.Back)
            {
                AudioHub.I.Play(Sfx.Back);
                // Back first puts down a part that's only being tried on.
                if (sure || (Candidate != null && Candidate != Fitted(Now))) Pick(row);
                else Leave();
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
            if (d == null)
            {
                foreach (Piece p0 in pieces) { p0.Go.SetActive(false); p0.Spec = null; }     // an empty stand
                return;
            }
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
            bool locked = Candidate != null && !Owns(Now.Slot, Candidate);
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
            string count = Designing ? (RobotFiles.ReadOnly ? "NOTHING SAVED" : RobotFiles.Store.FolderProblem != null ? RobotFiles.Store.FolderProblem.ToUpperInvariant() : "OPPONENTS  " + RobotFiles.All.Count)
                         : Garage.Unlocked ? "ALL PARTS OPEN, NOTHING SAVED" : "SCRAP  " + Garage.Scrap + "     PARTS WON  " + Garage.Owned + " / " + Garage.Winnable;
            Ui.Text(new Rect(W - 424f, 14f, 400f, 40f), count, 18, Pal.Mid, TextAnchor.MiddleRight);
            DrawName(st);

            // A click can change the page under everything drawn after it, so that waits for the next pass.
            if (DrawTabs(e, click)) return;
            Page was = page;
            DrawRows(e, click);
            if (page != was || leaving) return;
            float x = W - 24f - RightW;
            if (Now.Choice) DrawParts(e, x, pointing, click);
            else if (Deeds.Length > 0) DrawFoe(e, x, pointing, click);
            else DrawAct(x);
            if (page != was || leaving) return;
            if (page == Page.Mine || page == Page.Edit || foe != null) DrawStats(x);
            DrawHints(W);

            if (Naming) return;
            if (click && st.Contains(e.mousePosition)) { dragging = true; e.Use(); }
            else if (e.type == EventType.MouseDrag && dragging) { yaw -= e.delta.x * 0.5f; e.Use(); }
            else if (e.rawType == EventType.MouseUp) dragging = false;
        }

        /// <summary>The screen's two sides. True when a click changed over.</summary>
        bool DrawTabs(Event e, bool click)
        {
            for (int i = 0; i < 2; i++)
            {
                var r = new Rect(LeftX + i * (LeftW * 0.5f + 2f), 68f, LeftW * 0.5f - 2f, 26f);
                bool on = Designing == (i == 1);
                Ui.Fill(r, on ? new Color(0.33f, 0f, 0f, 0.8f) : Pal.Black);
                Ui.Frame(r, on ? Pal.Bright : Pal.Dark, on ? 2f : 1f);
                Ui.Text(r, i == 0 ? "MY SCRAPPER" : "OPPONENTS", 17, on ? Pal.Bright : Pal.Mid);
                if (on || !click || !r.Contains(e.mousePosition)) continue;
                e.Use();
                SwitchTo(i == 1);
                return true;
            }
            return false;
        }

        void DrawName(Rect st)
        {
            var r = new Rect(st.x - 60f, 8f, st.width + 120f, 50f);
            if (!Naming)
            {
                Ui.Text(r, page == Page.Mine || page == Page.Edit ? Plan.name : Now.File != null ? Now.Label : foe != null ? foe.Name : "", 36, Pal.Bright);
                return;
            }
            // A cell for each letter, so the one being changed can be marked.
            float cell = Mathf.Min(26f, st.width / NameMost), x = r.center.x - cell * NameMost * 0.5f;
            for (int i = 0; i < NameMost; i++)
            {
                var c = new Rect(x + i * cell, r.y, cell, 44f);
                bool at = i == cursor || (i == NameMost - 1 && cursor == NameMost);
                Ui.Fill(new Rect(c.x + 2f, c.yMax, cell - 4f, 3f), at && Blink(2.5f) ? Pal.Bright : Pal.Dark);
                if (i < letters.Length) Ui.Text(c, letters[i].ToString(), 36, at ? Pal.Bright : Pal.Mid);
            }
        }

        static int Shown => Mathf.FloorToInt((Bottom - ListTop) / RowH);

        void DrawRows(Event e, bool click)
        {
            int shown = Shown, hit = -1;
            for (int i = scroll; i < Mathf.Min(rows.Count, scroll + shown); i++)
            {
                Row w = rows[i];
                var r = new Rect(LeftX, ListTop + (i - scroll) * RowH, LeftW, RowH);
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
                    string from = Fitted(w);
                    bool swapped = from != "" && from != Plan.@base;
                    int dents = page == Page.Mine && from != "" ? Garage.DentsOn(w.Slot) : 0;
                    Ui.Text(inside, (page == Page.Mine && HasNews(w.Slot) ? "NEW  " : "") + (dents > 0 ? Condition.PercentOf(dents) + "%  " : "") + (from == "" ? "NONE" : from), 14, sel || swapped ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
                }
                else if (w.Trait != Trait.None)
                {
                    string has = Fitted(w);
                    bool changed = has != Traits.Own(Plan, w.Trait);
                    Ui.Text(inside, NameOf(w, has), 14, sel || changed ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
                }
                else if (w.Role) Ui.Text(inside, Garage.Role, 14, sel || Garage.Role != Roles.AllRounder ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
                else if (w.Act == Act.Mend)
                {
                    int cost = Garage.RepairCost;
                    Ui.Text(inside, cost == 0 ? "GOOD AS NEW" : cost + " SCRAP", 14, sel || cost > 0 ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
                }
                else if (w.Act == Act.Tune)
                {
                    // A pip for each level.
                    int level = Garage.LevelOf(w.Stat), cost = Garage.TuneCost(w.Stat);
                    Ui.Segments(new Rect(inside.x + 118f, inside.y + 5f, 74f, 11f), level / (float)Tuning.MostLevel, Tuning.MostLevel, sel ? Pal.Bright : Pal.Mid, Pal.Dark);
                    Ui.Text(inside, cost == 0 ? "DONE" : cost + " SCRAP", 14, sel || cost > 0 && cost <= Garage.Scrap ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
                }
                else if (w.Value != null) Ui.Text(inside, w.Value, 14, sel ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
                if (click && r.Contains(e.mousePosition)) hit = i;
            }
            if (scroll > 0) Ui.Text(new Rect(LeftX, ListTop - 14f, LeftW, 14f), "MORE ABOVE", 12, Pal.Mid, TextAnchor.MiddleRight);
            if (scroll + shown < rows.Count) Ui.Text(new Rect(LeftX, Bottom - 2f, LeftW, 14f), "MORE BELOW", 12, Pal.Mid, TextAnchor.MiddleRight);
            if (e.type == EventType.ScrollWheel && !Naming && new Rect(LeftX, ListTop, LeftW, Bottom - ListTop).Contains(e.mousePosition))
            {
                scroll = Mathf.Clamp(scroll + (e.delta.y > 0f ? 2 : -2), 0, Mathf.Max(0, rows.Count - shown));
                e.Use();
            }
            if (hit < 0) return;
            e.Use();
            Act act = rows[hit].Act;
            bool again = hit == row;        // a first click on a stat only looks at it: tuning costs scrap
            if (act == Act.None || act == Act.Tune && !again) AudioHub.I.Play(Sfx.Select, 0.5f);
            Pick(hit);
            if (act != Act.None && (act != Act.Tune || again)) Do(act);
        }

        static bool HasNews(string slot)
        {
            if (!Garage.HasNews) return false;
            foreach (RobotDef d in Roster.All) if (Garage.IsNew(slot, d.Name)) return true;
            return false;
        }

        /// <summary>Breaks a line at a space so it fits the right-hand column.</summary>
        static string Wrap(string text, int most)
        {
            var s = new StringBuilder();
            int n = 0;
            foreach (string word in text.Split(' '))
            {
                if (n > 0 && n + 1 + word.Length > most) { s.Append('\n'); n = 0; }
                else if (n > 0) { s.Append(' '); n++; }
                s.Append(word);
                n += word.Length;
            }
            return s.ToString();
        }

        /// <summary>Someone in the opponents' lists: how it fights, how hard it is, and what can be done with it.</summary>
        void DrawFoe(Event e, float x, bool pointing, bool click)
        {
            Ui.Text(new Rect(x, Top - 8f, RightW, 34f), Now.Fighter == "" ? "A RANDOM ONE" : Now.Label, 28, Pal.Bright, TextAnchor.MiddleLeft);
            float y = Top + 30f;
            void Part(string title, string line, string more)
            {
                line = Wrap(line, 42);
                Ui.Text(new Rect(x, y, RightW, 20f), title, 16, Pal.Bright, TextAnchor.MiddleLeft);
                Ui.Text(new Rect(x, y + 20f, RightW, 40f), line, 14, Pal.Mid, TextAnchor.UpperLeft);
                y += line.IndexOf('\n') >= 0 ? 58f : 40f;
                if (more != null) { Ui.Text(new Rect(x, y - 2f, RightW, 18f), more, 14, Pal.Bright, TextAnchor.MiddleLeft); y += 18f; }
                y += 6f;
            }
            if (foe == null) Part("IT CAN'T BE USED", Now.File.Problem + ".", null);
            else
            {
                Moveset m = Movesets.Of(foe);
                Part("MOVES", m.Summary, null);
                Part("SPECIAL  " + m.Special.Name, Designs.SpecialLine(foe.SpecialStyle ?? foe.Style), "ANSWER  " + Designs.AnswerOf(m.Special));
                Part("QUIRK  " + m.Quirk.Name, Designs.QuirkLine(foe.QuirkStyle ?? foe.Style), null);
            }
            Ui.Text(new Rect(x, 318f, RightW, 20f), sure ? "DELETE " + Now.Label + " FOR GOOD?" : Time.unscaledTime < noteUntil ? note.ToUpperInvariant() : "", 15, Pal.Bright, TextAnchor.MiddleLeft);
            string[] deeds = Deeds;
            int over = -1;
            for (int i = 0; i < deeds.Length; i++)
            {
                var r = new Rect(x, 342f + i * 29f, RightW, 26f);
                bool sel = i == deed;
                if (sel) Ui.Fill(r, new Color(0.33f, 0f, 0f, 0.8f));
                Ui.Frame(r, sel ? Pal.Bright : Pal.Dark, sel ? 2f : 1f);
                Ui.Text(r, deeds[i], 17, sel ? Pal.Bright : Pal.Mid);
                if (!r.Contains(e.mousePosition)) continue;
                if (pointing || click) over = i;
            }
            if (over < 0) return;
            deed = over;
            if (!click) return;
            e.Use();
            DoDeed();
        }

        /// <summary>Whose parts could go in the slot, and which of them have been won. An opponent's ways of fighting are chosen the same way.</summary>
        void DrawParts(Event e, float x, bool pointing, bool click)
        {
            Ui.Text(new Rect(x, Top - 8f, RightW, 34f), Now.Label, 28, Pal.Bright, TextAnchor.MiddleLeft);
            Ui.Text(new Rect(x, Top + 24f, RightW, 20f), JobOf(Now).ToUpperInvariant(), 15, Pal.Mid, TextAnchor.MiddleLeft);
            string fitted = Fitted(Now);
            bool foes = page == Page.Edit;
            float top = Top + 50f, h = Mathf.Min(30f, (Now.Slot == null ? 240f : 270f) / Mathf.Max(1, donors.Count));
            int over = -1;
            bool pressed = false;
            for (int i = 0; i < donors.Count; i++)
            {
                string who = donors[i];
                var r = new Rect(x, top + i * h, RightW, h - 3f);
                bool sel = i == donor, owned = Owns(Now.Slot, who), on = who == fitted;
                if (sel) Ui.Fill(r, new Color(0.33f, 0f, 0f, owned ? 0.8f : 0.35f));
                Ui.Frame(r, sel ? Pal.Bright : Pal.Dark, sel ? 2f : 1f);
                if (on) Ui.Fill(new Rect(r.x + 8f, r.center.y - 4f, 8f, 8f), Pal.Bright);
                Color c = sel ? Pal.Bright : owned ? Pal.Mid : Pal.Dark;
                Ui.Text(new Rect(r.x + 26f, r.y, 200f, r.height), NameOf(Now, who), 17, c, TextAnchor.MiddleLeft);
                string tag = Now.Role ? (on ? "ITS ROLE" : "") : !foes && on && Garage.DentsOn(Now.Slot) > 0 ? "REPAIR  " + Garage.DentsOn(Now.Slot) + " SCRAP" : foes ? (Traits.IsTemper(Now.Trait) ? "" : Now.Trait > Trait.Moves ? who : who == Plan.@base ? "ITS OWN" : "")
                           : on ? "FITTED" : !owned ? "LOCKED" : Garage.IsNew(Now.Slot, who) ? "NEW" : who == Garage.Stock ? "STOCK" : who == "" ? "" : "OWNED";
                Ui.Text(new Rect(r.x, r.y, r.width - 10f, r.height), tag, 14, c, TextAnchor.MiddleRight);
                if (!r.Contains(e.mousePosition) || Naming) continue;
                if (click) { over = i; pressed = true; }
                else if (pointing) over = i;
            }
            // The words under the list: what just happened, or whose part this is.
            string line = "", more = "";
            if (Time.unscaledTime < noteUntil) line = note.ToUpperInvariant();
            else if (Now.Role) line = Roles.LineOf(Candidate).ToUpperInvariant();
            else if (Repairable)
            {
                line = "AT " + Condition.PercentOf(Garage.DentsOn(Now.Slot)) + "%. A DENTED PART DOES LESS OF ITS JOB";
                more = "ENTER  REPAIR IT";
            }
            else if (Now.Trait != Trait.None) Describe(Now, Candidate, out line, out more);
            else if (!string.IsNullOrEmpty(Candidate))
            {
                line = PartStats.CharacterLine(Candidate).ToUpperInvariant();
                if (!Owns(Now.Slot, Candidate)) more = "LOCKED. BEAT " + Candidate + " TO WIN ITS PARTS";
            }
            float y = top + donors.Count * h + 4f;
            line = Wrap(line, 39);
            Ui.Text(new Rect(x, y, RightW, 40f), line, 15, Pal.Bright, TextAnchor.UpperLeft);
            Ui.Text(new Rect(x, y + (line.IndexOf('\n') >= 0 ? 38f : 20f), RightW, 20f), more, 15, Pal.Mid, TextAnchor.MiddleLeft);

            if (over < 0) return;
            if (over != donor) Try(over);
            if (!pressed) return;
            e.Use();
            FitIt();
        }

        static string JobOf(Row r) => r.Role ? "How you mean to fight in it" : r.Slot != null ? PartStats.JobOf(PartStats.StemOf(r.Slot)) : Traits.JobOf(r.Trait);

        static void Describe(Row r, string choice, out string line, out string more)
        {
            line = Traits.LineOf(r.Trait, choice).ToUpperInvariant();
            more = Traits.AnswerTo(r.Trait, choice).ToUpperInvariant();
            if (more != "") more = "ANSWER  " + more;
        }

        void DrawAct(float x)
        {
            string[] says;
            switch (Now.Act)
            {
                case Act.New: says = new[] { "NEW OPPONENT", "Start from one of the ten fighters,", "or a random one, and change it." }; break;
                case Act.Fight: says = new[] { "FIGHT IT", "One bout, off the record.", "It wins you no parts." }; break;
                case Act.Random when page == Page.Edit: says = new[] { "RANDOM PARTS", "A new body from anybody's parts.", "How it fights stays." }; break;
                case Act.Stock when page == Page.Edit: says = new[] { "ITS OWN PARTS", "Every slot back to " + session.Plan.@base + "'s part.", "How it fights stays." }; break;
                case Act.Rename when page == Page.Edit: says = Naming ? new[] { "NAME", "Type it, or up and down for a letter", "and left and right to move along." }
                                                                      : new[] { "NAME", "What the announcer calls it, and", "what its file is called." }; break;
                case Act.Leave when page == Page.Start: says = new[] { "BACK", "Nothing has been made yet.", "" }; break;
                case Act.Leave when page == Page.List: says = new[] { "DONE", "Your opponents stay in the list.", "" }; break;
                case Act.Leave when page == Page.Edit: says = new[] { "DONE", "Back to the list. It's saved as you", "change it." }; break;
                case Act.Mend: says = new[] { "REPAIR ALL", Garage.RepairCost == 0 ? "There isn't a dent on it." : Garage.RepairCost + " scrap, and you have " + Garage.Scrap + ".", "Every purse is more than it breaks." }; break;
                case Act.Tune:
                    int due = Garage.TuneCost(Now.Stat);
                    says = new[] { Now.Label, Tuning.LineOf(Now.Stat), "Level " + Garage.LevelOf(Now.Stat) + " of " + Tuning.MostLevel + ".", due == 0 ? "As good as it gets." : "The next costs " + due + ". You have " + Garage.Scrap + ".", due == 0 ? "" : "ENTER  TUNE IT. It's kept for good." };
                    break;
                case Act.Random: says = new[] { "RANDOMISE", "A Scrapper thrown together from the", "parts you own." }; break;
                case Act.Stock: says = new[] { "STOCK", "Every slot back to " + Garage.Stock + "'s part.", "The parts you've won are kept." }; break;
                case Act.Rename: says = Naming ? new[] { "RENAME", "Type it, or up and down for a letter", "and left and right to move along." }
                                               : new[] { "RENAME", "What the announcer calls your Scrapper.", "Up to " + Garage.NameLength + " letters." }; break;
                case Act.Sides: says = new[] { "BOTH SIDES", pairs ? "Each part goes on left and right" : "Left and right are chosen", pairs ? "together." : "one at a time." }; break;
                default: says = new[] { "DONE", "Your Scrapper is saved as you build it.", "" }; break;
            }
            Ui.Text(new Rect(x, Top - 8f, RightW, 34f), says[0], 28, Pal.Bright, TextAnchor.MiddleLeft);
            for (int i = 1; i < says.Length; i++) Ui.Text(new Rect(x, Top + 10f + i * 24f, RightW, 24f), says[i], 17, Pal.Mid, TextAnchor.MiddleLeft);
            if (Time.unscaledTime < noteUntil) Ui.Text(new Rect(x, Top + 100f, RightW, 24f), note.ToUpperInvariant(), 16, Pal.Bright, TextAnchor.MiddleLeft);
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
            if (Designing)
            {
                // Punch-drunkenness is the pilot's: here the room goes to how hard it is.
                float up = hard - hardWas;
                Ui.Text(new Rect(x, Bottom - 24f, RightW, 24f), "DIFFICULTY " + Readout.Grade(hard) + "  " + about, 15, Pal.Bright, TextAnchor.MiddleLeft);
                if (Mathf.Abs(up) >= 0.05f) Ui.Text(new Rect(x, Bottom - 24f, RightW, 24f), Signed(up), 15, up > 0f ? Pal.Bright : Pal.Mid, TextAnchor.MiddleRight);
                return;
            }
            float c = (next.Clear - now.Clear) * 100f;
            Ui.Text(new Rect(x, Bottom - 22f, RightW, 22f), "RECOVERY " + Mathf.RoundToInt(next.Clear * 100f) + "%" + (Mathf.Abs(c) >= 0.05f ? "   " + Signed(c) : ""), 14, Pal.Mid, TextAnchor.MiddleLeft);
        }

        static string Signed(float v) => (v > 0f ? "+" : "-") + Mathf.Abs(v).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);

        void DrawHints(float W)
        {
            bool pad = Gamepad.current != null;
            string s = Naming ? (pad ? GameInput.Pad("UP / DOWN  LETTER    X  KEEP    CIRCLE  CANCEL    SQUARE  RUB OUT") : "TYPE    ENTER  KEEP    ESC  CANCEL")
                     : page == Page.List || page == Page.Start
                         ? (pad ? GameInput.Pad("D-PAD  CHOOSE    X  DO IT    CIRCLE  BACK    RIGHT STICK  TURN    L2 / R2  MINE / OPPONENTS")
                                : "UP / DOWN  WHO    LEFT / RIGHT  WHAT    ENTER  DO IT    ESC  BACK    Q / E OR DRAG  TURN    1 / 2  SIDE")
                     : page == Page.Edit
                         ? (pad ? GameInput.Pad("D-PAD  SLOT    L1 / R1  PART    X  FIT    CIRCLE  BACK    TRIANGLE / L3  UNDO / REDO    RIGHT STICK  TURN    SELECT  SIDES")
                                : "UP / DOWN  SLOT    LEFT / RIGHT  PART    ENTER  FIT    ESC  BACK    Z / Y  UNDO / REDO    Q / E OR DRAG  TURN    TAB  SIDES")
                     : pad ? GameInput.Pad("D-PAD  SLOT    L1 / R1  PART    X  FIT    CIRCLE  BACK    RIGHT STICK  TURN    SELECT  SIDES    L2 / R2  TAB")
                           : "UP / DOWN  SLOT    LEFT / RIGHT  PART    ENTER  FIT    ESC  BACK    Q / E OR DRAG  TURN    TAB  SIDES    1 / 2  MINE / OPPONENTS";
            Ui.Fill(new Rect(0, Ui.Height - 40f, W, 2f), Pal.Dark);
            Ui.Text(new Rect(0, Ui.Height - 36f, W, 30f), s, 16, Pal.Mid);
        }
    }
}
