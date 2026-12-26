using System;
using System.Collections.Generic;

namespace ScrapJockey
{
    /// <summary>What a side bet is judged on: a bout as the slate keeper sees it.</summary>
    public sealed class BoutTally
    {
        public struct Punch { public float At; public int Side; public PunchType Type; public PunchResult Result; }
        /// <summary>Every punch the jockey has landed, in order. A Rush's ten don't count.</summary>
        public readonly List<Punch> Landed = new List<Punch>();
        public float Seconds;
        public int Round, Taken, TakenInFirst, Blocks, Perfects, Evades, BestCombo, Downs, TheirDowns;
        /// <summary>It was hit before it had landed anything.</summary>
        public bool BeatenToIt;
        /// <summary>The bout is over, and how.</summary>
        public bool Over, Won, OnPoints;

        /// <summary>The most punches of a kind landed inside any stretch of that many seconds.</summary>
        public int MostIn(float seconds, Predicate<Punch> which)
        {
            int best = 0;
            for (int i = 0; i < Landed.Count; i++)
            {
                if (!which(Landed[i])) continue;
                int n = 0;
                for (int k = i; k < Landed.Count && Landed[k].At - Landed[i].At <= seconds; k++) if (which(Landed[k])) n++;
                best = Math.Max(best, n);
            }
            return best;
        }

        public int Count(Predicate<Punch> which)
        {
            int n = 0;
            foreach (Punch p in Landed) if (which(p)) n++;
            return n;
        }
    }

    public enum BetState { Open, Won, Lost }

    /// <summary>One line on the slate.</summary>
    public sealed class SideBet
    {
        public string Name, Line;
        public int Stake, Pays, Need;
        /// <summary>How far along it is, up to Need.</summary>
        public Func<BoutTally, int> Has;
        /// <summary>It can't be won any more.</summary>
        public Func<BoutTally, bool> Gone = t => false;
        /// <summary>Won by nothing going wrong: it's settled at the end, not on the way.</summary>
        public bool AtTheEnd;

        public bool Taken;
        public int Done;
        public BetState State;

        /// <summary>True on the call that settles it.</summary>
        public bool Judge(BoutTally t)
        {
            if (!Taken || State != BetState.Open) return false;
            Done = Math.Min(Need, Has(t));
            if (Gone(t)) State = BetState.Lost;
            else if (Done >= Need && (!AtTheEnd || t.Over)) State = BetState.Won;
            else if (t.Over) State = BetState.Lost;
            return State != BetState.Open;
        }
    }

    /// <summary>
    /// The slate (RSB-T86): three side bets chalked up before a bout that pays, a safe one, a fair one and a long one. The jockey takes any
    /// or none. A stake is owed out of that bout's purse, and all three together come to less than the smallest purse there is, so
    /// nobody ever leaves the Well owing.
    /// </summary>
    public static class SideBets
    {
        public const int SafeStake = 5, FairStake = 8, LongStake = 12;

        static SideBet B(int stake, int pays, string name, string line, int need, Func<BoutTally, int> has, Func<BoutTally, bool> gone = null, bool atEnd = false) =>
            new SideBet { Stake = stake, Pays = pays, Name = name, Line = line, Need = need, Has = has, Gone = gone ?? (t => false), AtTheEnd = atEnd };

        static bool Upper(BoutTally.Punch p) => p.Type == PunchType.Upper;
        static bool Hook(BoutTally.Punch p) => p.Type == PunchType.Hook;
        static bool Jab(BoutTally.Punch p) => p.Type == PunchType.Straight && p.Side == 0;
        static bool Cross(BoutTally.Punch p) => p.Type == PunchType.Straight && p.Side == 1;
        static bool Counter(BoutTally.Punch p) => p.Result == PunchResult.Counter;

        static List<SideBet> Safe() => new List<SideBet>
        {
            B(SafeStake, 8, "THREE UPPERCUTS", "Land three inside a minute", 3, t => t.MostIn(60f, Upper)),
            B(SafeStake, 8, "THREE CROSSES", "Land three inside a minute", 3, t => t.MostIn(60f, Cross)),
            B(SafeStake, 8, "FIVE BLOCKS", "Stop five on the gloves", 5, t => t.Blocks),
            B(SafeStake, 7, "FIRST TO LAND", "Hit it before it hits you", 1, t => t.Landed.Count, t => t.BeatenToIt),
        };

        static List<SideBet> Fair() => new List<SideBet>
        {
            B(FairStake, 18, "FIVE JABS", "Land five inside ten seconds", 5, t => t.MostIn(10f, Jab)),
            B(FairStake, 18, "SIX HOOKS", "Land six inside thirty seconds", 6, t => t.MostIn(30f, Hook)),
            B(FairStake, 18, "SEVEN STRAIGHT", "Seven landed in a row", 7, t => t.BestCombo),
            B(FairStake, 18, "SLIP FIVE", "Make it miss five times", 5, t => t.Evades),
            B(FairStake, 20, "DOWN IN THE FIRST", "Put it down in round one", 1, t => t.TheirDowns, t => t.Round > 1 && t.TheirDowns == 0),
            B(FairStake, 16, "ON YOUR FEET", "Never go down, win or lose", 1, t => 1, t => t.Downs > 0, true),
        };

        static List<SideBet> Long() => new List<SideBet>
        {
            B(LongStake, 40, "TWELVE STRAIGHT", "Twelve landed in a row", 12, t => t.BestCombo),
            B(LongStake, 40, "THREE COUNTERS", "Hit it three times as it swings", 3, t => t.Count(Counter)),
            B(LongStake, 40, "THREE PERFECT BLOCKS", "Three caught at the last moment", 3, t => t.Perfects),
            B(LongStake, 45, "INSIDE TWO ROUNDS", "Win before the third bell", 1, t => t.Over && t.Won && !t.OnPoints ? 1 : 0, t => t.Round > 2),
            B(LongStake, 45, "THREE BY THE FIRST BELL", "Hit three times at most in round one, and win", 1, t => 1, t => t.TakenInFirst > 3 || t.Over && !t.Won, true),
        };

        /// <summary>The next slate: roll(n) is 0 to n-1.</summary>
        public static SideBet[] Offer(Func<int, int> roll)
        {
            List<SideBet> a = Safe(), b = Fair(), c = Long();
            return new[] { a[roll(a.Count)], b[roll(b.Count)], c[roll(c.Count)] };
        }

        /// <summary>What a slate comes to once the bout is over: what the won ones pay, less the lost ones' stakes.</summary>
        public static int Net(IEnumerable<SideBet> slate)
        {
            int n = 0;
            foreach (SideBet b in slate) if (b.Taken) n += b.State == BetState.Won ? b.Pays : -b.Stake;
            return n;
        }
    }
}
