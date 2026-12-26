using UnityEngine;

namespace ScrapJockey
{
    /// <summary>Two-bone limbs (RSB-T22): where an elbow or a knee goes, and how a limb is turned to lie between its joints.</summary>
    public static class Rigging
    {
        /// <summary>
        /// The joint between two bones of the given lengths, bent toward <paramref name="bend"/>. Past full reach the joint
        /// stays on the line, in proportion, and the limbs telescope to cover the gap.
        /// </summary>
        public static Vector3 Joint(Vector3 a, Vector3 b, float first, float second, Vector3 bend)
        {
            Vector3 d = b - a;
            float dist = d.magnitude;
            if (dist < 1e-4f) return a + bend.normalized * first;
            Vector3 n = d / dist;
            if (dist >= first + second) return a + d * (first / (first + second));
            float along = (first * first - second * second + dist * dist) / (2f * dist);
            float off = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            Vector3 side = bend - n * Vector3.Dot(bend, n);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.up;
            return a + n * along + side * off;
        }

        /// <summary>Turns a limb so its +Y runs along <paramref name="up"/> and its right side stays to the right.</summary>
        public static Quaternion Along(Vector3 up, Vector3 right)
        {
            Vector3 fwd = Vector3.Cross(right, up);
            if (fwd.sqrMagnitude < 0.02f) fwd = Vector3.Cross(right + Vector3.forward * 0.5f, up);
            return Quaternion.LookRotation(fwd, up);
        }

        /// <summary>How high the ankle joint stands off the canvas.</summary>
        public const float Ankle = 0.09f * RobotDef.Size;

        /// <summary>
        /// Places every part from the few things that move: pelvis, chest, head, fists and feet. The game's opponent and
        /// Robot Studio both pose through here, so a robot stands the same in each.
        /// </summary>
        public static void Solve(RobotDef d, Pose p)
        {
            Frame f = d.Frame;
            p.Set(Anchor.Waist, Vector3.Lerp(p.Pos[(int)Anchor.Pelvis], p.Pos[(int)Anchor.Torso], 0.42f),
                  Quaternion.Slerp(p.Rot[(int)Anchor.Pelvis], p.Rot[(int)Anchor.Torso], 0.5f));
            p.Set(Anchor.Neck, Vector3.Lerp(p.Pos[(int)Anchor.Torso], p.Pos[(int)Anchor.Head], 0.68f),
                  Quaternion.Slerp(p.Rot[(int)Anchor.Torso], p.Rot[(int)Anchor.Head], 0.5f));
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                Quaternion chest = p.Rot[(int)Anchor.Torso];
                Vector3 shoulder = p.Pos[(int)Anchor.Torso] + chest * new Vector3(side * f.ShoulderW, f.ShoulderY, 0f);
                p.Set(Anchor.Shoulder0 + s, shoulder, chest);

                Vector3 fist = p.Fist[s];
                Vector3 elbow = Joint(shoulder, fist, d.Lengths[(int)Anchor.Bicep0 + s], d.Lengths[(int)Anchor.Fore0 + s], chest * Vector3.Lerp(new Vector3(side * 0.6f, -0.85f, 0.3f), new Vector3(side, 0.15f, 0.35f), p.Flare[s]));
                Vector3 drive = (fist - elbow).normalized;
                // Held up, the back of the hand faces the other fighter; thrown level, it faces up.
                float level = 1f - Mathf.Abs(drive.y);
                Vector3 back = new Vector3(side * 0.35f, 0.1f, -1f) * (1f - level) + Vector3.up * level;
                p.Set(Anchor.Fist0 + s, fist, Quaternion.LookRotation(drive, back));
                p.Limb(Anchor.Bicep0 + s, elbow, shoulder);
                p.Limb(Anchor.Tricep0 + s, elbow, shoulder);
                p.Limb(Anchor.Fore0 + s, elbow, fist - drive * (0.11f * d.FistSize[s]));

                Vector3 hip = p.Pos[(int)Anchor.Pelvis] + p.Rot[(int)Anchor.Pelvis] * new Vector3(side * f.HipW, -0.03f, 0f);
                Vector3 knee = Joint(hip, p.Foot[s], d.Lengths[(int)Anchor.Thigh0 + s], d.Lengths[(int)Anchor.Shin0 + s], p.FootRot[s] * new Vector3(side * 0.12f, 0f, -1f));
                p.Set(Anchor.Foot0 + s, p.Foot[s], p.FootRot[s]);
                // The leg turns out with its foot, half of it by the hip, so knee, shin and toe all point the same way.
                Vector3 across = p.FootRot[s] * Vector3.right;
                p.Limb(Anchor.Thigh0 + s, knee, hip, Vector3.right + across);
                p.Limb(Anchor.Shin0 + s, p.Foot[s], knee, across);
                p.Set(Anchor.Knee0 + s, knee, Quaternion.Slerp(p.Rot[(int)Anchor.Thigh0 + s], p.Rot[(int)Anchor.Shin0 + s], 0.5f));
                p.Set(Anchor.Ankle0 + s, p.Foot[s], Quaternion.Slerp(p.FootRot[s], p.Rot[(int)Anchor.Shin0 + s], 0.5f));
            }
        }

