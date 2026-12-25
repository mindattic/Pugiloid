using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// Where a punch carries the pilot's head (RSB-T66). Each of the six has its own road, the one a boxer's head takes when
    /// the hips and shoulders turn through it: a jab slides out past the line behind the lead shoulder, a cross drops and
    /// drives in over the lead foot, a hook whips the head round onto the other foot, an uppercut sinks on the punching
    /// side and comes up out of the legs. A spring follows that road: tight on the way out, so the head lands with the fist and
    /// a hit-stop holds it there, and looser on the way home, so it settles and one punch of a combination runs into the next. It only moves the view: reach,
    /// damage and defence go by the stance.
    /// </summary>
    public sealed class HeadMotion
    {
        /// <summary>One place the head can be: metres right, up and forward, and degrees looking down, turned right and tipped left (Unity's x, y, z).</summary>
        struct Place
        {
            public Vector3 At, Turn;
            public Place(float right, float up, float forward, float down, float yaw, float tip)
            {
                At = new Vector3(right, up, forward);
                Turn = new Vector3(down, yaw, tip);
            }
        }

        // Half way out, then as it lands. Left-hand punches turn the body right and right-hand ones left, as Feet has it.
        // In the order of Combos.Code: jab, left hook, left uppercut, cross, right hook, right uppercut.
        static readonly Place[] Through =
        {
            new Place( 0.03f, -0.02f, 0.08f,  1.5f,  2.0f, -2.0f),
            new Place(-0.06f, -0.06f, 0.04f,  2.0f, -4.0f,  5.0f),
            new Place(-0.13f, -0.19f, 0.03f,  4.0f, -4.0f,  9.0f),
            new Place(-0.03f, -0.05f, 0.10f,  3.0f, -3.0f,  2.0f),
            new Place( 0.07f, -0.06f, 0.03f,  2.0f,  4.0f, -5.0f),
            new Place( 0.13f, -0.19f, 0.03f,  4.0f,  4.0f, -9.0f)
        };
        static readonly Place[] Landing =
        {
            new Place( 0.08f, -0.03f, 0.15f,  2.0f,  4.0f, -4.5f),
            new Place( 0.18f, -0.04f, 0.04f,  1.0f, 11.0f, -12.0f),
            new Place( 0.05f,  0.08f, 0.10f, -7.0f,  6.0f, -5.0f),
            new Place(-0.16f, -0.09f, 0.24f,  3.5f, -8.0f,  8.5f),
            new Place(-0.18f, -0.04f, 0.11f,  1.0f, -11.0f, 11.0f),
            new Place(-0.06f,  0.08f, 0.13f, -7.0f, -7.0f,  5.5f)
        };

        // How quickly the spring answers, per second, and how much of its swing it swallows (1 = none left over).
        const float OutRate = 95f, HomeRate = 30f, Settle = 0.75f;
        const float LongestStep = 1f / 240f;               // the spring stays steady whatever the frame rate

        Vector3 at, atVel, turn, turnVel, wantAt, wantTurn;
        bool driving;

        /// <summary>Metres right, up and forward of where the stance holds it.</summary>
        public Vector3 At => at;
        public Quaternion Turn => Quaternion.Euler(turn);

        public void Reset() => at = atVel = turn = turnVel = wantAt = wantTurn = Vector3.zero;

        /// <summary>One hand's part in it this frame.</summary>
        /// <param name="outward">0..1 on the way out, 1 while it's held there.</param>
        /// <param name="home">1 while it's out, down to 0 as it comes back.</param>
        /// <param name="effort">How much of the body is behind it.</param>
        public void Punch(int side, PunchType type, float outward, float home, float effort)
        {
            int code = Combos.Code(side, type);
            Place mid = Through[code], end = Landing[code];
            float u = Mathf.Clamp01(outward);
            driving |= home >= 1f;
            Vector3 a = u < 0.5f ? mid.At * (u * 2f) : Vector3.Lerp(mid.At, end.At, u * 2f - 1f);
            Vector3 t = u < 0.5f ? mid.Turn * (u * 2f) : Vector3.Lerp(mid.Turn, end.Turn, u * 2f - 1f);
            wantAt += a * (home * effort);
            wantTurn += t * (home * effort);
        }

        /// <summary>Drawn back for a punch that hasn't gone yet, as an online wind-up is: a little the other way first.</summary>
        public void Cock(int side, PunchType type, float amount) => Punch(side, type, 1f, -0.25f * amount, 1f);

        public void Tick(float dt)
        {
            float rate = driving ? OutRate : HomeRate, pull = rate * rate, drag = 2f * Settle * rate;
            for (float left = dt; left > 0f; left -= LongestStep)
            {
                float d = Mathf.Min(left, LongestStep);
                atVel += ((wantAt - at) * pull - atVel * drag) * d;
                at += atVel * d;
                turnVel += ((wantTurn - turn) * pull - turnVel * drag) * d;
                turn += turnVel * d;
            }
            wantAt = wantTurn = Vector3.zero;
            driving = false;
        }
    }
}
