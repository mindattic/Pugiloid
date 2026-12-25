using System.Collections.Generic;
using UnityEngine;

namespace MindAttic.Skeletons
{
    /// <summary>
    /// A skeleton with weight: a rigidbody and a capsule for every bone that has mass, held together by joints with the skeleton's own
    /// limits. Its muscles pull toward a pose, no harder than each bone's strength, so it can be shoved, knocked down or let go limp.
    /// </summary>
    public sealed class PhysicalBody : MonoBehaviour
    {
        sealed class Part
        {
            public int Bone, Parent;
            public Rigidbody Body;
            public ConfigurableJoint Joint;
            public Quaternion Middle;      // the middle of its swing, which its joint counts from
        }

        readonly List<Part> parts = new List<Part>();
        SkeletonPose goal;
        SkeletonDef def;

        /// <summary>How hard it holds its pose: 1 with all its strength, 0 limp.</summary>
        public float Effort = 1f;
        /// <summary>How quickly a muscle pulls a joint into place, per second. It settles without swinging past.</summary>
        public float Quickness = 14f;

        public SkeletonDef Def => def;

        /// <summary>Builds the body where a pose has it, under this object.</summary>
        public static PhysicalBody Build(SkeletonPose pose, Transform parent = null)
        {
            var go = new GameObject(pose.Def.Name + " body");
            if (parent != null) go.transform.SetParent(parent, false);
            var b = go.AddComponent<PhysicalBody>();
            b.Make(pose);
            return b;
        }

        void Make(SkeletonPose pose)
        {
            def = pose.Def;
            goal = new SkeletonPose(def);
            // Joints measure from how they were made, so it's made at rest and then moved into the pose.
            var rest = new SkeletonPose(def);
            var of = new Part[def.Bones.Count];
            for (int i = 0; i < def.Bones.Count; i++)
            {
                Bone bone = def.Bones[i];
                if (bone.Mass <= 0f) continue;
                var go = new GameObject(bone.Name);
                go.transform.SetParent(transform, false);
                go.transform.SetPositionAndRotation(rest.At[i], Quaternion.identity);
                var p = new Part { Bone = i, Parent = Solid(bone.Parent), Body = go.AddComponent<Rigidbody>() };
                Shape(go, bone);
                p.Body.mass = bone.Mass;
                p.Body.centerOfMass = bone.End * bone.Centre;
                p.Body.interpolation = RigidbodyInterpolation.Interpolate;
                p.Body.solverIterations = 20;
                p.Body.maxAngularVelocity = 40f;
                if (p.Parent >= 0)
                {
                    // A physics joint swings as far one way as the other, so it's made in the middle of the bone's range.
                    p.Middle = BoneLimits.Join((bone.Limits.Min + bone.Limits.Max) * 0.5f, 0f);
                    go.transform.rotation = p.Middle;
                    p.Joint = Join(of[p.Parent].Body.gameObject, bone, p.Body, rest.At[i] - rest.At[p.Parent], p.Middle);
                    go.transform.rotation = Quaternion.identity;
                }
                of[i] = p;
                parts.Add(p);
            }
            // Bones that share a joint overlap there, and an arm at rest lies against the leg. Neither should push the other away.
            for (int i = 0; i < parts.Count; i++)
                for (int k = 0; k < i; k++)
                {
                    Part a = parts[i], b = parts[k];
                    Collider ca = a.Body.GetComponent<Collider>(), cb = b.Body.GetComponent<Collider>();
                    if (a.Parent == b.Bone || a.Parent == b.Parent ||
                        Physics.ComputePenetration(ca, rest.At[a.Bone], Quaternion.identity, cb, rest.At[b.Bone], Quaternion.identity, out _, out _))
                        Physics.IgnoreCollision(ca, cb);
                }
            Place(pose);
            Hold(pose);
        }

