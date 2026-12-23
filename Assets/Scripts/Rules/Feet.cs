namespace ScrapFighter
{
    /// <summary>
    /// The pilot's feet, and the balance they keep (RSB-T18). Every punch turns the body on a foot: right-hand punches
    /// turn it left, left-hand punches turn it right, a jab half as far as the rest. Balance is the average of the last
    /// four turns. Cycle the hands and the turns cancel, so the average stays in the middle; throw the same side again
    /// and again and it swings out until there's no base left to punch from. A turn also takes a moment to finish, and
    /// the next punch waits for the feet to plant, which gives a combination its rhythm.
    /// </summary>
    public sealed class Feet
    {
        const int Window = 4;
        const float Slack = 0.15f, Span = 0.6f;       // an average within Slack is perfect; Slack + Span is none at all
        public const float GoodBalance = 0.6f;

        readonly float[] turns = new float[Window];
        readonly float[] yaw = new float[2], yawTarget = new float[2];
        int next;
        float pivotLeft, shaken;

        /// <summary>What the robot's parts give its feet (RSB-T34), 1 = stock: how far out they can swing, and how fast they plant.</summary>
        public float Forgiveness { get; set; } = 1f;
        public float Quickness { get; set; } = 1f;

        /// <summary>The average of the last four turns: -1 all to the left .. 0 centred .. +1 all to the right.</summary>
        public float Average { get; private set; }
        /// <summary>1 perfectly balanced .. 0 no base at all.</summary>
        public float Balance => Num.Clamp01(1f - Num.Max(0f, Num.Abs(Average) - Slack * Forgiveness) / (Span * Forgiveness)) * (1f - shaken);
        public bool OffBalance => Balance < 0.35f;
        /// <summary>The last turn is finished and the next punch has something to push from.</summary>
        public bool Planted => pivotLeft <= 0f;
        /// <summary>How far each foot is turned, for the HUD: -1 left .. +1 right.</summary>
        public float Yaw(int side) => yaw[side];

        /// <summary>How far a punch turns the body: + to the right, - to the left.</summary>
        public static float TurnOf(int side, PunchType t)
        {
            float size = t == PunchType.Upper ? 0.75f : t == PunchType.Straight && side == 0 ? 0.5f : 1f;
            return side == 0 ? size : -size;
        }

        public void Reset()
        {
            for (int i = 0; i < Window; i++) turns[i] = 0f;
            yaw[0] = yaw[1] = yawTarget[0] = yawTarget[1] = 0f;
            pivotLeft = shaken = Average = 0f;
        }

        public void Turn(int side, PunchType t)
        {
            float turn = TurnOf(side, t);
            turns[next] = turn;
            next = (next + 1) % Window;
            pivotLeft = (0.12f + 0.1f * Num.Abs(turn)) / Quickness;
            // The punching side's foot does the pivoting; the other gives a little.
            yawTarget[side] = turn;
            yawTarget[1 - side] = turn * 0.25f;
            Measure();
        }

        /// <summary>
        /// A dodge turns the feet too (RSB-T30): toward the side it goes to, shared over the last turns rather than
        /// counted as one. Slipping away from a swung-out marker brings it home; slipping with it leans it out, but
        /// defending alone never costs the base.
        /// </summary>
        public void Slip(float dir, bool under)
        {
            float to = Average + dir * (under ? 0.3f : 0.15f);
            if (Average * dir >= 0f) to = dir * Num.Max(Num.Abs(Average), Num.Min(Num.Abs(to), 0.25f));
            float add = to - Average;
            for (int i = 0; i < Window; i++) turns[i] += add;
            yawTarget[0] = yawTarget[1] = dir * (under ? 0.6f : 0.35f);
            Measure();
        }

        /// <summary>A punch into an opening meets something solid, which squares the feet up again.</summary>
        public void Plant()
        {
            for (int i = 0; i < Window; i++) turns[i] *= 0.3f;
            pivotLeft = Num.Min(pivotLeft, 0.05f);
            shaken *= 0.5f;
            Measure();
        }

        /// <summary>Knocks the base about: a hit taken, or punches hammered faster than the feet can follow.</summary>
        public void Shake(float amount) => shaken = Num.Min(0.6f, shaken + amount / Forgiveness);

        /// <summary>Between punches the feet settle back to centre, quicker when stepping.</summary>
        public void Tick(float dt, bool stepping)
        {
            if (pivotLeft > 0f) pivotLeft -= dt;
            shaken = Num.MoveTowards(shaken, 0f, dt * 0.5f);
            float keep = Num.Exp(-dt * (stepping ? 1.2f : 0.4f));
            for (int i = 0; i < Window; i++) turns[i] *= keep;
            for (int s = 0; s < 2; s++)
            {
                if (Planted) yawTarget[s] = Num.MoveTowards(yawTarget[s], 0f, dt * 1.5f);
                yaw[s] = Num.Lerp(yaw[s], yawTarget[s], 1f - Num.Exp(-dt * 22f));
            }
            Measure();
        }

        void Measure()
        {
            float sum = 0f;
            for (int i = 0; i < Window; i++) sum += turns[i];
            Average = sum / Window;
        }
    }
}
