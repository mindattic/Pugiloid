using System;

namespace ScrapJockey
{
    /// <summary>
    /// The coil and the weight (RSB-T10): what's behind a punch comes from the stance it starts in, and every punch leaves
    /// the body wound for another.
    /// </summary>
    public sealed class Stance
    {
        const float CoilRest = 0.2f, WeightRest = -0.1f;

        /// <summary>-1 lead (left) hand loaded .. +1 rear (right) hand loaded.</summary>
        public float Coil { get; private set; } = CoilRest;
        /// <summary>-1 back on the rear foot .. +1 forward over the lead foot.</summary>
        public float Weight { get; private set; } = WeightRest;
        float measure;                 // a jab has just found the range
        float outside, outsideDir;     // just come up from rolling under, past the other one's shoulder

        /// <summary>
        /// Leaned one way and gone under to the other: up outside the punch, wound all the way, with nothing in the way of the hook on that side
        /// (RSB-T123). It lasts most of a second and is worth one hook.
        /// </summary>
        public bool Outside(int side) => outside > 0f && (side == 0 ? outsideDir < 0f : outsideDir > 0f);
        const float OutsideFor = 0.8f, OutsideLoad = 2.4f;

        public bool Loaded(int side) => side == 1 ? Coil > 0.55f : Coil < -0.55f;

        public void Reset()
        {
            Coil = CoilRest;
            Weight = WeightRest;
            measure = outside = 0f;
        }

        public void Tick(float dt)
        {
            if (measure > 0f) measure -= dt;
            if (outside > 0f) outside -= dt;
        }

        /// <summary>How much of the body is behind this punch, from the stance it starts in (about 0.5 to 1.6).</summary>
        public float LoadFor(int side, PunchType t, float duck, float lean)
        {
            if (t == PunchType.Hook && Outside(side)) return OutsideLoad;
            float load;
            bool lead = side == 0;
            switch (t)
            {
                case PunchType.Straight:
                    load = lead ? 0.85f + 0.15f * (1f - Num.Abs(Weight))
                                : 0.5f + 0.9f * Num.Max(0f, Coil) + 0.2f * Num.Max(0f, -Weight) + (measure > 0f ? 0.25f : 0f);
                    break;
                case PunchType.Hook:
                    load = lead ? 0.5f + 1.0f * Num.Max(0f, -Coil) + 0.2f * Num.Max(0f, Weight)
                                : 0.5f + 0.8f * Num.Max(0f, Coil) + 0.15f * Num.Max(0f, -Weight);
                    break;
                default:
                    load = lead ? 0.5f + 0.5f * duck + 0.5f * Num.Max(0f, -lean) + 0.3f * Num.Max(0f, -Coil)
                                : 0.5f + 0.5f * duck + 0.5f * Num.Max(0f, lean) + 0.3f * Num.Max(0f, Coil);
                    break;
            }
            return Num.Clamp(load, 0.4f, 1.7f);
        }

        /// <summary>Where the punch leaves the body: each one winds the next.</summary>
        public void Recoil(int side, PunchType t)
        {
            outside = 0f;
            bool lead = side == 0;
            switch (t)
            {
                case PunchType.Straight:
                    if (lead) { Toward(0.7f, 0.6f, 0.25f, 0.5f); measure = 0.7f; }
                    else Toward(-0.7f, 0.9f, 0.7f, 0.8f);
                    break;
                case PunchType.Hook:
                    if (lead) Toward(0.9f, 0.9f, -0.35f, 0.85f);
                    else Toward(-0.75f, 0.9f, 0.35f, 0.6f);
                    break;
                default:
                    if (lead) Toward(0.5f, 0.7f, 0f, 0.5f);
                    else Toward(-0.5f, 0.7f, 0.1f, 0.5f);
                    break;
            }
        }

        void Toward(float coil, float howFar, float weight, float howMuch)
        {
            Coil = Num.Lerp(Coil, coil, howFar);
            Weight = Num.Lerp(Weight, weight, howMuch);
        }

        /// <summary>A step forward carries the weight onto the lead foot; a step back sits it on the rear.</summary>
        public void Step(float forward, float dt) => Weight = Num.MoveTowards(Weight, forward * 0.35f, dt * 1.2f);

        /// <summary>Out of a roll fully wound on the side it ends on, square on both feet.</summary>
        public void Rolled(float dir)
        {
            Coil = dir;
            Weight = 0f;
            outside = OutsideFor;
            outsideDir = dir;
        }

        /// <summary>Catch and shoot: a block on one side cocks the free hand to answer.</summary>
        public void Caught(int side) => Coil = Num.Lerp(Coil, side == 0 ? 0.75f : -0.75f, 0.6f);

        /// <summary>Hit, and knocked back onto the heels.</summary>
        public void Rocked() => Weight = Num.Lerp(Weight, -0.3f, 0.5f);

