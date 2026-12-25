using UnityEngine;

namespace MindAttic.Skeletons
{
    /// <summary>
    /// An arm or a leg: a joint that swings, a hinge, and a hand or a foot on the end. Reach puts the end's joint on a point, or as near as the bones and
    /// joints allow.
    /// </summary>
    public sealed class Limb
    {
        public readonly SkeletonPose Pose;
        public readonly int Upper, Lower, Tip;
        readonly float first, second, forward;

        public Limb(SkeletonPose pose, string upper, string lower, string tip)
        {
            Pose = pose;
            Upper = pose.Def.Index(upper);
            Lower = pose.Def.Index(lower);
            Tip = pose.Def.Index(tip);
            first = pose.Def.Bones[Upper].Length;
            second = pose.Def.Bones[Lower].Length;
            BoneLimits l = pose.Def.Bones[Lower].Limits;
            forward = l.Max.x > -l.Min.x ? 1f : -1f;       // a knee folds back, an elbow forward
        }

        public static Limb Arm(SkeletonPose pose, bool left) => left ? new Limb(pose, Human.UpperArmL, Human.ForearmL, Human.HandL) : new Limb(pose, Human.UpperArmR, Human.ForearmR, Human.HandR);
        public static Limb Leg(SkeletonPose pose, bool left) => left ? new Limb(pose, Human.ThighL, Human.ShankL, Human.FootL) : new Limb(pose, Human.ThighR, Human.ShankR, Human.FootR);

        /// <summary>From the shoulder to the wrist with the arm out straight.</summary>
        public float Length => first + second;
        public Vector3 Root => Pose.At[Upper];
        public Vector3 Bend => Pose.At[Lower];
        public Vector3 Wrist => Pose.At[Tip];

        /// <summary>
        /// Puts the wrist or ankle at a point, with the elbow or knee out toward a direction, and lays the end the way asked as far as its
        /// joints go. Everything above has to be solved already. The answer is how far short it fell, in metres.
        /// </summary>
        /// <param name="pole">Which way the elbow or the knee points.</param>
        public float Reach(Vector3 target, Vector3 pole, Quaternion tip)
        {
            Pose.Place(Upper);
            Vector3 root = Root, d = target - root;
            float far = d.magnitude;
            Vector3 n = far > 1e-5f ? d / far : new Vector3(0f, -1f, 0f);
            // Just short of straight, as an arm stops before it locks.
            float dist = Mathf.Max(Mathf.Abs(first - second) + 0.02f * Length, Mathf.Min(far, Length * 0.998f));
            float along = (first * first - second * second + dist * dist) / (2f * dist);
            float off = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            Vector3 side = Bones.Across(pole, n);
            side = side.sqrMagnitude > 1e-8f ? side.normalized : Bones.Across(new Vector3(0.3f, -1f, 0.2f), n).normalized;
            Vector3 elbow = root + n * along + side * off;

            // A bone hangs down its own -Y, and the hinge folds it toward its own +Z (an elbow) or -Z (a knee).
            Vector3 down = (elbow - root) / first;
            Pose.Aim(Upper, Quaternion.LookRotation(Bones.Across(side, down).normalized * forward, down * -1f));
            Pose.Place(Lower);
            Vector3 fore = root + n * dist - Bend;
            Quaternion bent = Bones.Undo(Pose.Rot[Upper]) * Lie(fore, Pose.Rot[Upper]);
            // How far the palm has to turn is the forearm's own twist.
            Quaternion lying = Pose.Rot[Upper] * bent;
            BoneLimits.Split(Bones.Undo(lying) * tip, out _, out float twist);
            Pose.Set(Lower, bent * Bones.Turn(Vector3.up, twist));
            Pose.Place(Lower);
            Pose.Place(Tip);
            Pose.Aim(Tip, tip);
            return (target - Wrist).magnitude;
        }

        /// <summary>The lower bone along a direction, turned about the upper one's own X.</summary>
        static Quaternion Lie(Vector3 along, Quaternion upper)
        {
            Vector3 up = along.normalized * -1f, right = upper * Vector3.right;
            return Quaternion.LookRotation(Vector3.Cross(right, up), up);
        }
    }
}
