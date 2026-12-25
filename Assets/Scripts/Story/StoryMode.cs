using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// Plays the story (RSB-T49): which scene comes next, the words as they're said, the log, the season page and the choice.
    /// Game ticks it in Mode.Story and does what it asks: a bout, the workshop, or back to the title. Between rounds of a
    /// story bout it also shows your corner. Drawing is in StoryPages.cs.
    /// Command line, for pictures, saving nothing: -story N starts at settlement N; -scene NAME plays one scene (its Id, or
    /// "season", or "corner"); -story-auto turns the pages itself and lets the bot box, "-story-auto scenes" goes past the
    /// bouts as won, and "-story-auto kept" does that and leaves the file shut.
    /// </summary>
    [DefaultExecutionOrder(-50)]      // reads its flags before Game asks
    public sealed partial class StoryMode : MonoBehaviour
    {
        public static StoryMode I { get; private set; }
        public enum Ask { None, Title, Bout, Workshop, Spar }

        /// <summary>Started from the command line for pictures: nothing at all is saved.</summary>
        public static bool Pictures { get; private set; }
        public static bool Auto { get; private set; }

        enum Page { Front, Scene, Season, Credits }

        struct Said { public string Who, Text; }

        const float LettersPerSecond = 44f, FadeTime = 0.55f, Cornered = 1f, CornerRest = 7.5f;

        StoryState state;
        Page page;
        readonly Queue<Scene> queue = new Queue<Scene>();
        Scene scene;
        int beat;
        Beat now;
        string[] lines = new string[0];     // now's words, broken to fit
        float letters, waited, fade, mouth, still, caption;
        int length, ticked;
        string captionText = "";
        bool fading, menuOpen, logOpen, sure;
        int menu, choice, logUp;
        readonly List<Said> log = new List<Said>();
        Action done;
        Ask ask;

        // from the command line
        int startAt = -1;
        string startScene;
        bool passBouts, autoKeeps;

        void Awake()
        {
            I = this;
            Pictures = Auto = false;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length ? args[i + 1] : "";
                if (args[i] == "-story") startAt = int.TryParse(next, out int n) ? Mathf.Clamp(n, 0, StoryScript.Season.Length + 1) : 0;
                if (args[i] == "-scene") startScene = next;
                if (args[i] == "-story-auto")
                {
                    Auto = true;
                    passBouts = next == "scenes" || next == "kept";
                    autoKeeps = next == "kept";
                }
            }
            if (Auto && startAt < 0 && startScene == null) startAt = 0;
            Pictures = startAt >= 0 || startScene != null;
        }

        // ---------------------------------------------------------------- in and out

        /// <summary>The settlement being fought or coming next.</summary>
        Settlement Matter => StoryScript.Season[Mathf.Clamp(state.at, 0, StoryScript.Season.Length - 1)];

        /// <summary>Whose robot is in the other corner, by its place on the roster.</summary>
        public int Fighter => Mathf.Max(0, Roster.IndexOf(Matter.Fighter));

        /// <summary>Everyone who stands with Nine once so many matters are settled.</summary>
        static List<Who> Friends(int settled)
        {
            var list = new List<Who> { Who.Ossian };
            for (int i = 0; i < settled && i < StoryScript.Season.Length; i++) list.AddRange(StoryScript.Season[i].Joins);
            return list;
        }

        /// <summary>Tau Ceti, a little bigger after every matter: a season brings it about a tenth nearer.</summary>
        float Star => 0.62f + 0.028f * (state != null ? state.at : 0);

        /// <summary>From the title: carries straight on into the opening if there's no story yet.</summary>
        public void Open()
        {
            ask = Ask.None;
            menuOpen = logOpen = sure = false;
            log.Clear();
            if (Pictures) { OpenPicture(); return; }
            state = StorySave.Load();
            if (state == null) { Begin(New()); return; }
            Front();
        }

        void OpenPicture()
        {
            int all = StoryScript.Season.Length;
            state = new StoryState { at = Mathf.Clamp(startAt - 1, 0, all), step = (int)(startAt >= 1 ? Step.Before : Step.Spar) };
            if (startAt > all) state.Step = Step.Ending;
            if (state.at >= 9) state.file = autoKeeps ? StoryScript.Kept : StoryScript.Opened;
            string name = startScene;
            startScene = null;
            if (name == null) { Resume(); return; }
            int owner = -1;
            Scene s = Find(name, ref owner);
            if (startAt < 0 && owner >= 0) state.at = owner;
            if (state.at >= 9 && state.file == "") state.file = autoKeeps ? StoryScript.Kept : StoryScript.Opened;
            if (name == "season") { Season(); return; }
            if (name == "corner") s = CornerScene(1);
            if (s == null)
            {
                Debug.LogError("[ScrapFighter] no scene called " + name + ". There are " + string.Join(", ", Names()) + ", season and corner");
                Season();
                return;
            }
            Play(Season, s);
        }

        static IEnumerable<(Scene scene, int owner)> All()
        {
            foreach (Scene s in StoryScript.Opening) yield return (s, 0);
            for (int i = 0; i < StoryScript.Season.Length; i++)
            {
                Settlement m = StoryScript.Season[i];
                foreach (Scene s in m.Before) yield return (s, i);
                foreach (Scene s in m.After) yield return (s, i);
                yield return (m.Lost, i);
                yield return (m.Appeal, i);
            }
            foreach (Scene s in new[] { StoryScript.FileOpened, StoryScript.FileKept }) yield return (s, 8);
            foreach (Scene s in new[] { StoryScript.EndOpened, StoryScript.EndKept, StoryScript.Last }) yield return (s, 10);
        }

        static Scene Find(string id, ref int owner)
        {
            foreach (var (s, i) in All()) if (string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase)) { owner = i; return s; }
            return null;
        }

        static List<string> Names()
        {
            var n = new List<string>();
            foreach (var (s, _) in All()) n.Add(s.Id);
            return n;
        }

        /// <summary>Back from the workshop.</summary>
        public void Return()
        {
            ask = Ask.None;
            menuOpen = logOpen = false;
            if (state == null) Open();
            else Season();
        }

        public void Close()
        {
            StoryStage.I.Close();
            StoryAudio.I.Quiet();
            scene = null;
            now = null;
            queue.Clear();
        }

        void Begin(StoryState s)
        {
            state = s;
            StorySave.Write(state);
            Resume();
        }

        void At(Step step)
        {
            state.Step = step;
            StorySave.Write(state);
        }

        /// <summary>Goes on from wherever the story has got to.</summary>
        void Resume()
        {
            switch (state.Step)
            {
                case Step.Spar:
                    if (Auto && passBouts) { Sparred(); break; }
                    page = Page.Scene;
                    scene = null;
                    now = null;
                    ask = Ask.Spar;
                    break;
                case Step.Opening: Play(() => { At(Step.Before); Resume(); }, StoryScript.Opening); break;
                case Step.Before: Play(() => { At(Step.Reading); Bout(); }, Matter.Before); break;
                // Left in the middle of a bout: the matter is read again, and it starts over.
                case Step.Reading: Play(Bout, state.losses > 0 ? Matter.Appeal : Matter.Before[Matter.Before.Length - 1]); break;
                case Step.Appeal: Season(); break;
                case Step.Lost: Play(() => { At(Step.Appeal); Season(); }, Matter.Lost); break;
                case Step.After: Play(Settled, Matter.After); break;
                case Step.Season: Season(); break;
                case Step.Ending:
                    Play(() => { At(Step.Done); Credits(); }, state.file == StoryScript.Opened ? StoryScript.EndOpened : StoryScript.EndKept, StoryScript.Last);
                    break;
                case Step.Done: Season(); break;
            }
        }

        void Bout()
        {
            if (Auto && passBouts) { BoutDone(true); Resume(); return; }
            ask = Ask.Bout;
        }

        /// <summary>A story from the beginning: gloves on first (RSB-T70), then the window and the Council.</summary>
        static StoryState New() => new StoryState { Step = Step.Spar };

        /// <summary>The practice is over, or was skipped.</summary>
        public void Sparred()
        {
            ask = Ask.None;
            menuOpen = logOpen = false;
            if (state == null) { Open(); return; }
            At(Step.Opening);
            Resume();
        }

        /// <summary>How the bout went. Game brings the story back with Carry.</summary>
        public void BoutDone(bool won)
        {
            if (state == null) return;
            if (!won) { state.losses++; state.appeals++; }
            At(won ? Step.After : Step.Lost);
        }

        public void Carry()
        {
            ask = Ask.None;
            menuOpen = logOpen = false;
            if (state == null) Open();
            else Resume();
        }

        void Settled()
        {
            state.at++;
            state.losses = 0;
            bool all = state.at >= StoryScript.Season.Length;
            At(all ? Step.Ending : Step.Season);
            Resume();
        }

        // ---------------------------------------------------------------- pages that aren't scenes

        static readonly Scene Backdrop = new Scene { Id = "", Place = Place.Window, Cast = new Who[0], Beats = new Beat[0] };

        void Still(Page p)
        {
            page = p;
            scene = null;
            now = null;
            queue.Clear();
            menu = 0;
            sure = false;
            still = 0f;
            fading = false;
            fade = 1f;
            StoryStage.I.Show(Backdrop, null, Star);
            StoryAudio.I.Room(Place.Window);
            StoryAudio.I.Tune(true);
        }

        void Front() => Still(Page.Front);
        void Season() => Still(Page.Season);
        void Credits() => Still(Page.Credits);

        string[] Items
        {
            get
            {
                if (menuOpen) return new[] { "RESUME", "WHAT WAS SAID", "SKIP THIS SCENE", "LEAVE TO TITLE" };
                if (page == Page.Front) return sure ? new[] { "KEEP MY STORY", "START AGAIN" } : new[] { "CONTINUE", "NEW STORY", "BACK" };
                if (page != Page.Season) return new string[0];
                if (state.Step == Step.Done) return new[] { "WORKSHOP", "TITLE" };
                return new[] { state.Step == Step.Appeal ? "APPEAL" : "NEXT MATTER", Garage.HasNews ? "WORKSHOP (NEW PARTS)" : "WORKSHOP", "TITLE" };
            }
        }

        void Pick(int i)
        {
            string[] items = Items;
            if (i < 0 || i >= items.Length) return;
            menu = i;
            string item = items[i];
            AudioHub.I.Play(Sfx.Select, 0.6f);
            if (item == "RESUME") menuOpen = false;
            else if (item == "WHAT WAS SAID") { menuOpen = false; OpenLog(); }
            else if (item == "SKIP THIS SCENE") { menuOpen = false; SkipScene(); }
            else if (item == "CONTINUE") Resume();
            else if (item == "NEW STORY") { sure = true; menu = 0; }
            else if (item == "KEEP MY STORY") { sure = false; menu = 0; }
            else if (item == "START AGAIN") Begin(New());
            else if (item == "APPEAL") { At(Step.Reading); Resume(); }
            else if (item == "NEXT MATTER") { At(Step.Before); Resume(); }
            else if (item.StartsWith("WORKSHOP")) ask = Ask.Workshop;
            else ask = Ask.Title;
        }

        // ---------------------------------------------------------------- scenes

        void Play(Action then, params Scene[] scenes)
        {
            queue.Clear();
            foreach (Scene s in scenes) queue.Enqueue(s);
            done = then;
            page = Page.Scene;
            NextScene();
        }

        void NextScene()
        {
            if (queue.Count == 0)
            {
                scene = null;
                now = null;
                Action then = done;
                done = null;
                then?.Invoke();
                return;
            }
            BeginScene(queue.Dequeue());
        }

        void BeginScene(Scene s)
        {
            scene = s;
            beat = -1;
            fading = false;
            fade = 1f;
            caption = 0f;
            captionText = "";
            StoryStage.I.Show(s, Friends(state.at), s.Id == "last" ? 1.6f : Star);
            StoryAudio.I.Room(s.Place);
            StoryAudio.I.Tune(s.Id == "opening" || s.Id == "6-names" || s.Id == "9-truth" || s.Id == "10-shop" || s.Id.StartsWith("end-") || s.Id == "last");
            NextBeat();
        }

        bool Counts(Beat b) => b.Only == null || b.Only == state.file;

        /// <summary>Does everything up to the next thing that waits for a press.</summary>
        void NextBeat()
        {
            while (scene != null)
            {
                beat++;
                if (beat >= scene.Beats.Length) { now = null; fading = true; return; }
                Beat b = scene.Beats[beat];
                if (!Counts(b)) continue;
                now = b;
                waited = letters = 0f;
                ticked = 0;
                StoryStage.I.Tableau.Apply(b);
                switch (b.Kind)
                {
                    case BeatKind.Say:
                        lines = StoryScript.Wrap(b.Text);
                        length = b.Text.Length;
                        Log(StoryScript.NameOf(b.Who), b.Text);
                        return;
                    case BeatKind.Do:
                        Log("", b.Text);
                        return;
                    case BeatKind.Choose:
                        choice = 0;
                        return;
                    case BeatKind.Caption:
                        captionText = b.Text;
                        caption = 0f;
                        return;
                    case BeatKind.Sting: StoryAudio.I.Play(b.Sting); break;
                    case BeatKind.Open: StoryAudio.I.Play(Sting.Door); return;
                    case BeatKind.Enter:
                    case BeatKind.Leave:
                    case BeatKind.Burn: return;
                }
            }
        }

        /// <summary>How long a beat that nobody has to press past goes on for.</summary>
        static float Runs(Beat b)
        {
            switch (b.Kind)
            {
                case BeatKind.Caption: return 3.4f;
                case BeatKind.Open: return 5f;
                case BeatKind.Burn: return 7f;
                case BeatKind.Enter: return 1.3f;
                case BeatKind.Leave: return 5.2f;
                default: return -1f;
            }
        }

        void Log(string who, string text)
        {
            log.Add(new Said { Who = who, Text = text });
            if (log.Count > 400) log.RemoveAt(0);
        }

        bool Typing => now != null && now.Kind == BeatKind.Say && letters < length;

        void Press()
        {
            if (now == null || fading) return;
            if (Typing) { letters = length; return; }
            if (now.Kind == BeatKind.Choose)
            {
                if (waited > 0.8f) Decide(choice);
                return;
            }
            if (waited < 0.12f) return;
            if (now.Kind == BeatKind.Do) AudioHub.I.Play(Sfx.Clink, 0.35f, 0.7f);
            NextBeat();
        }

        void Decide(int which)
        {
            string[] ways = now.Text.Split('|');
            Log("", ways[which]);
            state.file = which == 0 ? StoryScript.Opened : StoryScript.Kept;
            StoryAudio.I.Play(Sting.Low);
            queue.Clear();
            queue.Enqueue(which == 0 ? StoryScript.FileOpened : StoryScript.FileKept);
            now = null;
            fading = true;
        }

        /// <summary>To the end of the scene; but the one real choice is never skipped past.</summary>
        void SkipScene()
        {
            if (page != Page.Scene || scene == null || fading) return;
            for (int i = beat + 1; i < scene.Beats.Length; i++)
            {
                Beat b = scene.Beats[i];
                if (!Counts(b)) continue;
                if (b.Kind == BeatKind.Choose) { beat = i - 1; NextBeat(); return; }
                if (b.Kind == BeatKind.Say) Log(StoryScript.NameOf(b.Who), b.Text);
            }
            if (now != null && now.Kind == BeatKind.Choose) return;
            now = null;
            fading = true;
        }

        void OpenLog()
        {
            logOpen = true;
            logUp = 0;
        }

        // ---------------------------------------------------------------- each frame, in Mode.Story

        public Ask Tick(GameInput gi)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            still += dt;
            if (logOpen) TickLog(gi);
            else if (menuOpen) TickMenu(gi);
            else if (page == Page.Scene) TickScene(gi, dt);
            else TickPage(gi);

            if (!menuOpen && !logOpen)
            {
                Speak(dt);
                StoryStage.I.Step(dt, mouth);
                caption += dt;
                fade = Mathf.MoveTowards(fade, fading ? 1f : 0f, dt / FadeTime);
                if (fading && fade >= 1f && page == Page.Scene) NextScene();
            }
            Ask a = ask;
            ask = Ask.None;
            return a;
        }

        void TickScene(GameInput gi, float dt)
        {
            waited += dt;
            if (gi.Pause || gi.Back) { menuOpen = true; menu = 0; AudioHub.I.Play(Sfx.Select, 0.6f); return; }
            if (gi.Skip) { SkipScene(); return; }
            if (now != null && now.Kind == BeatKind.Choose)
            {
                if (gi.Left || gi.Up) Turn(0);
                if (gi.Right || gi.Down) Turn(1);
            }
            else if (gi.Up) { OpenLog(); return; }
            if (gi.Confirm) { Press(); return; }
            if (now == null || fading) return;
            float runs = Runs(now);
            if (runs > 0f && waited > runs) { NextBeat(); return; }
            if (!Auto || Typing) return;
            if (now.Kind == BeatKind.Say && waited > length / LettersPerSecond + 1.1f + length * 0.022f) NextBeat();
            else if (now.Kind == BeatKind.Do && waited > 2.2f) NextBeat();
            else if (now.Kind == BeatKind.Choose && waited > 4f) Decide(autoKeeps ? 1 : 0);
        }

        void Turn(int to)
        {
            if (choice == to) return;
            choice = to;
            AudioHub.I.Play(Sfx.Select, 0.5f);
        }

        void TickPage(GameInput gi)
        {
            if (page == Page.Credits)
            {
                if (still > 2.5f && (gi.Confirm || gi.Back)) ask = Ask.Title;
                return;
            }
            Navigate(gi, page == Page.Season);
            if (gi.Back)
            {
                AudioHub.I.Play(Sfx.Back);
                if (sure) { sure = false; menu = 0; }
                else ask = Ask.Title;
            }
            else if (gi.Confirm && still > 0.35f) Pick(menu);
            else if (Auto && page == Page.Season && state.Step != Step.Done && still > 6f) Pick(0);
        }

        void TickMenu(GameInput gi)
        {
            Navigate(gi, false);
            // Pause first: the pad's Start is both Pause and Confirm.
            if (gi.Pause || gi.Back) { menuOpen = false; AudioHub.I.Play(Sfx.Back); }
            else if (gi.Confirm) Pick(menu);
        }

        void Navigate(GameInput gi, bool across)
        {
            int n = Items.Length;
            if (n == 0) return;
            bool back = gi.Up || across && gi.Left, on = gi.Down || across && gi.Right;
            if (!back && !on) return;
            menu = (menu + (back ? n - 1 : 1)) % n;
            AudioHub.I.Play(Sfx.Select, 0.5f);
        }

        void TickLog(GameInput gi)
        {
            if (gi.Up) logUp = Mathf.Min(logUp + 1, Mathf.Max(0, log.Count - 1));
            if (gi.Down && --logUp < 0) logOpen = false;
            if (gi.Confirm || gi.Back || gi.Pause || gi.Skip) logOpen = false;
            if (!logOpen) { logUp = 0; AudioHub.I.Play(Sfx.Back, 0.6f); }
        }

        /// <summary>Lets the words out, with a breath at each stop, and moves the speaker's mouth to them.</summary>
        void Speak(float dt)
        {
            float want = 0f;
            if (Typing)
            {
                int at = Mathf.Clamp((int)letters, 0, length - 1);
                char c = now.Text[at];
                bool stop = c == '.' || c == '?' || c == '!' || c == ':';
                float rate = stop && at < length - 1 ? LettersPerSecond * 0.12f : c == ',' ? LettersPerSecond * 0.25f : LettersPerSecond;
                letters = Mathf.Min(length, letters + dt * rate);
                if (char.IsLetterOrDigit(c))
                {
                    want = "aeiouAEIOU".IndexOf(c) >= 0 ? 1f : 0.35f;
                    if (at >= ticked)
                    {
                        StoryAudio.I.Tick(now.Who, c);
                        ticked = at + 3;
                    }
                }
            }
            mouth = Mathf.MoveTowards(mouth, want, dt * 14f);
        }

        // ---------------------------------------------------------------- your corner, between rounds

        /// <summary>The corner is on the screen instead of the ring.</summary>
        public bool InCorner { get; private set; }
        bool restOver;

        /// <summary>How long the rest between rounds is: longer in a story bout, for what the corner has to say.</summary>
        public float Rest(int round) => Game.I != null && Game.I.StoryBout && round < Match.Rounds ? Cornered + CornerRest : 2.6f;
        public bool RestOver => InCorner && restOver;

        Scene CornerScene(int round)
        {
            Settlement m = Matter;
            CornerLine l = m.Corner[Mathf.Clamp(round - 1, 0, m.Corner.Length - 1)];
            return new Scene
            {
                Id = "corner", Place = Place.Corner,
                Cast = l.Who == Who.Bettany ? new[] { Who.Bettany } : new[] { Who.Bettany, l.Who },
                Beats = new[] { new Beat { Kind = BeatKind.Say, Who = l.Who, Text = l.Text, ToNine = true } }
            };
        }

        void Update()
        {
            Game g = Game.I;
            Match m = Match.I;
            bool rest = g != null && m != null && state != null && g.State == Game.Mode.Bout && g.StoryBout &&
                        m.Phase == Match.Ph.RoundEnd && m.Round < Match.Rounds && m.PhaseTime > Cornered;
            if (!rest)
            {
                if (InCorner) LeaveCorner();
                return;
            }
            if (!InCorner)
            {
                InCorner = true;
                restOver = false;
                scene = CornerScene(m.Round);
                beat = -1;
                fade = 1f;
                fading = false;
                StoryStage.I.Show(scene, Friends(state.at), Star);
                NextBeat();
            }
            if (g.Paused) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            waited += dt;
            fade = Mathf.MoveTowards(fade, 0f, dt / 0.3f);
            Speak(dt);
            StoryStage.I.Step(dt, mouth);
            if (GameInput.I == null || !GameInput.I.Confirm || waited < 0.4f) return;
            if (Typing) letters = length;
            else restOver = true;
        }

        void LeaveCorner()
        {
            InCorner = false;
            scene = null;
            now = null;
            if (Game.I == null || Game.I.State != Game.Mode.Story) StoryStage.I.Close();
        }
    }
}