        /// <summary>The stance drifts home unless a lean or a weight shift holds it on a side.</summary>
        public void Settle(float lean, float push, bool stepping, float dt)
        {
            float side = Num.Abs(lean) > 0.3f ? lean * 0.8f : 0f;
            float w = Num.Clamp(push, -1f, 1f);
            if (Num.Abs(w) > 0.2f) side = Num.Clamp(side + w * 0.85f, -1f, 1f);
            if (side != 0f) Coil = Num.MoveTowards(Coil, side, dt * 3f);
            else Coil = Num.MoveTowards(Coil, CoilRest, dt * 0.7f);
            if (Num.Abs(w) > 0.2f) Weight = Num.MoveTowards(Weight, -w * 0.5f, dt * 2f);
            else if (!stepping) Weight = Num.MoveTowards(Weight, WeightRest, dt * 0.45f);
        }
    }

    /// <summary>What happened to the upper body in one step, for whoever makes the noises.</summary>
    [Flags]
    public enum Swayed { No = 0, Leaned = 1, Rolled = 2, RolledOut = 4, WentUnder = 8 }

    /// <summary>What a pilot is asking of the upper body.</summary>
    public struct SwayInput
    {
        public bool LeanLeft, LeanRight;           // pressed now
        public bool LeanLeftHeld, LeanRightHeld;
        public float Crouch, Tall;                 // 0..1
        public float Push;                         // weight: -1 onto the lead foot .. +1 onto the rear
        public bool Stepping;
    }

    /// <summary>Leans, rolls and the crouch (RSB-T10, RSB-T30): leaning the other way from a lean rolls under.</summary>
    public sealed class Sway
    {
        const float RollTime = 0.3f;
        /// <summary>
        /// A lean is a quick slip and comes back by itself, held or not (RSB-T121): the head is off the line for about a quarter of a second,
        /// so it has to be timed to the punch. The hands stay where they are, and can throw all the way through it.
        /// </summary>
        const float SlipTime = 0.26f, SlipOut = 10f, SlipBack = 7f, SlipRest = 0.16f;
        /// <summary>How long ago the last lean set off, in seconds.</summary>
        public float Since { get; private set; } = 9f;
        float rest, lastDir;
        /// <summary>How long after a lean the other button still goes under from it.</summary>
        const float UnderWithin = 0.5f;

        public float Lean { get; private set; }
        public float Tall { get; private set; }
        public bool Rolling => rollT > 0f;
        public bool Ducking => DuckAmount > 0.6f;
        /// <summary>Slipped off the line: the head is well out to one side (and not mid-roll, which counts as ducking).</summary>
        public bool Evading => Num.Abs(Lean) > 0.55f && RollDip < 0.6f;
        public float DuckAmount => Num.Max(duck, RollDip);
        /// <summary>A roll dips under and comes back up: deepest halfway across.</summary>
        float RollDip => rollT > 0f ? Num.Sin((1f - rollT / RollTime) * Num.PI) : 0f;
        float duck, leanDir, leanMin, rollT, rollDir;

        public void Reset() => Lean = leanDir = leanMin = rollT = duck = Tall = rest = 0f;

        /// <summary>Knocked down: whatever it was in the middle of is over.</summary>
        public void LetGo() => rollT = leanDir = 0f;

        /// <param name="rushing">A flurry holds the body where it is.</param>
        public Swayed Tick(SwayInput inp, bool rushing, Stance stance, Feet feet, float dt)
        {
            Swayed did = Swayed.No;
            Since += dt;
            if (leanDir == 0f && Num.Abs(Lean) < 0.05f) rest = Num.Max(0f, rest - dt);
            float d = inp.LeanLeft ? -1f : 1f;
            bool under = Lean * d < -0.4f || lastDir * d < 0f && Since < UnderWithin;
            // Not again to the same side until it's back up: hammering the button is no way to dodge.
            if (!rushing && (inp.LeanLeft || inp.LeanRight) && rollT <= 0f && (rest <= 0f || under))
            {
                if (under)
                {
                    // Already leaned the other way: swing under to this side.
                    rollT = RollTime;
                    rollDir = d;
                    did |= Swayed.Rolled;
                }
                else did |= Swayed.Leaned;
                leanDir = lastDir = d;
                leanMin = rollT > 0f ? RollTime + 0.1f : SlipTime;
                rest = SlipRest;
                Since = 0f;
                feet.Slip(d, rollT > 0f);
                if (rollT > 0f) did |= Swayed.WentUnder;
            }
            if (leanMin > 0f) leanMin -= dt;
            if (leanDir != 0f && leanMin <= 0f) leanDir = 0f;
            Lean = Num.MoveTowards(Lean, leanDir, dt * (rollT > 0f ? 7.5f : leanDir != 0f ? SlipOut : SlipBack) * (feet.OffBalance ? 0.6f : 1f));
            if (rollT > 0f)
            {
                rollT -= dt;
                if (rollT <= 0f)
                {
                    stance.Rolled(rollDir);
                    did |= Swayed.RolledOut;
                }
            }

            bool wasDown = duck > 0.6f;
            duck = Num.MoveTowards(duck, rushing ? 0f : inp.Crouch, dt * 9f);
            if (!wasDown && duck > 0.6f) did |= Swayed.WentUnder;
            Tall = Num.MoveTowards(Tall, inp.Tall, dt * 5f);

            if (rollT <= 0f) stance.Settle(Lean, inp.Push, inp.Stepping, dt);
            return did;
        }
    }
}
