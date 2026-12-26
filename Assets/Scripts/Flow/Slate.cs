using System;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The slate for the bout that's coming or being boxed (RSB-T86): chalks up three side bets, watches the bout for the ones
    /// that were taken, and says what they came to. The rules are in SideBets.
    /// </summary>
    public sealed class Slate : MonoBehaviour
    {
        public static Slate I { get; private set; }

        public SideBet[] Bets { get; private set; } = new SideBet[0];
        /// <summary>Which row the page is on: a bet, or past the last of them the way to the ring.</summary>
        public int Row { get; private set; }
        /// <summary>What this bout pays, won or lost.</summary>
        public int IfWon { get; private set; }
        public int IfLost { get; private set; }

        BoutTally tally;
        PlayerRig heard;
        int takenBefore;

        void Awake() => I = this;

        /// <summary>A new slate for a bout that pays. place is how far up the docket or the ladder it is, from 0.</summary>
        public void Chalk(int place)
        {
            Bets = SideBets.Offer(n => UnityEngine.Random.Range(0, n));
            Row = Bets.Length;
            tally = null;
            IfWon = Condition.PurseFor(place, true);
            IfLost = Condition.PurseFor(place, false);
        }

        /// <summary>A bout that pays nothing has no slate.</summary>
        public void Wipe()
        {
            Bets = new SideBet[0];
            tally = null;
        }

        public bool AnyTaken => Array.Exists(Bets, b => b.Taken);

        public void Take(int i, bool on)
        {
            if (i < 0 || i >= Bets.Length || Bets[i].Taken == on) return;
            Bets[i].Taken = on;
            AudioHub.I.Play(on ? Sfx.Clink : Sfx.Back, 0.7f);
        }

        /// <summary>The page before the bell. True when it's time to box.</summary>
        public bool Tick(GameInput gi)
        {
            int n = Bets.Length + 1;
            if (gi.Up) { Row = (Row + n - 1) % n; AudioHub.I.Play(Sfx.Select, 0.5f); }
            if (gi.Down) { Row = (Row + 1) % n; AudioHub.I.Play(Sfx.Select, 0.5f); }
            if (Row >= Bets.Length) return gi.Confirm;
            if (gi.Confirm || gi.Left || gi.Right) Take(Row, !Bets[Row].Taken);
            return false;
        }

        /// <summary>A row was clicked. True when it was the way to the ring.</summary>
        public bool Click(int i)
        {
            Row = i;
            if (i >= Bets.Length) return true;
            Take(i, !Bets[i].Taken);
            return false;
        }

        /// <summary>The bell is about to go: from here the bets stand.</summary>
        public void Watch()
        {
            if (heard == null)
            {
                heard = PlayerRig.I;
                heard.Punched += Heard;
            }
            tally = AnyTaken ? new BoutTally() : null;
            takenBefore = 0;
        }

        void OnDestroy()
        {
            if (heard != null) heard.Punched -= Heard;
        }

        void Heard(PunchReport r)
        {
            if (tally == null || tally.Over || !r.Landed) return;
            tally.Landed.Add(new BoutTally.Punch { At = Match.I.FightSeconds, Side = r.Side, Type = r.Type, Result = r.Result });
        }

        void LateUpdate()
        {
            Match m = Match.I;
            if (tally == null || tally.Over || m == null || m.Demo || m.Driven || Game.I.State != Game.Mode.Bout || m.Phase == Match.Ph.None) return;
            See(m, m.Phase == Match.Ph.Result);
        }

        void See(Match m, bool over)
        {
            PlayerRig p = PlayerRig.I;
            if (p.TakenHits > takenBefore && tally.Landed.Count == 0) tally.BeatenToIt = true;
            takenBefore = p.TakenHits;
            tally.Seconds = m.FightSeconds;
            tally.Round = m.Round;
            tally.Taken = p.TakenHits;
            if (m.Round <= 1) tally.TakenInFirst = p.TakenHits;
            tally.Blocks = p.Blocks;
            tally.Perfects = p.Perfects;
            tally.Evades = p.Evades;
            tally.BestCombo = p.BestCombo;
            tally.Downs = m.PlayerKnockdowns;
            tally.TheirDowns = m.OppKnockdowns;
            tally.Over = over;
            tally.Won = over && m.Won;
            tally.OnPoints = over && m.ResultTitle == "DECISION";
            foreach (SideBet b in Bets)
            {
                if (!b.Judge(tally)) continue;
                bool won = b.State == BetState.Won;
                Debug.Log("[ScrapJockey] side bet " + b.Name + (won ? " won, +" + b.Pays : " lost, -" + b.Stake) + " at " + m.FightSeconds.ToString("0") + "s");
                if (over) continue;
                Hud.Popup(won ? b.Name + "  +" + b.Pays : b.Name + "  LOST");
                AudioHub.I.Play(won ? Sfx.Ready : Sfx.Back, 0.7f);
            }
        }

        /// <summary>Everything's settled, whether or not the last frame of the bout was seen; the answer is what it came to.</summary>
        public int Settle()
        {
            if (tally != null && !tally.Over) See(Match.I, true);
            return SideBets.Net(Bets);
        }
    }
}
