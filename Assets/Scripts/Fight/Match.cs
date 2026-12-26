using System;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// One bout (RSB-T2): the robot assembles, then three one-minute rounds. A robot that runs out of armour is knocked
    /// down and counted; it may pull itself back together before ten. You get up by hammering the punch keys before
    /// the count runs out. Three knockdowns end it as a T.K.O.; if the last bell rings with both standing, the judges
    /// score damage dealt plus knockdowns.
    /// </summary>
    public sealed class Match : MonoBehaviour
    {
        public enum Ph { None, Intro, RoundCall, Fight, OppDown, PlayerDown, RoundEnd, Result }

        public static Match I { get; private set; }

        public const int Rounds = 3;
        public const float RoundLength = 60f;

        public Ph Phase { get; private set; } = Ph.None;
        public float PhaseTime { get; private set; }
        public int Round { get; private set; }
        public float TimeLeft { get; private set; }
        public int Count { get; private set; }
        public float Mash { get; private set; }
        public float MashNeed { get; private set; }
        public int OppKnockdowns { get; private set; }
        public int PlayerKnockdowns { get; private set; }
        public float PlayerPoints { get; private set; }
        public float OppPoints { get; private set; }
        public bool Won { get; private set; }
        public string ResultTitle { get; private set; } = "";
        public string ResultSub { get; private set; } = "";
        public float FightSeconds { get; private set; }
        /// <summary>When the robot first went down, in seconds of boxing; 0 if it hasn't.</summary>
        public float FirstDown { get; private set; }
        /// <summary>What the corner would fix, at the end of a round.</summary>
        public string Advice { get; private set; } = "";
        public bool Demo { get; private set; }
        public RobotDef Def { get; private set; }

        public bool Live => Phase == Ph.Fight;
        public bool InBout => Phase != Ph.None;

        Action<bool> onDone;
        float countTimer, lastOppHp, lastPlayerHp;
        int oppGetUpAt;
        bool rising, doneSent;

        void Awake() => I = this;

        public void Begin(RobotDef def, bool demo, Action<bool> done)
        {
            Driven = false;
            Def = def;
            Demo = demo;
            onDone = done;
            doneSent = false;
            Round = 0;
            OppKnockdowns = PlayerKnockdowns = 0;
            PlayerPoints = OppPoints = 0f;
            FightSeconds = FirstDown = 0f;
            rising = false;

            Opponent.I.Setup(def);
            Opponent.I.Assemble();
            PlayerRig.I.ResetForBout();
            PlayerRig.I.Controls = false;
            lastOppHp = Opponent.I.Hp;
            lastPlayerHp = PlayerRig.I.Hp;
            AudioHub.I.PlayMusic(def.Music);
            AudioHub.I.Crowd(0.55f);
            // The demo bout behind the title calls RUSH!, EVADE, PLATE CRACKED! too; they'd flash up in a real bout
            // started within a second of leaving the title.
            if (!demo) { Hud.ClearTransient(); Hud.Banner(def.Name, def.Tagline, 2.6f); }
            Set(Ph.Intro);
        }

        /// <summary>Abandons the bout (to the title).</summary>
        public void Stop()
        {
            Driven = false;
            Set(Ph.None);
            onDone = null;
            PlayerRig.I.Controls = false;
            Opponent.I.Active = false;
            AudioHub.I.Crowd(0f);
        }

        /// <summary>Hooks for the HUD's crowd and stats; damage itself is read from the health totals.</summary>
        public void Note(bool landed = false, bool evaded = false, float playerHit = 0f)
        {
            if (landed || evaded) AudioHub.I.Crowd(0.75f);
        }

        /// <summary>The server is refereeing (RSB-T56): this only passes on what it says, for the screens.</summary>
        public bool Driven { get; private set; }

        public void Follow(Ph phase, int round, float timeLeft, int count, float rising, int mine, int theirs)
        {
            if (!Driven || phase != Phase) Set(phase);
            Driven = true;
            Demo = false;
            Round = round;
            TimeLeft = timeLeft;
            Count = count;
            Mash = rising;
            MashNeed = 1f;
            PlayerKnockdowns = mine;
            OppKnockdowns = theirs;
        }

        void Set(Ph p)
        {
            Phase = p;
            PhaseTime = 0f;
        }

        void StartRound(int n)
        {
            Round = n;
            TimeLeft = RoundLength;
            Opponent.I.Neutral();
            // Each round starts from the centre, square on.
            Opponent.I.ResetPosition();
            PlayerRig.I.ResetPosition();
            if (!Demo) Hud.Banner("ROUND " + n, n == Rounds ? "FINAL ROUND" : "", 1.3f);
            Set(Ph.RoundCall);
        }

        void Fight()
        {
            Opponent.I.Active = true;
            PlayerRig.I.Controls = true;
            Set(Ph.Fight);
        }

        void Update()
        {
            if (Phase == Ph.None) return;
            if (Driven) { PhaseTime += Time.deltaTime; return; }
            // Paused: the pause menu's keys (W/S, arrows) double as punch keys and must not fill the get-up meter.
            if (Juice.I != null && Juice.I.Paused) return;
            float dt = Time.deltaTime;
            PhaseTime += dt;
            Opponent op = Opponent.I;
            PlayerRig pl = PlayerRig.I;

            // Points: damage dealt either way, whatever caused it.
            if (op.Hp < lastOppHp) PlayerPoints += lastOppHp - op.Hp;
            if (pl.Hp < lastPlayerHp) OppPoints += lastPlayerHp - pl.Hp;
            lastOppHp = op.Hp;
            lastPlayerHp = pl.Hp;

            switch (Phase)
            {
                case Ph.Intro:
                    if (op.State == Opponent.St.Idle && PhaseTime > 2.4f) StartRound(1);
                    break;

                case Ph.RoundCall:
                    if (PhaseTime >= 1.3f)
                    {
                        AudioHub.I.Play(Sfx.Bell);
                        if (!Demo) Hud.Callout("FIGHT!");
                        Fight();
                    }
                    break;

                case Ph.Fight:
                    TimeLeft -= dt;
                    FightSeconds += dt;
                    AudioHub.I.Crowd(0.5f + (1f - op.Hp / op.MaxHp) * 0.2f);
                    if (op.Hp <= 0f) OppDown();
                    else if (pl.Hp <= 0f) PlayerDown();
                    else if (TimeLeft <= 0f) EndRound();
                    else { op.Mend(dt); pl.Mend(dt); }
                    break;

                case Ph.OppDown:
                    if (rising)
                    {
                        if (op.State == Opponent.St.Idle)
                        {
                            rising = false;
                            if (!Demo) Hud.Callout("FIGHT!");
                            Fight();
                        }
                        break;
                    }
                    if (Tick(dt))
                    {
                        if (Count == oppGetUpAt)
                        {
                            rising = true;
                            op.Rise(OppKnockdowns == 1 ? 0.55f : 0.35f);
                            AudioHub.I.Play(Sfx.Ready, 0.7f, 0.8f);
                        }
                        else if (Count >= 10) Finish(true, "K.O.!", op.Def.Name + " stayed down");
                    }
                    break;

                case Ph.PlayerDown:
                    if (pl.MashPressed) Mash += 1f;
                    Mash = Mathf.Max(0f, Mash - dt * 1.6f);
                    if (Mash >= MashNeed)
                    {
                        pl.GetUp(PlayerKnockdowns == 1 ? 0.5f : 0.35f);
                        op.Neutral();
                        if (!Demo) Hud.Callout("FIGHT!");
                        Fight();
                        break;
                    }
                    if (Tick(dt) && Count >= 10)
                    {
                        op.Celebrate();
                        Finish(false, "K.O.", "Your frame couldn't get up");
                    }
                    break;

                case Ph.RoundEnd:
                    if (PhaseTime >= StoryMode.I.Rest(Round) || StoryMode.I.RestOver)     // the corner talks in a story bout (RSB-T49)
                    {
                        if (Round < Rounds)
                        {
                            pl.HealBetweenRounds(0.35f);
                            op.HealBetweenRounds(0.2f);
                            lastOppHp = op.Hp;
                            lastPlayerHp = pl.Hp;
                            StartRound(Round + 1);
                        }
                        else Decision();
                    }
                    break;

                case Ph.Result:
                    bool skip = !Demo && PhaseTime > 1.6f && GameInput.I != null && GameInput.I.Confirm;
                    if (!doneSent && (PhaseTime > (Demo ? 3f : Won || Trials.On ? 5f : 10f) || skip))
                    {
                        doneSent = true;
                        Action<bool> cb = onDone;
                        cb?.Invoke(Won);
                    }
                    break;
            }
        }

        /// <summary>Advances the count once a second; true on the frame the number changes.</summary>
        bool Tick(float dt)
        {
            countTimer -= dt;
            if (countTimer > 0f) return false;
            countTimer = 1f;
            Count++;
            AudioHub.I.Play(Sfx.Count, 0.9f, Count >= 8 ? 1.2f : 1f);
            return true;
        }

        void OppDown()
        {
            if (OppKnockdowns++ == 0) FirstDown = FightSeconds;
            PlayerPoints += 20f;
            PlayerRig.I.Controls = false;
            AudioHub.I.Play(Sfx.Cheer);
            AudioHub.I.Crowd(1f);
            if (OppKnockdowns >= 3)
            {
                Opponent.I.KnockOut();
                Finish(true, "T.K.O.!", "Three knockdowns");
                return;
            }
            Opponent.I.KnockDown();
            Count = 0;
            countTimer = 1.3f;
            rising = false;
            oppGetUpAt = OppKnockdowns == 1 ? UnityEngine.Random.Range(3, 7) : UnityEngine.Random.Range(6, 10);
            if (UnityEngine.Random.value < 0.12f * OppKnockdowns) oppGetUpAt = 99;   // sometimes it just stays down
            if (!Demo) Hud.Callout("DOWN!");
            Set(Ph.OppDown);
        }

        void PlayerDown()
        {
            PlayerKnockdowns++;
            OppPoints += 20f;
            Opponent.I.Active = false;
            Opponent.I.Neutral();
            PlayerRig.I.Controls = false;
            PlayerRig.I.KnockDown();
            AudioHub.I.Play(Sfx.Cheer, 0.7f, 0.8f);
            if (PlayerKnockdowns >= 3)
            {
                Opponent.I.Celebrate();
                Finish(false, "T.K.O.", "Three knockdowns");
                return;
            }
            Count = 0;
            countTimer = 1.3f;
            Mash = 0f;
            MashNeed = 8f + PlayerKnockdowns * 6f;
            Set(Ph.PlayerDown);
        }

        void EndRound()
        {
            AudioHub.I.Play(Sfx.Bell);
            Opponent.I.Active = false;
            Opponent.I.Neutral();
            PlayerRig.I.Controls = false;
            Advice = Round < Rounds ? CornerAdvice(PlayerRig.I, Opponent.I) : "";
            if (!Demo) Hud.Banner("END OF ROUND " + Round, Advice, Mathf.Min(2.6f, StoryMode.I.Rest(Round)));
            Set(Ph.RoundEnd);
        }

        /// <summary>The corner's one thing to fix, from how the bout has gone so far.</summary>
        static string CornerAdvice(PlayerRig pl, Opponent op)
        {
            // Its special is what hurts most, so that comes first; then, if nothing's badly wrong, what gives it away (RSB-T37).
            if (op.SpecialCaught > op.SpecialAnswered) return op.Moves.Special.Name + ". " + op.Moves.Special.Advice;
            if (pl.Thrown < 8) return "Let your hands go";
            if (pl.AverageBalance < 0.65f) return "You're doubling up one side. Left, right, left";
            if (pl.TakenHits > pl.Blocks + pl.Evades) return "Watch which way the fist winds up, then move";
            if (pl.Landed < pl.Thrown * 0.4f) return "Stop hitting its guard. Block, then hit the gap it leaves";
            if (Match.I.Round == 1) return op.Moves.Quirk.Advice;
            if (pl.BestCombo < 4) return "Hit the gap, then look for the next one";
            return "Good feet. Keep cycling your hands";
        }

        void Decision()
        {
            bool won = PlayerPoints > OppPoints;
            if (!won) Opponent.I.Celebrate();
            Finish(won, "DECISION", Mathf.RoundToInt(PlayerPoints) + " - " + Mathf.RoundToInt(OppPoints) + (won ? " to you" : " to " + Def.Name));
        }

        void Finish(bool won, string title, string sub)
        {
            Won = won;
            ResultTitle = title;
            ResultSub = sub;
            Opponent.I.Active = false;
            PlayerRig.I.Controls = false;
            AudioHub.I.Play(won ? Sfx.Fanfare : Sfx.Lose);
            AudioHub.I.Crowd(won ? 1f : 0.4f);
            Set(Ph.Result);
        }
    }
}
