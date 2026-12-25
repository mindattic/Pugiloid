using UnityEngine;

namespace MindAttic.Skeletons
{
    /// <summary>
    /// One skeleton in one pose. Turn its joints, and every bone follows the one it's joined to: the lengths never change, so nothing can
    /// come apart or stretch.
    /// </summary>
    public sealed class SkeletonPose
    {
        public readonly SkeletonDef Def;
        public Vector3 RootAt;
        public Quaternion RootTurn = Quaternion.identity;
        /// <summary>Each bone's turn from its parent, and where that puts its joint and how it lies. The last two are Solve's.</summary>
        public readonly Quaternion[] Turn, Rot;
        public readonly Vector3[] At;

        public SkeletonPose(SkeletonDef def)
        {
            Def = def;
            int n = def.Bones.Count;
            Turn = new Quaternion[n];
            Rot = new Quaternion[n];
            At = new Vector3[n];
            RootAt = def.Bones[0].Joint;
            Rest();
        }

        public void Rest()
        {
            for (int i = 0; i < Turn.Length; i++) Turn[i] = Quaternion.identity;
            Solve();
        }

        /// <summary>Turns a joint, as far as it goes.</summary>
        public void Set(int bone, Quaternion turn) => Turn[bone] = Def.Bones[bone].Limits.Clamp(turn);
        public void Set(string bone, Quaternion turn) => Set(Def.Index(bone), turn);

        /// <summary>Lays a bone a certain way in the world, as far as its joint goes. Its parent has to be solved already.</summary>
        public void Aim(int bone, Quaternion rot)
        {
            int p = Def.Bones[bone].Parent;
            Set(bone, Bones.Undo(p < 0 ? RootTurn : Rot[p]) * rot);
            Place(bone);
        }

        public Vector3 End(int bone) => At[bone] + Rot[bone] * Def.Bones[bone].End;

        /// <summary>Works out where everything is, from the root outward.</summary>
        public void Solve()
        {
            for (int i = 0; i < Turn.Length; i++) Place(i);
        }

        /// <summary>One bone, from where its parent is.</summary>
        public void Place(int i)
        {
            Bone b = Def.Bones[i];
            if (b.Parent < 0)
            {
                At[i] = RootAt;
                Rot[i] = RootTurn * Turn[i];
                return;
            }
            At[i] = At[b.Parent] + Rot[b.Parent] * b.Joint;
            Rot[i] = Rot[b.Parent] * Turn[i];
        }

        /// <summary>The point the whole body balances on.</summary>
        public Vector3 CentreOfMass
        {
            get
            {
                Vector3 sum = Vector3.zero;
                float mass = 0f;
                for (int i = 0; i < Turn.Length; i++)
                {
                    Bone b = Def.Bones[i];
                    sum += (At[i] + Rot[i] * (b.End * b.Centre)) * b.Mass;
                    mass += b.Mass;
                }
                return mass > 0f ? sum / mass : RootAt;
            }
        }
    }
}
