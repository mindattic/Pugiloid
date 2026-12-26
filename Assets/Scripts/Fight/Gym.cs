using System;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The gym (RSB-T19): short lessons against a robot that stands open, one idea at a time - each punch and the way it
    /// turns the feet, then the one-two, then balance held over a run, then a full combination - and last sparring:
    /// blocking and slipping, then answering through the openings that leaves. After them the robot stands there to be hit for as long as you like.
    /// </summary>
    public sealed class Gym : MonoBehaviour
    {
        public static Gym I { get; private set; }

        sealed class Lesson
        {
            public string Title, Body;
            public Func<string> Keys;
            public int Goal;
            /// <summary>What a punch does to the count: +1, 0, or -1 to start it again.</summary>
            public Func<PunchReport, int> Score;
            public bool Sparring;
            /// <summary>Counts blocks and evasions rather than punches.</summary>
            public bool Defence;
            /// <summary>The robot offers the all-in gap (RSB-T67).</summary>
            public bool AllIn;
            /// <summary>The robot throws only hooks (RSB-T134).</summary>
            public bool Hooks;
        }

        /// <summary>The lesson it opens on (-gym N on the command line).</summary>
        public int First;
        public bool On { get; private set; }
        public bool Ready { get; private set; }
        public bool Passed { get; private set; }
        public int Progress { get; private set; }

        bool Done => index >= lessons.Length;
        public int Goal => !Ready || Done ? 0 : lessons[index].Goal;
        public string Header => Story ? "THE WELL   PRACTICE" : Done ? "THE GYM" : "THE GYM   LESSON " + (index + 1) + " OF " + lessons.Length;
        public string Title => !Ready ? "" : Done ? "FREE WORK" : Passed && !Story ? "GOOD" : lessons[index].Title;
        public string Body => !Ready ? "" : Done ? "That's everything. Work the combinations, or go and win the circuit." : lessons[index].Body;
        public string Keys => !Ready || Done ? "" : lessons[index].Keys();

        /// <summary>The story opens here (RSB-T70): four lessons with Bettany talking in your ear, and then it's over.</summary>
        public bool Story { get; private set; }
        /// <summary>That practice has been boxed through.</summary>
        public bool StoryDone => Story && On && Ready && Done;

        Lesson[] lessons, gym, practice;
        int index, lastSide, defenceFrom;
        float passedFor;

        static string K(int side, PunchType t) => GameInput.I != null ? GameInput.I.PunchLabel(side, t) : "";
        static string Both(PunchType t) => K(0, t) + "   AND   " + K(1, t);
        static string OneTwo => K(0, PunchType.Straight) + ",   " + K(1, PunchType.Straight);

        static string GuardKeys() => UnityEngine.InputSystem.Gamepad.current != null
            ? "BLOCK  " + Binds.PadName(Act.BlockLeft) + " / " + Binds.PadName(Act.BlockRight) + ", OR HOLD " + Binds.PadName(Act.Block) + " AND PUSH A STICK     DODGE  HOLD " + Binds.PadName(Act.Dodge) + " AND FLICK"
            : "BLOCK  HOLD " + Binds.KeyName(Act.Block) + " WITH A HAND'S KEYS     DODGE  HOLD " + Binds.KeyName(Act.Dodge) + " WITH " + Binds.KeyName(Act.LeftHook) + " / " + Binds.KeyName(Act.LeftPhone);

        static string CatchKeys()
        {
            bool pad = UnityEngine.InputSystem.Gamepad.current != null;
            return pad ? "FLICK THAT STICK INWARD,   THEN FLICK THE OTHER ONE UP" : Binds.KeyName(Act.LeftPhone) + ", THEN " + K(1, PunchType.Straight) + "     OR     " + Binds.KeyName(Act.RightPhone) + ", THEN " + K(0, PunchType.Straight);
        }

        static string OpenKeys()
        {
            Spot s = Opponent.I.OpenSpot, all = Opponent.I.AllInSpot;
            if (all != Spot.None) return Openings.NameOf(s) + "   " + OpeningKeys.Of(s) + "      ALL IN   " + OpeningKeys.Of(all);
            Spot other = Opponent.I.BesideSpot;
            if (other != Spot.None) return Openings.NameOf(s) + "   " + OpeningKeys.Of(s) + "      OR   " + Openings.NameOf(other) + "   " + OpeningKeys.Of(other);
            return s == Spot.None ? "BLOCK OR SLIP, THEN ANSWER" : Openings.NameOf(s) + "   " + OpeningKeys.Of(s);
        }

        void Awake()
        {
            I = this;
            gym = new[]
            {
                new Lesson { Title = "THE JAB", Goal = 3, Body = "Your lead hand, straight out. It turns your feet a little to the right and winds the cross.",
                    Keys = () => K(0, PunchType.Straight), Score = r => Is(r, 0, PunchType.Straight) },
                new Lesson { Title = "THE CROSS", Goal = 3, Body = "Your rear hand, straight out. It turns your feet hard to the left. Let them settle, or jab in between.",
                    Keys = () => K(1, PunchType.Straight), Score = r => Is(r, 1, PunchType.Straight) },
                new Lesson { Title = "HOOKS", Goal = 4, Body = "Round the side, from close in. Swap sides each time: the second hook turns your feet back.",
                    Keys = () => Both(PunchType.Hook), Score = r => Swapped(r, PunchType.Hook) },
                new Lesson { Title = "UPPERCUTS", Goal = 4, Body = "Up into the body, under a high guard. Swap sides each time.",
                    Keys = () => Both(PunchType.Upper), Score = r => Swapped(r, PunchType.Upper) },
                new Lesson { Title = "THE ONE-TWO", Goal = 3, Body = "Jab, then cross. Press the cross early if you like: it waits for your feet to plant.",
                    Keys = () => OneTwo, Score = r => r.Landed && (r.Combination == "ONE-TWO" || r.Combination == "DOUBLE JAB, CROSS") ? 1 : 0 },
                new Lesson { Title = "BALANCE", Goal = 6, Body = "Land six in a row with the marker in the lit middle. Left, right, left, right keeps it there.",
                    Keys = () => "ANY PUNCH, OTHER HAND EACH TIME", Score = Balanced },
                new Lesson { Title = "ONE-TWO-THREE-TWO", Goal = 2, Body = "Jab, cross, left hook, cross. Each punch winds the next, and the last one lands with everything.",
                    Keys = () => OneTwo + ",   " + K(0, PunchType.Hook) + ",   " + K(1, PunchType.Straight),
                    Score = r => r.Landed && r.Combination == "ONE-TWO-THREE-TWO" ? 1 : 0 },
                new Lesson { Title = "DEFENCE", Goal = 4, Sparring = true, Defence = true, Body = "It swings back now. Read the fist as it winds up, then block that side or lean. A deeper block stops more, but that hand is slower to punch.",
                    Keys = GuardKeys, Score = r => 0 },
                new Lesson { Title = "THE OPENING", Goal = 4, Sparring = true, Body = "Block it and its arm stays out: go over it with a straight, or under it. A hook on that side hits the arm.",
                    Keys = OpenKeys, Score = r => r.Result == PunchResult.Opening ? 1 : 0 },
                new Lesson { Title = "CATCH AND COUNTER", Goal = 3, Sparring = true, Hooks = true, Body = "Only hooks now. Hold the phone on the side it comes from, glove to your ear, then punch straight back.",
                    Keys = CatchKeys, Score = r => r.Landed && r.Caught ? 1 : 0 },
                new Lesson { Title = "THE DANCE", Goal = 2, Sparring = true, Body = "Hit the gap and it moves, and that opens the next. Follow it to the end twice. The chin hurts most.",
                    Keys = OpenKeys, Score = r => r.Result == PunchResult.Opening && Opponent.I.Chain >= Opponent.I.ChainMax ? 1 : 0 },
                new Lesson { Title = "ALL IN", Goal = 2, Sparring = true, AllIn = true, Body = "A second gap, in a diamond, hurts far more but ends the chain. Miss it and you're hit back.",
                    Keys = OpenKeys, Score = r => r.Result == PunchResult.Opening && Opponent.I.WentAllIn ? 1 : 0 },
                new Lesson { Title = "THE FUNDAMENTALS", Goal = 1, Body = "Jab, cross, lean right and roll under to the left, left hook, right hook, jab, jab, right uppercut.",
                    Keys = () => OneTwo + ",   UNDER,   " + K(0, PunchType.Hook) + ",   " + K(1, PunchType.Hook) + ",   " + K(0, PunchType.Straight) + ",   " + K(0, PunchType.Straight) + ",   " + K(1, PunchType.Upper),
                    Score = r => r.Landed && r.Combination == "FUNDAMENTALS" ? 1 : 0 },
            };
            practice = new[]
            {
                new Lesson { Title = "BETTANY", Goal = 1, Body = "\"This is the practice frame. Yours isn't finished. Put your left hand out. That's all I want.\"",
                    Keys = () => K(0, PunchType.Straight), Score = r => Is(r, 0, PunchType.Straight) },
                new Lesson { Title = "BETTANY", Goal = 1, Body = "\"Now the right behind it. Left, right. Stand right, and the rest is arithmetic.\"",
                    Keys = () => OneTwo, Score = r => r.Landed && r.Side == 1 && PlayerRig.I.Combo > 1 ? 1 : 0 },
                new Lesson { Title = "BETTANY", Goal = 1, Sparring = true, Defence = true, Body = "\"It hits back now. See which fist goes back, and get your hand up on that side.\"",
                    Keys = GuardKeys, Score = r => 0 },
                new Lesson { Title = "BETTANY", Goal = 2, Sparring = true, Body = "\"It threw, so it left a gap. Put one in it, and look where it opens next.\"",
                    Keys = OpenKeys, Score = r => r.Result == PunchResult.Opening ? 1 : 0 },
            };
            lessons = gym;
        }

        void Start() => PlayerRig.I.Punched += OnPunch;

        void OnDestroy()
        {
            if (PlayerRig.I != null) PlayerRig.I.Punched -= OnPunch;
        }

        public void Begin(bool story = false)
        {
            Story = story;
            lessons = story ? practice : gym;
            On = true;
            Ready = false;
            Opponent.I.Setup(Roster.All[0]);
            Opponent.I.Assemble();
            PlayerRig.I.ResetForBout();
            PlayerRig.I.NoRush = true;
            PlayerRig.I.Controls = false;
            AudioHub.I.PlayMusic(3);
            AudioHub.I.Crowd(0f);
            index = 0;
            Progress = 0;
            Passed = false;
        }

        public void Stop()
        {
            if (!On) return;
            On = Ready = Story = false;
            PlayerRig.I.Controls = false;
            PlayerRig.I.NoRush = false;
            Opponent.I.SetGym(false, false);
            Opponent.I.TeachAllIn = Opponent.I.TeachHooks = false;
            Opponent.I.Active = false;
        }

        /// <summary>Goes to the lesson of that name, for the self-test.</summary>
        public void GoTo(string title) => StartLesson(Array.FindIndex(lessons, l => l.Title == title));

        void StartLesson(int i)
        {
            index = i;
            Progress = 0;
            Passed = false;
            lastSide = -1;
            bool spar = !Done && lessons[i].Sparring;
            Opponent.I.SetGym(!spar, spar);
            Opponent.I.TeachAllIn = !Done && lessons[i].AllIn;
            Opponent.I.TeachHooks = !Done && lessons[i].Hooks;
            defenceFrom = PlayerRig.I.Blocks + PlayerRig.I.Evades;
            PlayerRig.I.NoRush = !Done;
        }

        void Update()
        {
            if (!On || Juice.I.Paused) return;
            AudioHub.I.Crowd(0f);
            if (!Ready)
            {
                if (Opponent.I.State != Opponent.St.Idle) return;
                Ready = true;
                Opponent.I.Active = true;
                PlayerRig.I.Controls = true;
                AudioHub.I.Play(Sfx.Bell);
                StartLesson(Mathf.Clamp(First, 0, lessons.Length));
                First = 0;
                return;
            }
            PlayerRig.I.HealBetweenRounds(1f);
            if (Done) return;

            if (GameInput.I.Skip)
            {
                AudioHub.I.Play(Sfx.Select);
                StartLesson(index + 1);
                return;
            }
            if (Passed)
            {
                passedFor -= Time.deltaTime;
                if (passedFor <= 0f) StartLesson(index + 1);
                return;
            }
            if (lessons[index].Defence)
                Count(PlayerRig.I.Blocks + PlayerRig.I.Evades - defenceFrom);
        }

        void OnPunch(PunchReport r)
        {
            if (!On || !Ready || Done || Passed || lessons[index].Defence) return;
            int add = lessons[index].Score(r);
            if (add < 0)
            {
                if (Progress > 0) Hud.Popup("START AGAIN");
                Progress = 0;
            }
            else if (add > 0) Count(Progress + 1);
        }

        void Count(int n)
        {
            Progress = Mathf.Min(n, lessons[index].Goal);
            if (Progress < lessons[index].Goal) return;
            Passed = true;
            passedFor = 1.4f;
            AudioHub.I.Play(Sfx.Advance);
        }

        static int Is(PunchReport r, int side, PunchType t) => r.Landed && r.Side == side && r.Type == t ? 1 : 0;

        int Swapped(PunchReport r, PunchType t)
        {
            if (!r.Landed || r.Type != t || r.Side == lastSide) return 0;
            lastSide = r.Side;
            return 1;
        }

        static int Balanced(PunchReport r) => r.Landed && r.Balance >= Feet.GoodBalance && PlayerRig.I.Combo > 0 ? 1 : -1;
    }
}
