using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// What makes an exchange more than copying a marker: the all-in gap beside the safe one (RSB-T67). Only for the robots the
    /// game drives; between two people the server's rules stand.
    /// </summary>
    public sealed partial class Opponent
    {
        /// <summary>The gym turns these on for its lesson about them.</summary>
        public bool TeachAllIn { get; set; }

        Spot allIn;

        /// <summary>The all-in gap, while it's there, and how much of its time is left (1..0).</summary>
        public Spot AllInSpot => State == St.Opened && allIn != Spot.None && AllInLeft > 0f ? allIn : Spot.None;
        public float AllInLeft => openLen > 0f ? Mathf.Clamp01((openLeft / openLen - (1f - Openings.AllInFor)) / Openings.AllInFor) : 0f;
        /// <summary>The gap the last fitting punch went into, and whether that was an all-in.</summary>
        public Spot Found { get; private set; }
        public bool WentAllIn { get; private set; }

        bool Practice => Sparring || Dummy;

        /// <summary>How much is said about its gaps. The gym and a bout between two people always say it all.</summary>
        public Prompts.Level Prompt => Driven || Practice ? Prompts.Level.Keys : Prompts.For(Def);

        /// <summary>
        /// Every chain offers one at its second gap, and now and then again further on. Never at the last: the break is worth
        /// more there anyway.
        /// </summary>
        void OfferAllIn(int hand)
        {
            if (Practice && !TeachAllIn) return;
            if (Chain < 1 || Chain + 1 >= Def.Chain) return;
            if (Chain > 1 && !TeachAllIn && Random.value > 0.45f) return;
            Spot s = Openings.AllIn(open, 1 - hand);
            if (PlateOn && Openings.IsHead(s)) return;
            allIn = s;
        }

        /// <summary>Went for the all-in after it had closed: it has seen it coming, and it's already swinging.</summary>
        PunchResult TooLate()
        {
            Hud.Popup("TOO LATE");
            Flash(Anchor.Fist0, 0.8f);
            Flash(Anchor.Fist1, 0.8f);
            Charge.Gain(Charge.Blocked);
            StartAttack(CounterAttack(), 0.36f, 0);
            return PunchResult.Blocked;
        }
    }
}