        /// <summary>Where a foot stands at rest: an orthodox stance, the robot's own left foot (screen-right) forward and the rear one turned out.</summary>
        public static Vector3 FootHome(RobotDef d, int s) =>
            new Vector3((s == 0 ? -1f : 1f) * (d.Frame.HipW + 0.07f), Ankle, (s == 0 ? 0.5f : -0.5f) * d.Frame.Stride);

        public static Quaternion FootTurn(int s) => Quaternion.Euler(0f, s == 0 ? 30f : -6f, 0f);

        /// <summary>A still pose, on guard or with the hands down, standing at the origin and facing -Z.</summary>
        public static Pose Stand(RobotDef d, bool guard)
        {
            var p = new Pose();
            Frame f = d.Frame;
            Quaternion chest = Quaternion.Euler(guard ? -7f : -2f, guard ? 9f : 0f, 0f);
            Vector3 pelvis = new Vector3(0f, f.PelvisY, 0f), torso = pelvis + chest * new Vector3(0f, f.TorsoLift, 0f);
            Vector3 head = torso + chest * new Vector3(0f, f.Neck, -0.02f);
            p.Set(Anchor.Pelvis, pelvis, Quaternion.Euler(0f, guard ? 4f : 0f, 0f));
            p.Set(Anchor.Torso, torso, chest);
            p.Set(Anchor.Head, head, Quaternion.identity);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                p.Fist[s] = guard ? head + new Vector3(side * 0.19f * Mathf.Max(1f, d.FistSize[s] * 0.88f), -0.27f, -0.42f)
                                  : torso + new Vector3(side * (f.ShoulderW + 0.12f), -0.45f, -0.12f);
                p.Foot[s] = FootHome(d, s);
                p.FootRot[s] = FootTurn(s);
            }
            Solve(d, p);
            return p;
        }
    }

    /// <summary>Where every part of one robot is, in its own space.</summary>
    public sealed class Pose
    {
        public readonly Vector3[] Pos = new Vector3[RobotDef.Anchors];
        public readonly Quaternion[] Rot = new Quaternion[RobotDef.Anchors];
        /// <summary>For a limb, the distance between its two joints: the part is stretched by this over its own length.</summary>
        public readonly float[] Span = new float[RobotDef.Anchors];
        public readonly Vector3[] Fist = new Vector3[2], Foot = new Vector3[2];
        /// <summary>How far each elbow is lifted level with its fist, 0..1, as behind a hook.</summary>
        public readonly float[] Flare = new float[2];
        public readonly Quaternion[] FootRot = new Quaternion[2];

        public void Set(Anchor a, Vector3 p, Quaternion r)
        {
            Pos[(int)a] = p;
            Rot[(int)a] = r;
        }

        public void Limb(Anchor a, Vector3 low, Vector3 high) => Limb(a, low, high, Vector3.right);

        public void Limb(Anchor a, Vector3 low, Vector3 high, Vector3 right)
        {
            Vector3 d = high - low;
            Set(a, (low + high) * 0.5f, Rigging.Along(d, right.normalized));
            Span[(int)a] = d.magnitude;
        }

        /// <summary>The scale a part is drawn at: 1, except along a limb.</summary>
        public Vector3 ScaleOf(PartSpec part) =>
            new Vector3(1f, part.Length > 0f ? Mathf.Max(0.05f, Span[(int)part.Anchor] / part.Length) : 1f, 1f);
    }
}
