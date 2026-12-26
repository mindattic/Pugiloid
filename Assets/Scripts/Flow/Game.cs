using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ScrapJockey
{
    /// <summary>
    /// The director (RSB-T2): title (with a demo bout running behind it), controls, the circuit ladder, bouts, the
    /// rematch screen and the champion's ending. Progress and the win/loss record are saved in PlayerPrefs. Command
    /// line: -autoplay lets the bot pilot real bouts; -gym opens in the gym and -controls on the controls; -shots DIR runs the self-test, saving screenshots to DIR and quitting;
    /// -gallery DIR pictures every boxer and its move set to DIR and quits; -workshop opens the workshop with every part to hand, and nothing is saved;
    /// -fight NAME is one bout against that fighter, off the record; -story, -scene and -story-auto are in StoryMode.cs; -online and -server in OnlineMode.cs;
    /// -press and -save-opponents are in PressKeys.cs.
    /// </summary>
    public sealed class Game : MonoBehaviour
    {
        public enum Mode { Title, Controls, Ladder, Bout, Retry, Champion, Gym, Workshop, Story, Online, Defence, Slate }

        public static Game I { get; private set; }

        public Mode State { get; private set; } = Mode.Title;
        public int Menu { get; private set; }
        public string[] MenuItems { get; private set; } = new string[0];
        public bool Paused { get; private set; }
        public int Current { get; private set; }
        /// <summary>A circuit started from the first bout, rather than carried on: beaten fighters are fought again.</summary>
        bool fromTheTop = true;
        public bool WonOnLadder(int i) => i < Current && fromTheTop || !fromTheTop && Career.Beat(i);
        public int Wins { get; private set; }
        public int Losses { get; private set; }
        public bool Scanlines { get; private set; } = true;
        public float ModeTime { get; private set; }
        public bool Autoplays => autoplayFlag;
        public bool SelfTest => shotsDir != null;

        const string WinsKey = "scrapjockey.wins", LossesKey = "scrapjockey.losses", ScanKey = "scrapjockey.scanlines";
        public static string BestKey(int i) => Career.BestKey(i);

        string shotsDir, galleryDir;
        bool autoplayFlag, gymFlag, controlsFlag, workshopFlag, opponentsFlag;
        int demoIndex;
        bool tour;          // --tour: the bot fights real bouts down the roster for filming; Esc or the pad's Start or Select quits
        int tourBouts;
        const int TourBoutsPerLoop = 3;
        const float TourTitleSeconds = 6f, TourLadderSeconds = 3f, TourRetrySeconds = 4f;

        void Awake()
        {
            I = this;
            Wins = PlayerPrefs.GetInt(WinsKey, 0);
            Losses = PlayerPrefs.GetInt(LossesKey, 0);
            Scanlines = PlayerPrefs.GetInt(ScanKey, 1) == 1;
            string[] args = Environment.GetCommandLineArgs();
            Trials.Read(args);
            if (Trials.On) autoplayFlag = true;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autoplay") autoplayFlag = true;
                if (args[i] == "-takehits") takeHits = true;   // the bot stands there: for looking at the punch-drunk picture (RSB-T40)
                if (args[i] == "-gym")
                {
                    gymFlag = true;
                    if (i + 1 < args.Length && int.TryParse(args[i + 1], out int lesson)) firstLesson = lesson - 1;
                }
                if (args[i] == "-controls") controlsFlag = true;
                if (args[i] == "-workshop")
                {
                    workshopFlag = true;
                    opponentsFlag = i + 1 < args.Length && args[i + 1] == "opponents";
                }
                if (args[i] == "--tour") tour = true;
                if (args[i] == "-shots" && i + 1 < args.Length) shotsDir = args[i + 1];
                if (args[i] == "-robot" && i + 1 < args.Length) exhibition = LoadRobot(args[i + 1]);
                if (args[i] == "-fight" && i + 1 < args.Length)
                {
                    exhibition = Workshop.Fighter(args[i + 1]);
                    if (exhibition == null) Debug.LogError("[ScrapJockey] no fighter called " + args[i + 1] + ". There are " + string.Join(", ", Array.ConvertAll(Roster.All, d => d.Name)));
                }
                if (args[i] == "-gallery" && i + 1 < args.Length) galleryDir = args[i + 1];
            }
            bool saves = !Campaign.On && !autoplayFlag && !tour && !SelfTest && galleryDir == null && !workshopFlag && !StoryMode.Pictures && !OnlineMode.Flagged && !PressKeys.On;
            StorySave.ReadOnly = !saves;
            Garage.Open(saves, workshopFlag, Career.BeatOnOldLadder, Campaign.On);
            RobotFiles.ReadOnly = !saves && !PressKeys.SavesOpponents;
        }

        /// <summary>Only a person's own circuit and story bouts are written down or win parts (RSB-T34, RSB-T49).</summary>
        bool OnRecord => exhibition == null && !autoplayFlag && !tour && !SelfTest && !workshopFlag && galleryDir == null && !StoryMode.Pictures && !PressKeys.On;

        /// <summary>A bout for a purse, with dents, parts and a slate: a person's own, or a whole campaign the bot is playing, which isn't saved.</summary>
        bool Pays => OnRecord || Campaign.On && StoryBout;

        void Start()
        {
            demoIndex = UnityEngine.Random.Range(0, Roster.All.Length);
            ToTitle();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-padcheck") >= 0) StartCoroutine(PadScript());
            else if (shotsDir != null) StartCoroutine(ShotScript());
            else if (galleryDir != null) StartCoroutine(GalleryScript());
            else if (exhibition != null) StartBout();
            else if (gymFlag)
            {
                Gym.I.First = firstLesson;
                ToGym();
            }
            else if (controlsFlag) SetMode(Mode.Controls);
            else if (Array.IndexOf(Environment.GetCommandLineArgs(), "-defend") >= 0) ToDefence(true);
            else if (StoryMode.Pictures) ToStory(StoryMode.I.Open);
            else if (OnlineMode.Flagged) ToOnline();
            else if (workshopFlag)
            {
                if (opponentsFlag) RobotFiles.Samples(3);
                ToWorkshop(opponentsFlag);
            }
        }

        // ---------------------------------------------------------------- modes

        void SetMode(Mode m)
        {
            if (State == Mode.Story && m != Mode.Story) StoryMode.I.Close();
            if (State == Mode.Online && m != Mode.Online) OnlineMode.I.Close();
            SoundPage.Close();
            BindsPage.Close();
            CreditsPage.Close();
            State = m;
            ModeTime = 0f;
            Menu = 0;
            BuildMenu();
        }

        /// <summary>The menu says how the sound is, and that may have changed.</summary>
        public void Relabel() => BuildMenu();

        void BuildMenu()
        {
            switch (State)
            {
                case Mode.Title:
                    var items = new System.Collections.Generic.List<string> { "STORY", "ONLINE VS", "NEW CIRCUIT" };
                    int next = Career.NextFrom(0);
                    if (Career.Any && next < Roster.All.Length) items.Add("CONTINUE CIRCUIT  (BOUT " + (next + 1) + ")");
                    if (Defences.Open) items.Add("DEFEND THE TITLE" + (Defences.Best > 0 ? "  (LONGEST " + Defences.Best + ")" : ""));
                    items.Add(Garage.HasNews ? "WORKSHOP  (NEW PARTS)" : "WORKSHOP");
                    items.Add("GYM");
                    items.Add("CONTROLS");
                    items.Add("CREDITS");
                    items.Add(SoundItem);
                    items.Add(TalkItem);
                    if (!Application.isMobilePlatform) items.Add("QUIT");
                    MenuItems = items.ToArray();
                    break;
                case Mode.Champion: MenuItems = new[] { "DEFEND THE TITLE", "TITLE" }; break;
                case Mode.Retry: MenuItems = Defending ? new[] { "NEW RUN", "TITLE" } : exhibition != null && !designed ? new[] { "REMATCH", "TITLE" } : new[] { "REMATCH", "WORKSHOP", "TITLE" }; break;
                case Mode.Bout: MenuItems = designed ? new[] { "RESUME", Prompts.Item, TalkItem, SoundItem, "CONTROLS", "WORKSHOP", "RETIRE TO TITLE" } : new[] { "RESUME", Prompts.Item, TalkItem, SoundItem, "CONTROLS", "RETIRE TO TITLE" }; break;
                case Mode.Gym: MenuItems = Gym.I.Story ? new[] { "RESUME", SoundItem, "CONTROLS", "SKIP THE PRACTICE", "RETIRE TO TITLE" } : new[] { "RESUME", SoundItem, "CONTROLS", "LEAVE THE GYM" }; break;
                default: MenuItems = new string[0]; break;
            }
        }

        static string SoundItem => AudioHub.I.Muted ? "SOUND  (OFF)" : "SOUND";
        static string TalkItem => "ANNOUNCERS  " + (Ringside.Off ? "OFF" : "ON");

        /// <param name="story">The practice the story opens on (RSB-T70).</param>
        void ToGym(bool story = false)
        {
            Match.I.Stop();
            Effects.I.Clear();
            Hud.ClearTransient();
            PlayerRig.I.Autoplay = autoplayFlag || story && StoryMode.Auto;
            PlayerRig.I.Bot.Passive = false;
            PlayerRig.I.PowerScale = 1f;
            PlayerRig.I.Equip(Garage.Robot, Garage.Stats);
            Gym.I.Begin(story);
            Arena.I.Fill(0f, 0);        // nobody comes to watch practice
            SetMode(Mode.Gym);
        }

        bool workshopFromTitle = true, workshopFromStory;

        /// <summary>The pilot's own robot on the stand (RSB-T35); leaving goes back to the title or the ladder.</summary>
        /// <param name="opponents">Opens on the opponents (RSB-T46), as it always does after a bout with one of them.</param>
        void ToWorkshop(bool opponents = false)
        {
            string at = null;
            if (designed)
            {
                at = WorkshopScreen.I.Subject;
                opponents = true;
                designed = false;
                exhibition = null;
            }
            else
            {
                workshopFromTitle = State == Mode.Title;
                workshopFromStory = State == Mode.Story;
            }
            SetPaused(false);
            Match.I.Stop();
            Opponent.I.Hide();
            Effects.I.Clear();
            Hud.ClearTransient();
            AudioHub.I.PlayMusic(3);
            SetMode(Mode.Workshop);
            WorkshopScreen.I.Open(opponents, at);
        }

        /// <summary>This bout is one of the story's (RSB-T49), so the story hears how it went and nothing goes on the circuit's record.</summary>
        public bool StoryBout { get; private set; }

        /// <summary>Clears the ring and hands over to the story: Open from the title, Carry after a bout, Return from the workshop.</summary>
        void ToStory(Action how)
        {
            exhibition = null;
            designed = StoryBout = Defending = false;
            SetPaused(false);
            Gym.I.Stop();
            Match.I.Stop();
            Opponent.I.Hide();
            PlayerRig.I.ResetForBout();
            Effects.I.Clear();
            Hud.ClearTransient();
            AudioHub.I.StopMusic();
            SetMode(Mode.Story);
            how();
        }

        /// <summary>Clears the ring and goes to the lobby (RSB-T60).</summary>
        void ToOnline()
        {
            exhibition = null;
            designed = StoryBout = false;
            SetPaused(false);
            Match.I.Stop();
            Opponent.I.Hide();
            PlayerRig.I.ResetForBout();
            Effects.I.Clear();
            Hud.ClearTransient();
            AudioHub.I.PlayMusic(3);
            SetMode(Mode.Online);
            OnlineMode.I.Open();
        }

        void TickStory(GameInput gi)
        {
            switch (StoryMode.I.Tick(gi))
            {
                case StoryMode.Ask.Title: ToTitle(); break;
                case StoryMode.Ask.Workshop: ToWorkshop(); break;
                case StoryMode.Ask.Spar: ToGym(true); break;
                case StoryMode.Ask.Bout:
                    StoryBout = true;
                    Current = StoryMode.I.Fighter;
                    ToBout();
                    break;
            }
        }

        /// <summary>The bout, or the result on the screen, is a title defence (RSB-T72).</summary>
        public bool Defending { get; private set; }

        /// <summary>The next challenger's page; fresh starts a new run.</summary>
        void ToDefence(bool fresh)
        {
            if (fresh) Defences.Begin();
            ToLadder();
            Defending = true;
            SetMode(Mode.Defence);
        }

        public void DefenceClick()
        {
            if (State == Mode.Defence && ModeTime > 0.3f) ToBout();
        }

        public void ToTitle()
        {
            StoryBout = Defending = false;
            if (designed) { designed = false; exhibition = null; }
            SetPaused(false);
            Gym.I.Stop();
            Match.I.Stop();
            Effects.I.Clear();
            SetMode(Mode.Title);
            StartDemo();
        }

        void StartDemo()
        {
            PlayerRig.I.Autoplay = true;
            PlayerRig.I.Bot.Passive = takeHits;
            PlayerRig.I.Bot.Skill = 0.8f;
            PlayerRig.I.Equip(null);
            PlayerRig.I.PowerScale = 1f;
            Arena.I.Fill(0.5f, demoIndex);
            Match.I.Begin(Roster.All[demoIndex], true, won =>
            {
                demoIndex = (demoIndex + 1) % Roster.All.Length;
                if (State == Mode.Title || State == Mode.Controls) StartDemo();
            });
            AudioHub.I.PlayMusic(3);
            AudioHub.I.Crowd(0.3f);
        }

        void ToLadder()
        {
            StoryBout = Defending = false;
            exhibition = null;
            designed = false;
            SetPaused(false);
            Match.I.Stop();
            Opponent.I.Hide();
            PlayerRig.I.ResetForBout();
            Effects.I.Clear();
            AudioHub.I.PlayMusic(3);
            AudioHub.I.Crowd(0.2f);
            AudioHub.I.Play(Sfx.Advance);
            SetMode(Mode.Ladder);
        }

        /// <summary>How far up it is, for the purse: the docket, the ladder, and past the end of both for a title defence.</summary>
        int Place => Defending ? Roster.All.Length + Defences.Run : StoryBout ? StoryMode.I.Settled : Current;

        /// <summary>How full the Well is: by the matter in the story, by the rank on the ladder, and nearly packed for a title.</summary>
        float House => Defending ? Mathf.Min(1f, 0.75f + 0.04f * Defences.Run) : StoryBout ? StoryMode.I.House : Mathf.Lerp(0.2f, 1f, Current / (Roster.All.Length - 1f));

        /// <summary>What the slate says is being boxed.</summary>
        public string SlateFor => (Defending ? Defences.Challenger : Roster.All[Current]).Name + (StoryBout ? "     FIGHT " + (StoryMode.I.Settled + 1) + " OF 10" : "");

        /// <summary>On the way to a bout: past the slate, if there's money in it (RSB-T86).</summary>
        void ToBout()
        {
            Slate.I.Wipe();
            if (!Pays) { StartBout(); return; }
            Match.I.Stop();
            Opponent.I.Hide();
            Effects.I.Clear();
            Hud.ClearTransient();
            Slate.I.Chalk(Place);
            SetMode(Mode.Slate);
            if (Campaign.On) Campaign.Prepare();
        }

        public void SlateClick(int row)
        {
            if (State == Mode.Slate && ModeTime > 0.3f && !Campaign.On && Slate.I.Click(row)) StartBout();
        }

        void StartBout()
        {
            if (State != Mode.Slate) Slate.I.Wipe();
            Slate.I.Watch();
            PlayerRig.I.Autoplay = autoplayFlag || SelfTest || tour || StoryBout && StoryMode.Auto;
            PlayerRig.I.Bot.Passive = takeHits;
            PlayerRig.I.Bot.Skill = 0.9f;
            Trials.SetBot(PlayerRig.I.Bot);
            if (Campaign.On) Campaign.SetBot(PlayerRig.I.Bot);
            if (SelfTest || tour) PlayerRig.I.Equip(null);
            else if (Trials.On) PlayerRig.I.Equip(Garage.Robot);        // measured on the parts alone
            else PlayerRig.I.Equip(Garage.Robot, Garage.Stats);
            paid = settledUp = false;
            PrizeTitle = PrizeLine = FeeLine = "";
            Effects.I.Clear();
            Arena.I.Fill(House, Current + Defences.Run * 11);
            SetMode(Mode.Bout);
            RobotDef def = Defending ? Defences.Challenger : exhibition ?? Roster.All[Current];
            Match.I.Begin(def, false, OnBoutDone);
            Ringside.I.Open(def.Name);
            AudioHub.I.House = Mathf.Lerp(0.35f, 1f, House);
        }

        int firstLesson;
        bool takeHits;
        RobotDef exhibition;   // a robot from Robot Studio (RSB-T25), or the fighter -fight named: one bout, off the record
        bool designed;         // it's one of the workshop's opponents (RSB-T46), so the way back is there

        static RobotDef LoadRobot(string path)
        {
            RobotPlan plan = RobotFiles.Load(path, out string problem);
            if (plan == null) Debug.LogError("[ScrapJockey] can't use the robot " + path + ": " + problem);
            return Designs.Make(plan);
        }

        /// <summary>What the bout just won was worth, for the result screen (RSB-T34).</summary>
        public string PrizeTitle { get; private set; } = "";
        public string PrizeLine { get; private set; } = "";
        bool paid;

        /// <summary>What the bout paid and what it did to the robot (RSB-T84), for the result screen.</summary>
        public string FeeLine { get; private set; } = "";
        bool settledUp;

        /// <summary>The jockey is paid, win or lose, on the circuit, in the story and defending the title.</summary>
        void SettleUp()
        {
            settledUp = true;
            ComboPay pay = PlayerRig.I.Pay;
            int basic = Condition.PurseFor(Place, Match.I.Won), purse = pay.Of(basic), bets = Slate.I.Settle();
            Garage.Settle(purse, bets, PlayerRig.I.TakenHigh, PlayerRig.I.TakenLow, out int dents);
            FeeLine = "PURSE " + (pay.Count > 0 ? basic + " " + pay.Label + " COMBOS = " : "") + purse + (Slate.I.AnyTaken ? "          SIDE BETS " + (bets >= 0 ? "+" : "-") + Math.Abs(bets) : "") + "          " + dents + " NEW DENTS          SCRAP " + Garage.Scrap;
            Debug.Log("[ScrapJockey] paid: " + FeeLine + " (" + pay.Count + " combinations)");
            if (Campaign.On) Campaign.Settled(purse, bets, dents);
        }

        void AwardParts()
        {
            paid = true;
            RobotDef d = Roster.All[Current];
            System.Collections.Generic.List<string> won = Garage.Win(d);
            PrizeTitle = won.Count > 0 ? (won.Count > 1 ? "PARTS WON FROM " : "PART WON FROM ") + d.Name : "YOU ALREADY HAVE ALL OF " + d.Name + "'S PARTS";
            PrizeLine = string.Join("     ", won).ToUpperInvariant();
        }

        /// <summary>A lost bout can be fought again on one key (RSB-T71). The story has its own way back, by appeal.</summary>
        public bool CanRematch => State == Mode.Bout && !StoryBout && !Defending && !Trials.On && Match.I.Phase == Match.Ph.Result && !Match.I.Won;

        void OnBoutDone(bool won)
        {
            if (StoryBout)
            {
                StoryMode.I.BoutDone(won);
                ToStory(StoryMode.I.Carry);
                return;
            }
            if (Trials.On)
            {
                if (Trials.Next(won)) StartBout();
                return;
            }
            if (Defending)
            {
                // Off the ladder's record: a run has its own (RSB-T72).
                if (!won) { SetMode(Mode.Retry); return; }
                Defences.Won(OnRecord);
                ToDefence(false);
                return;
            }
            if (exhibition != null)
            {
                SetMode(Mode.Retry);
                return;
            }
            if (tour)
            {
                tourBouts++;
                Current = (Current + 1) % Roster.All.Length;
                if (won) TourNext();
                else SetMode(Mode.Retry);
                return;
            }
            if (won)
            {
                Wins++;
                Career.Won(Current, Match.I.FightSeconds, OnRecord);
                Save();
                // Carrying on from an older save goes by whoever is left; the last of them takes the belt.
                Current = fromTheTop ? Current + 1 : Career.NextFrom(0);
                if (Current >= Roster.All.Length)
                {
                    Match.I.Stop();
                    AudioHub.I.Play(Sfx.Fanfare);
                    AudioHub.I.Crowd(1f);
                    Current = Roster.All.Length - 1;
                    SetMode(Mode.Champion);
                    return;
                }
                ToLadder();
            }
            else
            {
                Losses++;
                Save();
                SetMode(Mode.Retry);
            }
        }

        void Save()
        {
            if (!OnRecord) return;
            PlayerPrefs.SetInt(WinsKey, Wins);
            PlayerPrefs.SetInt(LossesKey, Losses);
            PlayerPrefs.Save();
        }

        void SetPaused(bool p)
        {
            Paused = p;
            Juice.I.SetPaused(p);
            if (p) { Menu = 0; BuildMenu(); }
        }

        // ---------------------------------------------------------------- input

        void Update()
        {
            ModeTime += Time.unscaledDeltaTime;
            // A filmed run says where it hitched.
            if (tour && Time.unscaledDeltaTime > 0.25f)
                Debug.Log("[ScrapJockey] slow frame " + Time.unscaledDeltaTime.ToString("0.00") + "s at " + Time.realtimeSinceStartup.ToString("0.0") + "s, " + State);
            if (tour && !SelfTest && galleryDir == null) { TourUpdate(); return; }
            GameInput gi = GameInput.I;
            if (gi == null) return;

            if (State == Mode.Workshop && WorkshopScreen.I.Naming) { WorkshopScreen.I.Tick(gi); return; }   // the letters are a name
            if (State == Mode.Online && OnlineMode.I.Typing) { if (OnlineMode.I.Tick(gi)) ToTitle(); return; }
            if (gi.ToggleSound) { AudioHub.I.ToggleMute(); BuildMenu(); AudioHub.I.Play(Sfx.Select); }
            if (gi.ToggleScanlines) { Scanlines = !Scanlines; PlayerPrefs.SetInt(ScanKey, Scanlines ? 1 : 0); AudioHub.I.Play(Sfx.Select); }
            if (gi.TogglePixel) { PixelView.I.Toggle(); AudioHub.I.Play(Sfx.Select); }
            if (gi.ToggleFullscreen) { Screen.fullScreen = !Screen.fullScreen; AudioHub.I.Play(Sfx.Select); }
            if (SelfTest || galleryDir != null) return;
            if (BindsPage.IsOpen && State != Mode.Online) { BindsPage.Tick(gi); return; }
            if (CreditsPage.IsOpen) { CreditsPage.Tick(gi); return; }
            if (SoundPage.IsOpen && State != Mode.Online) { SoundPage.Tick(gi); return; }     // online the bout goes on behind it

            switch (State)
            {
                case Mode.Title:
                    MenuNav(gi);
                    if (gi.Confirm) Choose(Menu);
                    break;
                case Mode.Controls:
                    if (gi.Left || gi.Right) { Prompts.Toggle(); AudioHub.I.Play(Sfx.Select); }
                    if (gi.Confirm) BindsPage.Open();
                    else if (gi.Back) { SetMode(Mode.Title); AudioHub.I.Play(Sfx.Back); }
                    break;
                case Mode.Ladder:
                    if (ModeTime > 0.3f && gi.Confirm) ToBout();
                    else if (gi.Back) { ToTitle(); AudioHub.I.Play(Sfx.Back); }
                    else if (gi.Skip) LadderWorkshop();
                    break;
                case Mode.Story: TickStory(gi); break;
                case Mode.Online:
                    if (OnlineMode.I.Tick(gi)) ToTitle();
                    break;
                case Mode.Workshop:
                    if (!WorkshopScreen.I.Tick(gi)) break;
                    WorkshopScreen.I.Close();
                    if (WorkshopScreen.I.Bout != null)
                    {
                        exhibition = WorkshopScreen.I.Bout;
                        designed = true;
                        StartBout();
                    }
                    else if (workshopFromStory) ToStory(StoryMode.I.Return);
                    else if (workshopFromTitle) ToTitle();
                    else ToLadder();
                    break;
                case Mode.Bout:
                case Mode.Gym:
                    if (Gym.I.StoryDone && State == Mode.Gym) { ToStory(StoryMode.I.Sparred); break; }
                    if (Paused)
                    {
                        MenuNav(gi);
                        // Pause first: the pad's Start is both Pause and Confirm, and pressing it to resume must not
                        // pick whatever item is highlighted (RETIRE TO TITLE would abandon the bout).
                        if (gi.Pause || gi.Back) { SetPaused(false); AudioHub.I.Play(Sfx.Back); }
                        else if (gi.Confirm) Choose(Menu);
                    }
                    else if (gi.Pause && Match.I.Phase != Match.Ph.Result) { SetPaused(true); AudioHub.I.Play(Sfx.Select); }
                    if (State == Mode.Bout && !settledUp && Pays && Match.I.Phase == Match.Ph.Result) SettleUp();
                    if (State == Mode.Bout && !Paused && gi.Skip && CanRematch && Match.I.PhaseTime > 1f)
                    {
                        OnBoutDone(false);      // it counts as the loss it was
                        AudioHub.I.Play(Sfx.Select);
                        ToBout();
                        break;
                    }
                    if (State == Mode.Bout && !paid && Pays && !Defending && Match.I.Phase == Match.Ph.Result && Match.I.Won) AwardParts();
                    break;
                case Mode.Retry:
                    MenuNav(gi);
                    if (ModeTime > 0.4f && gi.Confirm) Choose(Menu);
                    break;
                case Mode.Champion:
                    MenuNav(gi);
                    if (ModeTime > 1.2f && gi.Confirm) Choose(Menu);
                    break;
                case Mode.Slate:
                    if (Campaign.On)
                    {
                        if (ModeTime > (Campaign.Quick ? 0f : 5f)) StartBout();
                        break;
                    }
                    if (ModeTime > 0.3f && Slate.I.Tick(gi)) StartBout();
                    else if (gi.Back) { ToTitle(); AudioHub.I.Play(Sfx.Back); }
                    break;
                case Mode.Defence:
                    if (ModeTime > 0.3f && gi.Confirm) ToBout();
                    else if (gi.Back) { ToTitle(); AudioHub.I.Play(Sfx.Back); }
                    break;
            }
        }

        /// <summary>
        /// --tour: the title with its demo bout, then the ladder and a real bout (sound, crowd, the bot on the same
        /// pilot input a player uses) against each boxer down the roster in turn; after TourBoutsPerLoop bouts, the
        /// title again. Nothing it does is saved to the record or the best times. Esc, or the pad's Start or Select, quits.
        /// </summary>
        void TourUpdate()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) ||
                (pad != null && (pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame)))
            {
                Debug.Log("[ScrapJockey] tour stopped by a key press");
                Application.Quit();
                return;
            }

            switch (State)
            {
                case Mode.Title:
                    if (ModeTime > TourTitleSeconds) TourNext();
                    break;
                case Mode.Ladder:
                    if (ModeTime > TourLadderSeconds) StartBout();
                    break;
                case Mode.Retry:
                    if (ModeTime > TourRetrySeconds) TourNext();
                    break;
            }
        }

        void TourNext()
        {
            if (tourBouts >= TourBoutsPerLoop)
            {
                tourBouts = 0;
                ToTitle();
            }
            else ToLadder();
        }

        void MenuNav(GameInput gi)
        {
            if (MenuItems.Length == 0) return;
            if (gi.Up) { Menu = (Menu + MenuItems.Length - 1) % MenuItems.Length; AudioHub.I.Play(Sfx.Select, 0.5f); }
            if (gi.Down) { Menu = (Menu + 1) % MenuItems.Length; AudioHub.I.Play(Sfx.Select, 0.5f); }
        }

        /// <summary>Picks a menu item (keyboard, pad, or a click from the HUD).</summary>
        public void Choose(int index)
        {
            if (index < 0 || index >= MenuItems.Length) return;
            Menu = index;
            string item = MenuItems[index];
            AudioHub.I.Play(Sfx.Select);
            switch (State)
            {
                case Mode.Title:
                    if (item == "STORY") ToStory(StoryMode.I.Open);
                    else if (item == "ONLINE VS") ToOnline();
                    else if (item.StartsWith("NEW")) { Current = 0; fromTheTop = true; ToLadder(); }
                    else if (item.StartsWith("CONTINUE")) { Current = Career.NextFrom(0); fromTheTop = false; ToLadder(); }
                    else if (item.StartsWith("DEFEND")) ToDefence(true);
                    else if (item.StartsWith("CONTROLS")) SetMode(Mode.Controls);
                    else if (item == "CREDITS") CreditsPage.Open();
                    else if (item.StartsWith("WORKSHOP")) ToWorkshop();
                    else if (item.StartsWith("GYM")) ToGym();
                    else if (item.StartsWith("ANNOUNCERS")) { Ringside.Off = !Ringside.Off; BuildMenu(); }
                    else if (item.StartsWith("SOUND")) SoundPage.Open();
                    else if (item.StartsWith("QUIT")) Application.Quit();
                    break;
                case Mode.Bout:
                case Mode.Gym:
                    if (item.StartsWith("RESUME")) SetPaused(false);
                    else if (item.StartsWith("SKIP")) ToStory(StoryMode.I.Sparred);
                    else if (item.StartsWith("GAP")) { Prompts.Toggle(); BuildMenu(); }
                    else if (item.StartsWith("ANNOUNCERS")) { Ringside.Off = !Ringside.Off; BuildMenu(); }
                    else if (item.StartsWith("SOUND")) SoundPage.Open();
                    else if (item.StartsWith("CONTROLS")) BindsPage.Open();
                    else if (item.StartsWith("WORKSHOP")) ToWorkshop();
                    else ToTitle();
                    break;
                case Mode.Champion:
                    if (item.StartsWith("DEFEND")) ToDefence(true);
                    else ToTitle();
                    break;
                case Mode.Retry:
                    if (item.StartsWith("NEW RUN")) ToDefence(true);
                    else if (item.StartsWith("REMATCH")) ToBout();
                    else if (item.StartsWith("WORKSHOP")) ToWorkshop();
                    else ToTitle();
                    break;
            }
        }

        public void LadderClick()
        {
            if (State == Mode.Ladder && ModeTime > 0.3f) ToBout();
        }

        public void LadderWorkshop()
        {
            if (State != Mode.Ladder || ModeTime < 0.3f) return;
            AudioHub.I.Play(Sfx.Select);
            ToWorkshop();
        }

        // ---------------------------------------------------------------- self-test (-shots DIR)

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            Color32[] px = tex.GetPixels32();
            double sum = 0, green = 0;
            for (int i = 0; i < px.Length; i += 7) { sum += px[i].r; green += px[i].g + px[i].b; }
            double mean = sum / (px.Length / 7.0);
            Directory.CreateDirectory(shotsDir);
            File.WriteAllBytes(Path.Combine(shotsDir, name + ".png"), tex.EncodeToPNG());
            Debug.Log("[ScrapJockey] shot " + name + " " + tex.width + "x" + tex.height + " mean red " + mean.ToString("0.0") +
                      " mode=" + State + " phase=" + Match.I.Phase + " opp=" + Opponent.I.State + " oppHp=" + Opponent.I.Hp.ToString("0") +
                      " hp=" + PlayerRig.I.Hp.ToString("0") + " lines=" + (PixelView.I.Texture != null ? PixelView.I.Texture.height : Screen.height) + (mean < 2.0 ? "  SCREEN IS BLACK" : "  ok"));
            Destroy(tex);
        }

        static IEnumerator WaitFor(Func<bool> cond, float max)
        {
            float t0 = Time.realtimeSinceStartup;
            while (!cond() && Time.realtimeSinceStartup - t0 < max) yield return null;
        }

        /// <summary>-padcheck: only the pad's part of the self-test, in the gym.</summary>
        IEnumerator PadScript()
        {
            yield return new WaitForSecondsRealtime(1f);
            ToGym();
            yield return WaitFor(() => Gym.I.Ready, 10f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return PadCheck.Run();
            Application.Quit();
        }

        IEnumerator ShotScript()
        {
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Shot("01-title");

            Current = 0;
            ToLadder();
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("02-ladder");

            StartBout();
            PlayerRig.I.PowerScale = 1.4f;
            PlayerRig.I.Bot.Aggression = 0.6f;
            yield return new WaitForSecondsRealtime(1.1f);
            yield return Shot("03-assembling");

            yield return WaitFor(() => Match.I.Phase == Match.Ph.Fight, 15f);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("04-fight");

            yield return WaitFor(() => Opponent.I.State == Opponent.St.Windup && Opponent.I.StateTime > Opponent.I.Current.Windup * 0.6f, 15f);
            yield return Shot("05-telegraph");

            yield return WaitFor(() => Opponent.I.State == Opponent.St.Strike && Opponent.I.StateTime > Opponent.I.Current.StrikeTime * 0.7f, 8f);
            yield return Shot("06-incoming");

            int landed = PlayerRig.I.Landed;
            yield return WaitFor(() => PlayerRig.I.Landed > landed, 15f);
            yield return Shot("07-punch-landed");

            // The arm a block leaves out there, and the two ways past it (RSB-T105).
            yield return WaitFor(() => Opponent.I.BesideSpot != Spot.None && Opponent.I.StateTime > 0.12f, 14f);
            yield return Shot("07-arm-out");

            yield return WaitFor(() => Match.I.Phase == Match.Ph.OppDown || Match.I.Phase == Match.Ph.Result, 90f);
            yield return new WaitForSecondsRealtime(0.9f);
            yield return Shot("08-knockdown");
            yield return WaitFor(() => Match.I.Count >= 2 || Match.I.Phase != Match.Ph.OppDown, 6f);
            yield return Shot("09-count");

            yield return WaitFor(() => Match.I.Phase == Match.Ph.Result, 120f);
            yield return new WaitForSecondsRealtime(1.4f);
            yield return Shot("10-result");

            yield return WaitFor(() => State == Mode.Ladder || State == Mode.Retry, 10f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("11-after-bout");

            // A later opponent: the plated heavyweight, then let it knock the pilot down.
            Current = Roster.IndexOf("BULWARK");
            PlayerRig.I.Bot.Aggression = 1f;
            StartBout();
            PlayerRig.I.PowerScale = 1f;
            yield return WaitFor(() => Match.I.Phase == Match.Ph.Fight, 15f);
            yield return new WaitForSecondsRealtime(2f);
            yield return Shot("12-bulwark");
            PlayerRig.I.Bot.Passive = true;
            yield return WaitFor(() => Match.I.Phase == Match.Ph.PlayerDown || Match.I.Phase == Match.Ph.Result, 60f);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("13-player-down");

            SetPaused(true);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("14-pause");
            SetPaused(false);

            Current = Roster.IndexOf("SOVEREIGN");
            PlayerRig.I.Bot.Passive = false;
            StartBout();
            yield return WaitFor(() => Match.I.Phase == Match.Ph.Fight, 15f);
            yield return new WaitForSecondsRealtime(3f);
            yield return Shot("15-sovereign");
            // The line to the machine getting worse (RSB-T115).
            foreach (int left in new[] { 70, 40, 20, 9 })
            {
                PlayerRig.I.ShowHealth(left / 100f);
                yield return new WaitForSecondsRealtime(1.3f);
                PlayerRig.I.ShowHealth(left / 100f);
                yield return Shot("15-link-" + left);
            }

            ToTitle();
            SetMode(Mode.Controls);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("16-controls");
            BindsPage.Open();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("16-rebind");
            BindsPage.Close();

            Match.I.Stop();
            SetMode(Mode.Champion);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("17-champion");

            ToGym();
            yield return WaitFor(() => Gym.I.Ready, 10f);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("18-gym");
            // It never stands still (RSB-T104).
            for (int i = 1; i <= 6; i++)
            {
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Shot("18-gym-" + i);
            }

            // How a block looks at different depths and heights (RSB-T106).
            Bot hands = PlayerRig.I.Bot;
            PlayerRig.I.Autoplay = true;
            var covers = new[]
            {
                new PilotInput { GuardHigh0 = true, Depth0 = 1f, GuardHigh1 = true, Depth1 = 0.33f },
                new PilotInput { GuardHigh0 = true, GuardHigh1 = true },
                new PilotInput { GuardLow0 = true, Block0 = -1f, GuardHigh1 = true, Block1 = 1f },
                new PilotInput { GuardHigh0 = true, Block0 = 0.5f, Depth0 = 0.7f, Phone0 = true },
                new PilotInput { GuardHigh1 = true, Block1 = 0.5f, Depth1 = 0.7f, Phone1 = true }
            };
            for (int i = 0; i < covers.Length; i++)
            {
                hands.Held = covers[i];
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("18-block-" + (i + 1));
            }
            // From the same block, all the way in on the left and a third in on the right, how long each takes to throw.
            for (int s = 0; s < 2; s++)
            {
                hands.Held = covers[0];
                yield return new WaitForSecondsRealtime(1f);
                int thrown = PlayerRig.I.Thrown;
                float from = Time.time;
                var punch = covers[0];
                punch.Press(s, PunchType.Straight);
                hands.Held = punch;
                yield return null;
                hands.Held = covers[0];
                yield return WaitFor(() => PlayerRig.I.Thrown > thrown, 2f);
                Debug.Log("[ScrapJockey] out of a block of " + covers[0].Depth(s).ToString("0.00") + " in " + (Time.time - from).ToString("0.000") + "s, thrown " + (PlayerRig.I.Thrown - thrown));
            }
            // A lean with the button held down: when it's off the line (RSB-T121).
            hands.Held = default(PilotInput);
            yield return new WaitForSecondsRealtime(1f);
            float began = Time.time, off = 0f, back = 0f;
            hands.Held = new PilotInput { LeanLeft = true, LeanLeftHeld = true };
            yield return null;
            hands.Held = new PilotInput { LeanLeftHeld = true };
            while (Time.time - began < 0.9f)
            {
                if (PlayerRig.I.Evading) { if (off == 0f) off = Time.time - began; back = Time.time - began; }
                yield return null;
            }
            Debug.Log("[ScrapJockey] a held lean dodges from " + off.ToString("0.000") + "s to " + back.ToString("0.000") + "s");
            // Lean left, go under to the right, and the right hook from out there (RSB-T123).
            hands.Held = new PilotInput { LeanLeft = true };
            yield return null;
            hands.Held = default(PilotInput);
            yield return new WaitForSecondsRealtime(0.2f);
            hands.Held = new PilotInput { LeanRight = true };
            yield return null;
            hands.Held = default(PilotInput);
            yield return new WaitForSecondsRealtime(0.4f);
            hands.Held = new PilotInput { Hook1 = true };
            yield return null;
            hands.Held = default(PilotInput);
            yield return WaitFor(() => PlayerRig.I.FromOutside(1), 0.6f);
            Debug.Log("[ScrapJockey] left, under, right hook: from the outside " + PlayerRig.I.FromOutside(1));
            yield return new WaitForSecondsRealtime(0.09f);
            yield return Shot("18-outside-hook");
            // Its hooks, caught on the phone and answered with the other hand's straight (RSB-T134).
            Gym.I.GoTo("CATCH AND COUNTER");
            for (int n = 0; n < 3; n++)
            {
                Opponent foe = Opponent.I;
                int caught = PlayerRig.I.Catches, done = Gym.I.Progress;
                yield return WaitFor(() => foe.State == Opponent.St.Strike, 8f);
                int side = foe.Current.Side;
                hands.Held = side == 0 ? new PilotInput { GuardHigh0 = true, Block0 = 0.5f, Depth0 = 0.7f, Phone0 = true } : new PilotInput { GuardHigh1 = true, Block1 = 0.5f, Depth1 = 0.7f, Phone1 = true };
                yield return WaitFor(() => PlayerRig.I.Catches > caught, 1f);
                if (n == 0) yield return Shot("18-catch");
                var answer = new PilotInput();
                answer.Press(1 - side, PunchType.Straight);
                hands.Held = answer;
                yield return null;
                hands.Held = default(PilotInput);
                yield return WaitFor(() => Gym.I.Progress > done, 0.6f);
                if (n == 0) yield return Shot("18-counter");
                Debug.Log("[ScrapJockey] catch " + (PlayerRig.I.Catches - caught) + " and counter " + (Gym.I.Progress - done) + ", purse " + PlayerRig.I.Pay.Label);
                yield return new WaitForSecondsRealtime(0.8f);
            }
            hands.Held = null;
            PlayerRig.I.Autoplay = false;
            yield return PadCheck.Run();

            // A quarrel over soup and the title, and what a full house makes of a heavy hit (RSB-T138).
            Arena.I.Fill(0.12f, 1);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Shot("18-house-small");
            Arena.I.Fill(1f, 1);
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Shot("18-house-full");
            Arena.I.React(1f, 0.5f);
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSecondsRealtime(i == 0 ? 0.1f : 0.2f);
                yield return Shot("18-house-reacts-" + i);
            }
            yield return new WaitForSecondsRealtime(2.5f);

            ToTitle();
            CreditsPage.Open();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("19-credits");
            CreditsPage.Close();
            SoundPage.Open();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("19-sound");

            Debug.Log("[ScrapJockey] self-test done");
            Application.Quit();
        }

        // ---------------------------------------------------------------- boxer gallery (-gallery DIR)

        /// <summary>
        /// Pictures every boxer (RSB-T13): its guards from the front, three-quarter and side, each punch it throws as
        /// the tell and the strike coming down the line at the camera, rocked, venting, celebrating and in a heap. Each
        /// picture is the robot alone on black at about the game's own pixel density, saved as
        /// DIR/n-name/nn-pose.png with an info.txt; tools/boxer-sheets.ps1 lays each boxer out on one sheet.
        /// </summary>
        IEnumerator GalleryScript()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            Match.I.Stop();
            Effects.I.Clear();
            AudioListener.volume = 0f;
            PlayerRig.I.Autoplay = false;
            PlayerRig.I.ResetForBout();
            PlayerRig.I.ShowPilot(false);
            Arena arena = FindAnyObjectByType<Arena>();
            if (arena != null) arena.gameObject.SetActive(false);

            const int Size = 320;
            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, antiAliasing = 1, name = "Gallery" };
            rt.Create();
            var camGo = new GameObject("GalleryCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 30f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.targetTexture = rt;
            var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            string[] kindName = { "jab", "hook", "uppercut", "body-blow" };

            for (int i = 0; i < Roster.All.Length; i++)
            {
                RobotDef def = Roster.All[i];
                Opponent op = Opponent.I;
                string dir = Path.Combine(galleryDir, (i + 1) + "-" + def.Name.ToLowerInvariant());
                Directory.CreateDirectory(dir);
                int n = 0;

                IEnumerator Snap(string label, float yaw = 0f, float settle = 0.5f, float reach = 0f)
                {
                    // reach: a strike seen from the side runs out toward the pilot (-Z); frame further out to keep the fist in.
                    var look = new Vector3(0f, 1.2f, -reach * 0.5f);
                    camGo.transform.position = look + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.1f, -4.7f - reach);
                    camGo.transform.LookAt(look);
                    yield return new WaitForSecondsRealtime(settle);
                    yield return new WaitForEndOfFrame();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    n++;
                    File.WriteAllBytes(Path.Combine(dir, n.ToString("00") + "-" + label + ".png"), tex.EncodeToPNG());
                }

                op.Setup(def);
                op.Assemble();
                yield return WaitFor(() => op.State == Opponent.St.Idle, 10f);

                op.Pose(Opponent.St.Idle, default, 0f, Guard.High);
                yield return Snap("guard-high");
                yield return Snap("guard-high-three-quarter", 40f);
                yield return Snap("guard-high-side", 90f);
                op.Pose(Opponent.St.Idle, default, 0f, Guard.Low);
                yield return Snap("guard-low");

                var moves = new System.Collections.Generic.List<string>();
                for (int k = 0; k < kindName.Length; k++)
                {
                    var kind = (AttackKind)k;
                    if (!op.Moves.Uses(kind)) continue;
                    Attack a = op.Sample(kind, kind == AttackKind.Jab ? 0 : 1);
                    moves.Add(kindName[k]);
                    op.Pose(Opponent.St.Windup, a, 0.85f);
                    yield return Snap(kindName[k] + "-tell");
                    op.Pose(Opponent.St.Strike, a, 0.75f);
                    yield return Snap(kindName[k] + "-strike", 0f, 0.25f);
                    yield return Snap(kindName[k] + "-strike-side", 90f, 0.05f, 1.4f);
                }
                // Its special (RSB-T37): the tell from the front and the side, then the punch.
                Attack big = op.SampleSpecial();
                op.Pose(Opponent.St.Windup, big, 0.9f);
                yield return Snap("special-tell");
                yield return Snap("special-tell-side", 90f, 0.05f, 0.6f);
                op.Pose(Opponent.St.Strike, big, 0.75f);
                yield return Snap("special-strike", 0f, 0.25f);
                if (op.Moves.Quirk.Does == Effect.Vent || op.Moves.Quirk.Does == Effect.Pose)
                {
                    op.Pose(Opponent.St.Taunt, default, 0.6f);
                    yield return Snap(op.Moves.Quirk.Tell.ToLowerInvariant().Replace(' ', '-'));
                }
                op.Pose(Opponent.St.Stagger, default, 0.2f);
                yield return Snap("rocked");
                op.Pose(Opponent.St.Victory, default, 0.5f);
                yield return Snap("victory");
                op.Unpose();
                op.KnockDown();
                yield return Snap("knocked-down", 25f, 2.2f);

                File.WriteAllText(Path.Combine(dir, "info.txt"),
                    def.Name + "\n" + def.Tagline + "\n" + op.Moves.Special.Name +
                    "\n" + string.Join(", ", moves).ToUpperInvariant() + "\n" + def.Tip + "\n");
                Debug.Log("[ScrapJockey] gallery " + def.Name + ": " + n + " pictures");
                op.Hide();
            }

            Debug.Log("[ScrapJockey] gallery done");
            Application.Quit();
        }
    }
}