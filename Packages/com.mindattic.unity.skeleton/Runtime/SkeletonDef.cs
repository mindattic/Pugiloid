using System;
using System.Collections.Generic;
using UnityEngine;

namespace MindAttic.Skeletons
{
    /// <summary>One bone: where it joins its parent, how long it is, what it weighs and how it turns.</summary>
    [Serializable]
    public sealed class Bone
    {
        public string Name;
        /// <summary>Its place in the skeleton's list, always before its children. The root's is -1.</summary>
        public int Parent = -1;
        /// <summary>Its joint, in the parent's space, and its far end, in its own.</summary>
        public Vector3 Joint, End;
        /// <summary>Kilograms. A bone with none is only a link: it poses, but has no body of its own in physics.</summary>
        public float Mass;
        /// <summary>How far along it the mass is centred (0 at the joint, 1 at the end), and how thick it is, in metres.</summary>
        public float Centre = 0.5f, Radius = 0.05f;
        public BoneLimits Limits = BoneLimits.Free;
        /// <summary>The most its muscles can turn it with, in newton metres.</summary>
        public float Strength = 100f;

        public float Length => End.magnitude;
    }

    /// <summary>
    /// A skeleton to be built from: bones wired together by name. In the rest pose no bone is turned at all, so every bone's own X, Y and
    /// Z are the whole body's right, up and forward, and a joint limit is an angle from there.
    /// </summary>
    [Serializable]
    public sealed class SkeletonDef
    {
        public string Name;
        public List<Bone> Bones = new List<Bone>();

        public SkeletonDef(string name) => Name = name;

        /// <summary>Wires a bone to one already there; a null parent makes it the root. Set what else it needs on the bone it returns.</summary>
        public Bone Add(string name, string parent, Vector3 joint, Vector3 end, BoneLimits limits, float mass)
        {
            if (Bones.Count == 0 != (parent == null)) throw new ArgumentException("The first bone is the root, and the only one without a parent: " + name);
            if (Index(name) >= 0) throw new ArgumentException("There's already a bone called " + name);
            int at = parent == null ? -1 : Index(parent);
            if (parent != null && at < 0) throw new ArgumentException("No bone called " + parent + " to join " + name + " to");
            var b = new Bone { Name = name, Parent = at, Joint = joint, End = end, Limits = limits, Mass = mass };
            Bones.Add(b);
            return b;
        }

        public int Index(string name)
        {
            for (int i = 0; i < Bones.Count; i++) if (Bones[i].Name == name) return i;
            return -1;
        }

        public Bone this[string name]
        {
            get
            {
                int i = Index(name);
                return i >= 0 ? Bones[i] : throw new KeyNotFoundException(Name + " has no bone called " + name);
            }
        }

        public float Mass
        {
            get
            {
                float m = 0f;
                foreach (Bone b in Bones) m += b.Mass;
                return m;
            }
        }
    }
}
