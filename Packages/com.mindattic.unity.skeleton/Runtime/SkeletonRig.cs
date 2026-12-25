using System;
using System.Collections.Generic;
using UnityEngine;

namespace MindAttic.Skeletons
{
    /// <summary>
    /// Hangs something to look at on a skeleton: any objects, bone by bone, or an imported character's own bones. Bind while the pose and the model stand
    /// the same way; from then on Apply turns the model as the pose turns.
    /// </summary>
    public sealed class SkeletonRig
    {
        struct Tie
        {
            public int Bone;
            public Transform To;
            public Quaternion Turn;
            public Vector3 At;
            public bool Moves;
        }

        readonly List<Tie> ties = new List<Tie>();
        readonly SkeletonPose pose;

        public SkeletonRig(SkeletonPose pose) => this.pose = pose;

        /// <summary>Ties an object to a bone, as they stand now. An object that moves goes where the bone goes; one that doesn't only turns with it.</summary>
        public void Bind(string bone, Transform to, bool moves = true)
        {
            int i = pose.Def.Index(bone);
            if (i < 0) throw new ArgumentException("No bone called " + bone);
            Quaternion undo = Quaternion.Inverse(pose.Rot[i]);
            ties.Add(new Tie { Bone = i, To = to, Turn = undo * to.rotation, At = undo * (to.position - pose.At[i]), Moves = moves });
            ties.Sort((a, b) => a.Bone.CompareTo(b.Bone));      // parents first, or a child would be turned twice
        }

        /// <summary>Ties a character imported as Humanoid. Its own bones keep their lengths, so only its hips move.</summary>
        public void Bind(Animator human)
        {
            foreach (var (bone, name) in Names)
            {
                Transform t = human.GetBoneTransform(bone);
                if (t != null && pose.Def.Index(name) >= 0) Bind(name, t, bone == HumanBodyBones.Hips);
            }
        }

        static readonly (HumanBodyBones, string)[] Names =
        {
            (HumanBodyBones.Hips, Human.Pelvis), (HumanBodyBones.Spine, Human.Abdomen), (HumanBodyBones.Chest, Human.Chest), (HumanBodyBones.Neck, Human.Neck), (HumanBodyBones.Head, Human.Head),
            (HumanBodyBones.LeftShoulder, Human.ClavicleL), (HumanBodyBones.LeftUpperArm, Human.UpperArmL), (HumanBodyBones.LeftLowerArm, Human.ForearmL), (HumanBodyBones.LeftHand, Human.HandL),
            (HumanBodyBones.RightShoulder, Human.ClavicleR), (HumanBodyBones.RightUpperArm, Human.UpperArmR), (HumanBodyBones.RightLowerArm, Human.ForearmR), (HumanBodyBones.RightHand, Human.HandR),
            (HumanBodyBones.LeftUpperLeg, Human.ThighL), (HumanBodyBones.LeftLowerLeg, Human.ShankL), (HumanBodyBones.LeftFoot, Human.FootL),
            (HumanBodyBones.RightUpperLeg, Human.ThighR), (HumanBodyBones.RightLowerLeg, Human.ShankR), (HumanBodyBones.RightFoot, Human.FootR)
        };

        public void Apply()
        {
            foreach (Tie t in ties)
            {
                Quaternion rot = pose.Rot[t.Bone];
                t.To.rotation = rot * t.Turn;
                if (t.Moves) t.To.position = pose.At[t.Bone] + rot * t.At;
            }
        }
    }
}
