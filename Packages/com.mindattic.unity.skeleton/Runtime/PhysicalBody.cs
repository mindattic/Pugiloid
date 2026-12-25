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
                if (p.Parent >= 0) p.Joint = Join(go, bone, of[p.Parent].Body, rest.At[i] - rest.At[p.Parent]);
                of[i] = p;
                parts.Add(p);
            }
            // Bones that share a joint overlap there.
            foreach (Part a in parts)
                foreach (Part b in parts)
                    if (a != b && (a.Parent == b.Bone || a.Parent == b.Parent)) Physics.IgnoreCollision(a.Body.GetComponent<Collider>(), b.Body.GetComponent<Collider>());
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

        static ConfigurableJoint Join(GameObject go, Bone bone, Rigidbody to, Vector3 at)
        {
            var j = go.AddComponent<ConfigurableJoint>();
            j.autoConfigureConnectedAnchor = false;
            j.connectedBody = to;
            j.anchor = Vector3.zero;
            j.connectedAnchor = at;
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
            // A physics joint has one lopsided axis, X, and even ones either side of it: Y and Z take the wider of their two.
            // The pose it pulls toward is already inside the true limits.
            BoneLimits l = bone.Limits;
            j.axis = Vector3.right;
            j.secondaryAxis = Vector3.up;
            j.angularXMotion = Motion(l.Min.x, l.Max.x);
            j.angularYMotion = Motion(l.Min.y, l.Max.y);
            j.angularZMotion = Motion(l.Min.z, l.Max.z);
            // It counts the other way round from a turn of the transform.
            j.lowAngularXLimit = new SoftJointLimit { limit = Mathf.Max(-177f, -l.Max.x) };
            j.highAngularXLimit = new SoftJointLimit { limit = Mathf.Min(177f, -l.Min.x) };
            j.angularYLimit = new SoftJointLimit { limit = Mathf.Min(177f, Mathf.Max(-l.Min.y, l.Max.y)) };
            j.angularZLimit = new SoftJointLimit { limit = Mathf.Min(177f, Mathf.Max(-l.Min.z, l.Max.z)) };
            j.rotationDriveMode = RotationDriveMode.Slerp;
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

        void FixedUpdate() => Pull();

        void Pull()
        {
            foreach (Part p in parts)
            {
                if (p.Joint == null) continue;
                Bone bone = def.Bones[p.Bone];
                p.Joint.targetRotation = Quaternion.Inverse(Quaternion.Inverse(goal.Rot[p.Parent]) * goal.Rot[p.Bone]);
                float carried = Carried(p.Bone), spring = carried * Quickness * Quickness;
                p.Joint.slerpDrive = new JointDrive { positionSpring = spring * Effort, positionDamper = 2f * carried * Quickness * Mathf.Max(0.05f, Effort), maximumForce = bone.Strength * Mathf.Max(0.05f, Effort) };
            }
        }

        /// <summary>How hard the bone and all it carries are to turn about its joint, in the pose it's going to.</summary>
        float Carried(int bone)
        {
            float sum = 0f;
            foreach (Part p in parts)
            {
                int i = p.Bone;
                while (i > bone) i = def.Bones[i].Parent;
                if (i != bone) continue;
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
