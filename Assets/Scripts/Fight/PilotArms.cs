using MindAttic.Skeletons;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The pilot's body under the camera (RSB-T77): one skeleton from the hips up, in the camera's space. A punch turns the hips, the
    /// chest and the shoulder blade, that carries the shoulder, and the arm reaches from there. The bones keep their lengths and the
    /// joints their limits, so the glove is always on the end of an arm.
    /// </summary>
    public sealed class PilotArms
    {
        /// <summary>The robots are built bigger than a man, and long in the arm.</summary>
        const float Height = 2.2f, Weight = 140f;
        const float EyeHigh = 0.936f, NeckBack = 0.05f;
        /// <summary>An orthodox stance: the left shoulder ahead of the right, in degrees.</summary>
        const float StanceYaw = 24f;

        readonly SkeletonPose pose = new SkeletonPose(Human.Build(Height, Weight));
        readonly Limb[] arms = new Limb[2];
        readonly int[] clavicle = new int[2];
        readonly int pelvis, abdomen, chest, neck;

        public static float UpperLength => Human.UpperArm * Height;
        public static float ForeLength => Human.Forearm * Height;

        // How far each punch turns the body from where it stands, with the left hand and the right one, how far it tips it over
        // forward, and how far it drives the shoulder on. In the order of PunchType: straight, hook, uppercut.
        static readonly Vector3[] LeadTurn = { new Vector3(24f, 3f, 25f), new Vector3(34f, 2f, 18f), new Vector3(20f, -4f, 14f) };
        static readonly Vector3[] RearTurn = { new Vector3(-58f, 6f, 25f), new Vector3(-66f, 3f, 18f), new Vector3(-48f, -4f, 14f) };

        float yaw, tip;
        readonly float[] drive = new float[2];

        public PilotArms()
        {
            for (int s = 0; s < 2; s++)
            {
                arms[s] = Limb.Arm(pose, s == 0);
                clavicle[s] = pose.Def.Index(s == 0 ? Human.ClavicleL : Human.ClavicleR);
            }
            pelvis = pose.Def.Index(Human.Pelvis);
            abdomen = pose.Def.Index(Human.Abdomen);
            chest = pose.Def.Index(Human.Chest);
            neck = pose.Def.Index(Human.Neck);
            Begin();
            Body();
        }

        static float Sx(int s) => s == 0 ? -1f : 1f;

        // ---------------------------------------------------------------- the body

        /// <summary>A new frame: back on guard, until the hands say otherwise.</summary>
        public void Begin()
        {
            yaw = StanceYaw;
            tip = 4f;
            drive[0] = drive[1] = 0f;
        }

        /// <summary>One hand's share of the body this frame, 0..1. The hips go first, so the body is round before the fist is out.</summary>
        public void Punch(int s, PunchType type, float amount)
        {
            float u = Mathf.Clamp01(amount * 1.35f);
            u = u * u * (3f - 2f * u);
            Vector3 t = (s == 0 ? LeadTurn : RearTurn)[(int)type];
            yaw += t.x * u;
            tip += t.y * u;
            drive[s] = t.z * u;
        }

        /// <summary>The hips, spine and shoulders, once both hands have had their say. The neck stays under the camera.</summary>
        public void Body()
        {
            pose.RootAt = Vector3.zero;
            pose.RootTurn = Quaternion.identity;
            pose.Turn[pelvis] = Quaternion.Euler(tip * 0.4f, yaw * 0.5f, 0f);
            pose.Set(abdomen, Quaternion.Euler(tip * 0.3f, yaw * 0.2f, 0f));
            pose.Set(chest, Quaternion.Euler(tip * 0.3f, yaw * 0.3f, 0f));
            // The left shoulder comes forward as it turns right, and the right one as it turns left.
            for (int s = 0; s < 2; s++) pose.Set(clavicle[s], Quaternion.Euler(0f, -Sx(s) * drive[s], 0f));
            pose.Solve();
            pose.RootAt = new Vector3(0f, (Human.NeckHigh - EyeHigh) * Height, -NeckBack * Height) - pose.At[neck];
            pose.Solve();
        }

        // ---------------------------------------------------------------- the hands

        /// <summary>
        /// Where a glove waits and how it's held, as a boxer stands (RSB-T102). The elbows are in over the ribs and the forearms slope up and
        /// out from them, so the knuckles point up at the other one's chin. The fists are half turned: the back of each is up, outward and to
        /// the pilot's own face, thumb side in, and a straight only has to roll it the rest of the way over. The lead hand is held well out,
        /// the rear one by the chin; a loaded hand is drawn back.
        /// </summary>
        public static Vector3 Guard(int s, bool high, bool low, float cock, out Quaternion rot)
        {
            float sx = Sx(s);
            if (high)
            {
                rot = Held(new Vector3(-sx * 0.2f, 0.95f, 0.3f), new Vector3(sx * 0.8f, 0.3f, -0.55f));
                return new Vector3(sx * 0.125f, -0.075f, 0.44f);
            }
            if (low)
            {
                rot = Held(new Vector3(-sx * 0.5f, 0.35f, 0.8f), new Vector3(sx * 0.6f, 0.75f, -0.1f));
                return new Vector3(sx * 0.15f, -0.27f, 0.46f);
            }
            rot = Held(new Vector3(-sx * 0.22f, 0.62f + cock * 0.1f, 0.75f - cock * 0.1f), new Vector3(sx * 0.7f, 0.7f, -0.42f));
            return new Vector3(sx * (0.165f + cock * 0.03f), (s == 0 ? -0.15f : -0.165f) - cock * 0.015f, (s == 0 ? 0.64f : 0.5f) - cock * 0.06f);
        }

        /// <summary>
        /// Holding the phone (RSB-T130): the glove tight against the temple and the ear as if there were a receiver in it, the back of the
        /// hand outward to the hook, and the forearm straight down to an elbow tucked on the ribs.
        /// </summary>
        public static Vector3 Phone(int s, out Quaternion rot)
        {
            float sx = Sx(s);
            rot = Held(new Vector3(-sx * 0.1f, 1f, -0.12f), new Vector3(sx, 0.1f, 0.1f));
            return new Vector3(sx * 0.19f, -0.02f, 0.27f);
        }

        /// <summary>How the glove is turned as it lands on a point: a straight rolls over palm down and a little past it, thumb under, a hook comes across level, an uppercut comes up palm in.</summary>
        public static Quaternion Landing(int s, PunchType type, Vector3 at)
        {
            float sx = Sx(s);
            if (type == PunchType.Hook) return Held(new Vector3(-sx * 0.85f, 0.05f, 0.6f), new Vector3(0f, 1f, 0f));
            if (type == PunchType.Upper) return Held(new Vector3(-sx * 0.12f, 0.8f, 0.6f), new Vector3(sx * 0.15f, -0.6f, 0.8f));
            return Held(at.normalized + new Vector3(-sx * 0.05f, 0f, 0.1f), new Vector3(-sx * 0.4f, 1f, 0f));
        }

        static Quaternion Held(Vector3 knuckles, Vector3 back) => Quaternion.LookRotation(knuckles, back);

        /// <summary>Where the elbow goes: down on guard and in a straight, up behind a hook, in to the ribs for an uppercut.</summary>
        static Vector3 Elbow(int s, PunchType type, float amount)
        {
            float sx = Sx(s);
            var rest = new Vector3(sx * 0.4f, -1f, -0.15f);
            Vector3 at = type == PunchType.Hook ? new Vector3(sx, 0.35f, -0.1f) : type == PunchType.Upper ? new Vector3(sx * 0.12f, -1f, -0.3f) : new Vector3(sx * 0.45f, -0.9f, 0f);
            return Vector3.Lerp(rest, at, Mathf.Clamp01(amount * 1.5f));
        }

        /// <summary>
        /// The point on the line from the eye to a target that the glove can get to with the body all the way round. On screen it lands on the
        /// target, at the end of a real arm.
        /// </summary>
        /// <param name="wrist">From the middle of the glove back to the wrist.</param>
        public Vector3 WithinReach(int s, PunchType type, Vector3 target, float wrist)
        {
            float wasYaw = yaw, wasTip = tip, wasLeft = drive[0], wasRight = drive[1];
            Begin();
            Punch(s, type, 1f);
            Body();
            Vector3 back = Landing(s, type, target) * new Vector3(0f, 0f, wrist), from = arms[s].Root + back, dir = target.normalized;
            yaw = wasYaw;
            tip = wasTip;
            drive[0] = wasLeft;
            drive[1] = wasRight;
            float reach = arms[s].Length * 0.985f, b = Vector3.Dot(dir, from), c = from.sqrMagnitude - reach * reach, root = b * b - c;
            float along = root > 0f ? b + Mathf.Sqrt(root) : b;
            return dir * Mathf.Min(target.magnitude, along);
        }

        /// <summary>Puts a glove's middle at a point, after Body. What it really came to is in Glove, Fore and Upper.</summary>
        /// <param name="amount">How far into the punch it is, 0..1.</param>
        public void Reach(int s, Vector3 at, Quaternion held, float wrist, PunchType type, float amount)
        {
            Vector3 want = at - held * new Vector3(0f, 0f, wrist), elbow = Elbow(s, type, amount);
            Quaternion hand = held * Bones.Undo(Hang(s));
            // Where the wrist can't bend as far as asked, the arm moves over to bring the glove on to the point anyway.
            for (int i = 0; i < 3; i++)
            {
                arms[s].Reach(want, elbow, hand);
                Glove(s, wrist, out Vector3 got, out _);
                want += at - got;
            }
        }

        /// <summary>A hand hangs with its fingers down and the back of it out; a glove is built along +Z with the back of it up.</summary>
        static Quaternion Hang(int s) => Quaternion.LookRotation(new Vector3(0f, -1f, 0f), new Vector3(Sx(s), 0f, 0f));

        // A limb's shape is built up its +Y to the wrist, and its bone hangs down to it.
        static readonly Quaternion Over = new Quaternion(1f, 0f, 0f, 0f);

        public void Glove(int s, float wrist, out Vector3 at, out Quaternion rot)
        {
            rot = pose.Rot[arms[s].Tip] * Hang(s);
            at = arms[s].Wrist + rot * new Vector3(0f, 0f, wrist);
        }

        public void Fore(int s, out Vector3 at, out Quaternion rot)
        {
            at = (arms[s].Bend + arms[s].Wrist) * 0.5f;
            rot = pose.Rot[arms[s].Lower] * Over;
        }

        public void Upper(int s, out Vector3 at, out Quaternion rot)
        {
            at = (arms[s].Root + arms[s].Bend) * 0.5f;
            rot = pose.Rot[arms[s].Upper] * Over;
        }
    }
}
