using System;
using UnityEngine;

namespace MindAttic.Skeletons
{
    /// <summary>
    /// How far a joint turns, in degrees from the rest pose. A bone runs along its own Y, so Y is its twist and X and Z swing it.
    /// The two swings share one oval: a shoulder can't be all the way forward and all the way out at once.
    /// </summary>
    [Serializable]
    public struct BoneLimits
    {
        public Vector3 Min, Max;

        public BoneLimits(float minX, float maxX, float minY, float maxY, float minZ, float maxZ)
        {
            Min = new Vector3(minX, minY, minZ);
            Max = new Vector3(maxX, maxY, maxZ);
        }

        public static BoneLimits Free => new BoneLimits(-180f, 180f, -180f, 180f, -180f, 180f);
        public static BoneLimits Locked => new BoneLimits(0f, 0f, 0f, 0f, 0f, 0f);
        /// <summary>Bends one way only, as a knee or an elbow does.</summary>
        public static BoneLimits Hinge(float minX, float maxX) => new BoneLimits(minX, maxX, 0f, 0f, 0f, 0f);

        /// <summary>The same joint on the other side of the body.</summary>
        public BoneLimits Mirrored => new BoneLimits(Min.x, Max.x, -Max.y, -Min.y, -Max.z, -Min.z);

        /// <summary>The nearest turn to this one that the joint can make.</summary>
        public Quaternion Clamp(Quaternion q)
        {
            Split(q, out Vector3 swing, out float twist);
            swing.x = Side(swing.x, Min.x, Max.x, out float ax);
            swing.z = Side(swing.z, Min.z, Max.z, out float az);
            float over = Mathf.Sqrt(ax * ax + az * az);
            if (over > 1f) swing = swing / over;
            if (twist < Min.y || twist > Max.y)
            {
                // Past a stop, go to the nearer one, the short way round.
                float toMin = Mathf.Abs(Wrap(twist - Min.y)), toMax = Mathf.Abs(Wrap(twist - Max.y));
                twist = toMin < toMax ? Min.y : Max.y;
            }
            return Join(swing, twist);
        }

        static float Side(float v, float min, float max, out float share)
        {
            float most = v < 0f ? -min : max;
            if (most < 0.01f) { share = 0f; return 0f; }
            share = v / most;
            return v;
        }

        /// <summary>A turn as a swing (degrees about X and Z) after a twist (degrees about Y).</summary>
        public static void Split(Quaternion q, out Vector3 swing, out float twist)
        {
            if (q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            float n = Mathf.Sqrt(q.y * q.y + q.w * q.w);
            float ty = n > 1e-6f ? q.y / n : 0f, tw = n > 1e-6f ? q.w / n : 1f;
            twist = Wrap(2f * Bones.Atan2(ty, tw));
            // q times the twist undone.
            float sx = q.x * tw + q.z * ty, sz = q.z * tw - q.x * ty, sw = n;
            float s = Mathf.Sqrt(sx * sx + sz * sz);
            float angle = 2f * Bones.Atan2(s, sw);
            swing = s > 1e-6f ? new Vector3(sx / s * angle, 0f, sz / s * angle) : Vector3.zero;
        }

        public static Quaternion Join(Vector3 swing, float twist)
        {
            float angle = swing.magnitude;
            Quaternion s = angle > 1e-5f ? Bones.Turn(swing / angle, angle) : Quaternion.identity;
            return s * Bones.Turn(Vector3.up, twist);
        }

        static float Wrap(float a)
        {
            while (a > 180f) a -= 360f;
            while (a < -180f) a += 360f;
            return a;
        }
    }

    /// <summary>The bits of arithmetic the skeleton needs, in degrees.</summary>
    public static class Bones
    {
        const float Rad = (float)(Math.PI / 180.0);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x) / Rad;
        public static float Acos(float v) => (float)Math.Acos(v < -1f ? -1f : v > 1f ? 1f : v) / Rad;

        public static Quaternion Turn(Vector3 axis, float degrees)
        {
            float h = degrees * 0.5f * Rad, s = Mathf.Sin(h);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(h));
        }

        public static Quaternion Undo(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);

        /// <summary>v without its part along n (n has length 1).</summary>
        public static Vector3 Across(Vector3 v, Vector3 n) => v - n * Vector3.Dot(v, n);

        /// <summary>One turn as near to another as so many degrees allow.</summary>
        public static Quaternion Toward(Quaternion from, Quaternion to, float most)
        {
            float dot = Mathf.Abs(from.x * to.x + from.y * to.y + from.z * to.z + from.w * to.w);
            float angle = 2f * Acos(dot);
            return angle <= most ? to : Quaternion.Slerp(from, to, most / angle);
        }
    }
}