        /// <summary>The nearest bone with weight, from this one inward: a bone without any is carried by the one it's joined to.</summary>
        int Solid(int bone)
        {
            while (bone >= 0 && def.Bones[bone].Mass <= 0f) bone = def.Bones[bone].Parent;
            return bone;
        }

        static void Shape(GameObject go, Bone bone)
        {
            var c = go.AddComponent<CapsuleCollider>();
            Vector3 e = bone.End, a = new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z));
            c.direction = a.x > a.y && a.x > a.z ? 0 : a.z > a.y ? 2 : 1;
            c.radius = bone.Radius;
            c.height = Mathf.Max(bone.Length, bone.Radius * 2f);
            c.center = e * 0.5f;
        }

        /// <summary>The joint sits on the parent, so it sees the bone turn as the skeleton does: the twist first, then the swing.</summary>
        static ConfigurableJoint Join(GameObject parent, Bone bone, Rigidbody child, Vector3 at, Quaternion middle)
        {
            var j = parent.AddComponent<ConfigurableJoint>();
            j.autoConfigureConnectedAnchor = false;
            j.connectedBody = child;
            j.anchor = at;
            j.connectedAnchor = Vector3.zero;
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
            // Its first axis runs down the bone, so its twist is the bone's and the other two are the swing, as BoneLimits has it.
            BoneLimits l = bone.Limits;
            j.axis = middle * Vector3.up;
            j.secondaryAxis = middle * Vector3.right;
            j.angularXMotion = Motion(l.Min.y, l.Max.y);
            j.angularYMotion = Motion(l.Min.x, l.Max.x);
            j.angularZMotion = Motion(l.Min.z, l.Max.z);
            j.lowAngularXLimit = new SoftJointLimit { limit = Mathf.Max(-177f, l.Min.y) };
            j.highAngularXLimit = new SoftJointLimit { limit = Mathf.Min(177f, l.Max.y) };
            j.angularYLimit = new SoftJointLimit { limit = Mathf.Min(177f, (l.Max.x - l.Min.x) * 0.5f) };
            j.angularZLimit = new SoftJointLimit { limit = Mathf.Min(177f, (l.Max.z - l.Min.z) * 0.5f) };
            // The motor that turns all three at once does nothing when one of them is locked.
            bool ball = j.angularXMotion != ConfigurableJointMotion.Locked && j.angularYMotion != ConfigurableJointMotion.Locked && j.angularZMotion != ConfigurableJointMotion.Locked;
            j.rotationDriveMode = ball ? RotationDriveMode.Slerp : RotationDriveMode.XYAndZ;
            j.projectionMode = JointProjectionMode.PositionAndRotation;
            j.projectionDistance = 0.02f;
            j.enablePreprocessing = false;
            return j;
        }

        static ConfigurableJointMotion Motion(float min, float max) =>
            max - min < 0.1f ? ConfigurableJointMotion.Locked : max - min >= 359f ? ConfigurableJointMotion.Free : ConfigurableJointMotion.Limited;

        /// <summary>Puts the whole body in a pose at once, standing still.</summary>
        public void Place(SkeletonPose pose)
        {
            foreach (Part p in parts)
            {
                p.Body.transform.SetPositionAndRotation(pose.At[p.Bone], pose.Rot[p.Bone]);
                p.Body.position = pose.At[p.Bone];
                p.Body.rotation = pose.Rot[p.Bone];
                if (p.Body.isKinematic) continue;
                p.Body.linearVelocity = p.Body.angularVelocity = Vector3.zero;
            }
        }

        /// <summary>The pose its muscles pull toward from now on.</summary>
        public void Hold(SkeletonPose pose)
        {
            for (int i = 0; i < goal.Turn.Length; i++) goal.Turn[i] = pose.Turn[i];
            goal.RootAt = pose.RootAt;
            goal.RootTurn = pose.RootTurn;
            goal.Solve();
            Pull();
        }

        // The joint's own axes, in the bone's: X down the bone, Y across it.
        static readonly Quaternion Axes = Quaternion.LookRotation(Vector3.Cross(Vector3.up, Vector3.right), Vector3.right);

        void FixedUpdate() => Step();

        /// <summary>One physics step's worth of muscle. Unity calls it; call it yourself only when you run the physics by hand.</summary>
        public void Step()
        {
            Pull();
            if (Effort <= 0f) return;
            // Muscles know what the body weighs: each joint carries what hangs from it, so a held pose doesn't sag.
            foreach (Part p in parts)
            {
                if (p.Joint == null || p.Body.isKinematic) continue;
                Vector3 load = Vector3.zero, joint = p.Body.position;
                foreach (Part q in parts)
                    if (On(q.Bone, p.Bone) && q.Body.useGravity) load += Vector3.Cross(q.Body.worldCenterOfMass - joint, Physics.gravity * q.Body.mass);
                load = Vector3.ClampMagnitude(load, def.Bones[p.Bone].Strength) * Mathf.Min(1f, Effort);
                p.Body.AddTorque(load * -1f);
                Rigidbody parent = p.Joint.GetComponent<Rigidbody>();
                if (!parent.isKinematic) parent.AddTorque(load);
            }
        }

        /// <summary>Whether a bone is this one or hangs from it.</summary>
        bool On(int bone, int from)
        {
            while (bone > from) bone = def.Bones[bone].Parent;
            return bone == from;
        }

        void Pull()
        {
            foreach (Part p in parts)
            {
                if (p.Joint == null) continue;
                Bone bone = def.Bones[p.Bone];
                Quaternion turn = Quaternion.Inverse(goal.Rot[p.Parent]) * goal.Rot[p.Bone];
                p.Joint.targetRotation = Quaternion.Inverse(Axes) * Quaternion.Inverse(p.Middle) * turn * Axes;
                float carried = Carried(p.Bone), spring = carried * Quickness * Quickness;
                p.Joint.slerpDrive = p.Joint.angularXDrive = p.Joint.angularYZDrive = new JointDrive { positionSpring = spring * Effort, positionDamper = 2f * carried * Quickness * Mathf.Max(0.05f, Effort), maximumForce = bone.Strength * Mathf.Max(0.05f, Effort) };
            }
        }

        /// <summary>How hard the bone and all it carries are to turn about its joint, in the pose it's going to.</summary>
        float Carried(int bone)
        {
            float sum = 0f;
            foreach (Part p in parts)
            {
                if (!On(p.Bone, bone)) continue;
                Bone b = def.Bones[p.Bone];
                sum += b.Mass * ((goal.At[p.Bone] + goal.Rot[p.Bone] * (b.End * b.Centre) - goal.At[bone]).sqrMagnitude + b.Length * b.Length / 12f);
            }
            return sum;
        }

        public Rigidbody BodyOf(string bone)
        {
            foreach (Part p in parts) if (def.Bones[p.Bone].Name == bone) return p.Body;
            return null;
        }

        /// <summary>Reads where the body has got to back into a pose, for drawing it.</summary>
        public void Read(SkeletonPose into)
        {
            foreach (Part p in parts)
            {
                if (p.Parent < 0)
                {
                    into.RootAt = p.Body.transform.position;
                    into.RootTurn = Quaternion.identity;
                    into.Turn[p.Bone] = p.Body.transform.rotation;
                    continue;
                }
                // Links with no weight stay as they're held.
                Quaternion between = Quaternion.identity;
                for (int i = def.Bones[p.Bone].Parent; i != p.Parent; i = def.Bones[i].Parent)
                {
                    into.Turn[i] = goal.Turn[i];
                    between = goal.Turn[i] * between;
                }
                Quaternion parent = into.Rot[p.Parent] = parts.Find(x => x.Bone == p.Parent).Body.transform.rotation;
                into.Turn[p.Bone] = Quaternion.Inverse(parent * between) * p.Body.transform.rotation;
            }
            into.Solve();
        }
    }
}
