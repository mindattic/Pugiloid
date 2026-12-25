using System;
using UnityEngine;
using M = ScrapJockey.MetalBuilder;
using R = ScrapJockey.Ring;

namespace ScrapJockey
{
    /// <summary>
    /// One person's shapes (RSB-T49), facing -Z with their feet at the origin. The head, the jaw, the eyes and each arm
    /// are pieces of their own, so a person can look round, talk, blink and move a hand.
    /// </summary>
    public sealed class Figure
    {
        public readonly M Body = new M(), Head = new M(), Jaw = new M(), Eyes = new M();
        public readonly M[] Arm = { new M(), new M() };
        public readonly Vector3[] Shoulder = new Vector3[2];
        /// <summary>Where the head turns on the neck, before Scale.</summary>
        public Vector3 Neck;
        /// <summary>From the neck to the line of the eyes.</summary>
        public float EyeLift;
        public float Scale = 1f, HeadScale = 1.12f;
        public float EyeY => (Neck.y + EyeLift * HeadScale) * Scale;
        public static readonly Vector3 JawPivot = new Vector3(0f, -0.022f, 0.012f), EyePivot = new Vector3(0f, 0f, -0.07f);
    }

    /// <summary>
    /// The people of the Long Patience (RSB-T49), modelled in code and drawn with the robots' own shader. Heads come from
    /// one sculpted face whose jaw, nose, cheeks and age differ; hair, clothes and what they carry are each person's own,
    /// picked so anyone can be told by their outline alone.
    /// </summary>
    public static class Cast
    {
        sealed class Face
        {
            public float Jaw = 1f, Chin = 0f, Nose = 1f, NoseWide = 1f, Hook = 0f, Bent = 0f, Cheek = 1f, Brow = 1f, Age = 0f, Wide = 1f, Long = 1f, Lips = 1f, Smile = 0f, BrowTilt = 0f, BrowThick = 1f, Eyes = 1f;
            public Color32 Skin, Hair;
        }

        static readonly Figure[] made = new Figure[Enum.GetValues(typeof(Who)).Length];

        public static Figure Of(Who who) => made[(int)who] ?? (made[(int)who] = Build(who));

        static Color32 C(int light, int polish) => new Color32((byte)light, 0, (byte)polish, 255);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Bump(float a) => (float)Math.Exp(-a * a);

        static float Along(float[] key, float at)
        {
            if (at <= key[0]) return key[1];
            for (int i = 2; i < key.Length; i += 2)
                if (at <= key[i])
                {
                    float t = (at - key[i - 2]) / (key[i] - key[i - 2]);
                    t = t * t * (3f - 2f * t) * 0.5f + t * 0.5f;
                    return key[i - 1] + (key[i + 1] - key[i - 1]) * t;
                }
            return key[key.Length - 1];
        }

        // ---------------------------------------------------------------- surfaces

        /// <summary>A skin over a grid of points; on says which are there. Wraps round when the last column meets the first.</summary>
        static void Sheet(M m, Color32 mat, int cols, int rows, Func<int, int, Vector3> at, Func<int, int, bool> on, bool facets, float centreZ = 0f)
        {
            var p = new Vector3[cols, rows];
            var n = new Vector3[cols, rows];
            for (int c = 0; c < cols; c++) for (int r = 0; r < rows; r++) p[c, r] = at(c, r);
            for (int pass = 0; pass < 2; pass++)
                for (int c = 0; c < cols - 1; c++)
                    for (int r = 0; r < rows - 1; r++)
                    {
                        if (on != null && !(on(c, r) && on(c + 1, r) && on(c, r + 1) && on(c + 1, r + 1))) continue;
                        Tri(m, mat, p, n, c, r, c + 1, r, c + 1, r + 1, pass == 0, facets, centreZ);
                        Tri(m, mat, p, n, c, r, c + 1, r + 1, c, r + 1, pass == 0, facets, centreZ);
                    }
        }

        static void Tri(M m, Color32 mat, Vector3[,] p, Vector3[,] n, int c0, int r0, int c1, int r1, int c2, int r2, bool measure, bool facets, float cz)
        {
            Vector3 a = p[c0, r0], b = p[c1, r1], c = p[c2, r2], f = Vector3.Cross(b - a, c - a);
            if (f.sqrMagnitude < 1e-16f) return;
            Vector3 mid = (a + b + c) / 3f;
            bool flip = Vector3.Dot(f, mid - new Vector3(0f, mid.y > 0.6f ? mid.y - 0.03f : mid.y * 0.6f, cz)) < 0f;
            if (flip) f = -f;
            if (measure)
            {
                n[c0, r0] = n[c0, r0] + f; n[c1, r1] = n[c1, r1] + f; n[c2, r2] = n[c2, r2] + f;
                return;
            }
            Vector3 fn = f.normalized;
            int i = m.Verts.Count;
            void Put(Vector3 v, Vector3 soft)
            {
                soft = soft.normalized;
                m.Verts.Add(v);
                m.Smooth.Add(soft);
                m.Normals.Add(facets ? fn : (soft + fn * 0.35f).normalized);
                m.Colors.Add(mat);
            }
            Put(a, n[c0, r0]);
            if (flip) { Put(c, n[c2, r2]); Put(b, n[c1, r1]); }
            else { Put(b, n[c1, r1]); Put(c, n[c2, r2]); }
            m.Tris.Add(i); m.Tris.Add(i + 1); m.Tris.Add(i + 2);
        }

        // ---------------------------------------------------------------- the head

        const int Cols = 33;
        static readonly float[] FaceRows = { -0.126f, -0.120f, -0.110f, -0.098f, -0.088f, -0.081f, -0.074f, -0.067f, -0.060f, -0.053f, -0.046f, -0.038f, -0.028f, -0.018f, -0.009f, 0f, 0.008f, 0.017f, 0.027f, 0.042f, 0.060f, 0.080f, 0.098f, 0.112f, 0.122f, 0.127f };
        const int MouthRow = 5;
        static readonly float[] WidthAt = { -0.126f, 0.022f, -0.118f, 0.038f, -0.1f, 0.05f, -0.08f, 0.0595f, -0.05f, 0.067f, 0f, 0.0725f, 0.04f, 0.0755f, 0.08f, 0.068f, 0.105f, 0.05f, 0.12f, 0.025f, 0.127f, 0.001f };
        static readonly float[] FrontAt = { -0.126f, 0.05f, -0.118f, 0.072f, -0.105f, 0.078f, -0.092f, 0.0735f, -0.08f, 0.079f, -0.06f, 0.081f, -0.02f, 0.079f, 0f, 0.078f, 0.02f, 0.0875f, 0.05f, 0.089f, 0.08f, 0.077f, 0.105f, 0.053f, 0.12f, 0.027f, 0.127f, 0.001f };
        static readonly float[] BackAt = { -0.126f, 0.012f, -0.1f, 0.036f, -0.06f, 0.064f, 0f, 0.088f, 0.04f, 0.098f, 0.08f, 0.088f, 0.105f, 0.062f, 0.12f, 0.03f, 0.127f, 0.001f };
        static readonly float[] NoseAt = { -0.066f, 0f, -0.058f, 0.007f, -0.052f, 0.022f, -0.045f, 0.0275f, -0.03f, 0.02f, 0f, 0.0085f, 0.015f, 0.002f, 0.025f, 0f };

        static float Turn(int c)
        {
            float s = c / (float)(Cols - 1) * 2f - 1f;          // -1 .. 1, the face in the middle, packed closer there
            return Mathf.PI * s * (0.45f + 0.55f * s * s);
        }

        static Vector3 Skin(Face f, float a, float y)
        {
            float jaw = y < -0.03f ? 1f + (f.Jaw - 1f) * Mathf.Clamp01((-0.03f - y) / 0.05f) : 1f;
            float w = Along(WidthAt, y) * f.Wide * jaw, front = Along(FrontAt, y), back = Along(BackAt, y);
            float cs = Mathf.Cos(a), sn = Mathf.Sin(a), pow = 0.86f;
            float x = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), pow) * w;
            float z = cs >= 0f ? -Mathf.Pow(cs, pow) * front : Mathf.Pow(-cs, pow) * back;
            if (cs > 0f)
            {
                float ax = Mathf.Abs(x), side = Mathf.Sign(x), o = 0f;
                float nx = x - f.Bent * Bump((y + 0.022f) / 0.018f), nw = (y < -0.035f ? 0.0125f : 0.0085f) * f.NoseWide;
                o += Along(NoseAt, y) * f.Nose * Bump(nx / nw);
                o += f.Hook * 0.008f * Bump((y + 0.012f) / 0.011f) * Bump(nx / 0.009f);
                o += 0.006f * Bump((ax - 0.0145f * f.NoseWide) / 0.006f) * Bump((y + 0.052f) / 0.007f);              // nostril wings
                o -= 0.0155f * Bump((ax - 0.0315f) / 0.0165f) * Bump((y + 0.001f) / 0.0125f);                        // the sockets
                o += 0.0055f * f.Brow * Bump((ax - 0.028f) / 0.024f) * Bump((y - 0.021f) / 0.007f);
                o += 0.0065f * f.Cheek * Bump((ax - 0.049f) / 0.016f) * Bump((y + 0.03f) / 0.013f);
                o -= (0.003f + 0.009f * f.Age) * f.Cheek * Bump((ax - 0.047f) / 0.014f) * Bump((y + 0.068f) / 0.02f); // hollow of the cheek
                o -= 0.0055f * f.Age * Bump((ax - 0.024f - (-0.05f - y) * 0.35f) / 0.0055f) * Bump((y + 0.066f) / 0.017f);   // the line beside the mouth
                o -= 0.004f * f.Age * Bump((ax - 0.03f) / 0.014f) * Bump((y + 0.0165f) / 0.004f);                    // under the eye
                float mouth = -0.081f + f.Smile * 0.008f * (ax / 0.025f) * (ax / 0.025f);
                o += 0.0055f * f.Lips * Bump(x / 0.019f) * (Bump((y - mouth - 0.006f) / 0.005f) + 1.1f * Bump((y - mouth + 0.007f) / 0.005f));
                o -= 0.005f * Bump(x / 0.025f) * Bump((y - mouth) / 0.0035f);
                o += f.Chin * 0.01f * Bump(x / 0.024f) * Bump((y + 0.112f) / 0.011f);
                z -= o * Mathf.Pow(cs, 0.35f);
                x += side * 0.0025f * f.Cheek * Bump((y + 0.028f) / 0.014f) * Bump((ax - 0.062f) / 0.014f);
            }
            float lower = y < 0f ? y * f.Long : y;
            return V(x, lower, z);
        }

        static void Head(Figure g, Face f, bool ears = true, float earOut = 1f)
        {
            float mouthY = FaceRows[MouthRow];
            int up = FaceRows.Length - MouthRow;
            Sheet(g.Head, f.Skin, Cols, up, (c, r) => Skin(f, Turn(c), FaceRows[MouthRow + r]), null, false);
            Sheet(g.Jaw, f.Skin, Cols, MouthRow + 1, (c, r) => Skin(f, Turn(c), FaceRows[r]) - Figure.JawPivot, null, false);
            // The dark of the mouth behind the lips.
            Color32 dark = C(18, 0);
            g.Head.At(0f, mouthY * f.Long - 0.004f, -0.018f);
            g.Head.Loft(dark, 10, 2f, new R(-0.02f, 0.034f * f.Jaw, 0.052f), new R(0.004f, 0.036f * f.Jaw, 0.054f));
            if (ears)
                foreach (float s in new[] { -1f, 1f })
                {
                    g.Head.Mirror(s).At(0.071f * f.Wide, -0.014f, 0.012f, 0f, -24f * earOut, 6f);
                    g.Head.Cut(f.Skin, 0.012f, 0.35f, 0f, -0.008f, -0.022f, 0.004f, -0.027f, 0.0165f * earOut, -0.002f, 0.021f * earOut, 0.019f, 0.007f, 0.029f, -0.009f, 0.018f);
                }
            g.Head.Mirror(1f);
            // Eyes: a pale sliver under a heavy lid, with a dark iris. A separate piece, so they can close.
            foreach (float s in new[] { -1f, 1f })
            {
                float k = f.Eyes;
                float z = Skin(f, 0.44f, 0f).z + 0.0005f;
                Vector3 e = V(0.0305f, -0.001f, z) - Figure.EyePivot;
                g.Eyes.Mirror(s).At(e.x, e.y, e.z, 0f, -14f, -3f);
                g.Eyes.Cut(C(Math.Min(225, f.Skin.r + 45), 60), 0.004f, 0.3f, 3f, -0.0145f * k, -0.002f * k, -0.005f * k, 0.0062f * k, 0.007f * k, 0.006f * k, 0.0158f * k, 0.0005f * k, 0.006f * k, -0.006f * k, -0.006f * k, -0.006f * k);
                g.Eyes.At(e.x - 0.0005f, e.y + 0.0008f, e.z - 0.0035f, 0f, -14f, 0f);
                g.Eyes.Cut(C(8, 0), 0.0025f, 0.3f, 0f, -0.0045f * k, -0.0062f * k, 0.0045f * k, -0.0062f * k, 0.0062f * k, 0.0005f * k, 0.0045f * k, 0.0066f * k, -0.0045f * k, 0.0066f * k, -0.0062f * k, 0.0005f * k);
                // Upper lid and brow stay on the head.
                g.Head.Mirror(s).At(0.0305f, 0.0068f * k, z - 0.0035f, 22f, -14f, -4f);
                g.Head.Cut(C(Math.Max(20, f.Skin.r / 3), 0), 0.005f, 0.2f, 3f, -0.0145f * k, -0.0022f * k, -0.003f * k, 0.0012f * k, 0.0075f * k, 0.0008f * k, 0.0158f * k, -0.0036f * k, 0.014f * k, 0.0012f * k, 0.004f * k, 0.0042f * k, -0.006f * k, 0.0042f * k, -0.0145f * k, 0.0012f * k);
                float bz = Skin(f, 0.4f, 0.022f).z;
                g.Head.At(0.031f, 0.0245f + 0.009f * (f.Eyes - 1f), bz - 0.0005f, 0f, -20f, -4f + f.BrowTilt);
                float bt = 0.0042f * f.BrowThick;
                g.Head.Cut(f.Hair, 0.0045f, 0.3f, 3f, -0.0175f, -bt, -0.0165f, bt * 0.8f, 0.004f, bt * 1.1f, 0.0185f, -bt * 0.4f, 0.017f, -bt * 1.1f, 0.002f, -bt * 0.4f);
            }
            g.Head.Mirror(1f);
            g.Eyes.Mirror(1f);
        }

        /// <summary>Hair as a shell over the scalp from a hairline up; thick says how far it stands off at each turn and height.</summary>
        static void Hair(M m, Face f, Color32 mat, Func<float, float> line, Func<float, float, float> thick, bool facets = true)
        {
            const int cols = 41, rows = 13;
            Sheet(m, mat, cols, rows, (c, r) =>
            {
                float a = -Mathf.PI + c / (float)(cols - 1) * Mathf.PI * 2f, low = line(a);
                float y = r == 0 ? low : low + (0.127f - low) * (1f - Mathf.Pow(1f - (r - 1) / (float)(rows - 2), 1.35f));
                Vector3 p = Skin(f, a, y);
                float upness = Mathf.Clamp01((y - 0.055f) / 0.07f);
                Vector3 outward = V(p.x, 0f, p.z).normalized * (1f - 0.65f * upness) + Vector3.up * upness;
                // The first row lies on the skin, so the edge has a thickness.
                return p + outward * (r == 0 ? -0.001f : Mathf.Max(0f, thick(a, y)));
            }, null, facets);
        }

        /// <summary>The hairline of a face seen from the front: how high it starts at this turn.</summary>
        static float Line(float a, float front, float side, float back)
        {
            float k = Mathf.Abs(a) / Mathf.PI;
            return k < 0.3f ? front + (front - side) * -Mathf.Pow(k / 0.3f, 3f) : k < 0.55f ? side + (back - side) * (k - 0.3f) / 0.25f : back;
        }

        // ---------------------------------------------------------------- bodies

        sealed class Dress
        {
            public Color32 Coat, Trim, Under;
            public float Wide = 1f, Deep = 1f, Hem = 0.05f, Flare = 1f, Slope = 0f, Waist = 1f;
        }

        const float ShoulderY = 1.4f, NeckY = 1.455f;

        static void Torso(Figure g, Face f, Dress d, float neck = 1f)
        {
            M m = g.Body;
            float w = d.Wide, z = d.Deep;
            m.At(0f, 0f, 0f);
            m.Loft(f.Skin, 12, 2f, new R(1.36f, 0.075f * neck, 0.07f, 0.01f), new R(1.44f, 0.056f * neck, 0.058f, 0.008f), new R(1.56f, 0.05f * neck, 0.056f, 0.002f));
            m.Loft(d.Coat, 14, 2.3f,
                new R(d.Hem, (d.Hem > 0.45f ? 0.176f : 0.21f) * w * d.Flare, (d.Hem > 0.45f ? 0.14f : 0.17f) * z * d.Flare), new R(Mathf.Max(0.55f, d.Hem + 0.03f), (d.Hem > 0.45f ? 0.176f : 0.195f) * w * (0.5f + d.Flare * 0.5f), 0.142f * z), new R(0.92f, 0.165f * w * d.Waist, 0.122f * z * d.Waist, 0.004f),
                new R(1.05f, 0.162f * w * d.Waist, 0.12f * z * d.Waist), new R(1.22f, 0.19f * w, 0.132f * z, -0.004f), new R(1.33f - d.Slope * 0.5f, 0.203f * w, 0.122f * z), new R(1.395f - d.Slope, 0.186f * w, 0.1f * z, 0.004f),
                new R(1.435f - d.Slope * 0.4f, 0.12f * w, 0.082f, 0.008f), new R(1.46f, 0.072f, 0.07f, 0.008f));
            if (d.Hem > 0.2f)
                foreach (float s in new[] { -1f, 1f })
                {
                    m.Mirror(s).At(0f, 0f, 0f);
                    m.Loft(d.Under, 10, 2.4f, new R(0.09f, 0.055f * w, 0.062f, 0f, 0.095f * w), new R(0.45f, 0.068f * w, 0.078f, -0.006f, 0.095f * w), new R(0.95f, 0.085f * w, 0.1f, 0f, 0.085f * w));
                    m.Loft(C(60, 120), 10, 2.8f, new R(0f, 0.058f, 0.14f, -0.045f, 0.1f * w), new R(0.05f, 0.056f, 0.13f, -0.04f, 0.1f * w), new R(0.12f, 0.052f, 0.07f, 0f, 0.098f * w));
                    m.Mirror(1f);
                }
            g.Neck = V(0f, NeckY, 0.004f);
            g.EyeLift = 0.14f;
            for (int i = 0; i < 2; i++) g.Shoulder[i] = V((i == 0 ? -1f : 1f) * 0.185f * w, ShoulderY - 0.03f - d.Slope, 0.004f);
        }

        /// <summary>A sleeve bent at an elbow to a hand, in the body's space. i 0 is the arm on the left of the picture.</summary>
        static void Arm(Figure g, int i, Color32 sleeve, Color32 cuff, Color32 skin, Vector3 elbow, Vector3 hand, float thick = 1f, float roll = 0f, bool glove = false)
        {
            M m = g.Arm[i];
            Vector3 o = g.Shoulder[i], e = elbow - o, h = hand - o, d = (h - e).normalized;
            float s = i == 0 ? -1f : 1f;
            m.At(0f, 0f, 0f);
            m.Loft(sleeve, 10, 2f, new R(-0.045f, 0.056f * thick, 0.06f * thick), new R(0f, 0.062f * thick, 0.066f * thick), new R(0.034f, 0.046f * thick, 0.052f * thick, 0f, -s * 0.01f), new R(0.05f, 0.02f, 0.03f, 0f, -s * 0.02f));
            m.Rod(sleeve, V(0f, 0f, 0f), e, 0.058f * thick, 0.047f * thick, 10);
            m.At(e, Quaternion.identity);
            m.Loft(sleeve, 8, 2f, new R(-0.045f * thick, 0.022f * thick, 0.022f * thick), new R(-0.018f, 0.046f * thick, 0.046f * thick), new R(0.018f, 0.046f * thick, 0.046f * thick), new R(0.045f * thick, 0.022f * thick, 0.022f * thick));
            m.At(0f, 0f, 0f);
            Vector3 wrist = h - d * 0.05f;
            m.Rod(sleeve, e, wrist, 0.047f * thick, 0.037f * thick, 10);
            m.Rod(cuff, wrist - d * 0.03f, wrist + d * 0.008f, 0.042f * thick, 0.043f * thick, 10);
            // A hand: a palm, a block of fingers folded over, and a thumb.
            Color32 k = glove ? cuff : skin;
            float big = glove ? 1.25f : 1f;
            Quaternion q = Rigging.Along(d, Vector3.right) * Quaternion.Euler(0f, roll, 0f);
            m.At(wrist, q);
            m.Loft(k, 8, 2.8f, new R(0f, 0.025f * big, 0.02f * big), new R(0.035f * big, 0.038f * big, 0.02f * big), new R(0.075f * big, 0.04f * big, 0.022f * big, -0.004f), new R(0.105f * big, 0.034f * big, 0.022f * big, -0.018f), new R(0.115f * big, 0.026f * big, 0.014f * big, -0.026f));
            m.Rod(k, V(-s * 0.026f * big, 0.03f, -0.006f), V(-s * 0.042f * big, 0.075f * big, -0.03f), 0.0135f * big, 0.01f * big, 6);
        }

        /// <summary>A collar standing round the neck, open at the front by gap (radians each side).</summary>
        static void Lined(M m, Color32 mat, Color32 lining, int cols, int rows, Func<int, int, Vector3> at, float centreZ, Vector3 middle)
        {
            Sheet(m, mat, cols, rows, at, null, true, centreZ);
            // The inside is the same cloth a little nearer the middle, facing the other way.
            int i = m.Verts.Count;
            Sheet(m, lining, cols, rows, (c, r) => { Vector3 p = at(c, r), d = middle - p; return p + d.normalized * 0.01f; }, null, true, centreZ);
            for (; i < m.Verts.Count; i += 3)
            {
                (m.Verts[i + 1], m.Verts[i + 2]) = (m.Verts[i + 2], m.Verts[i + 1]);
                for (int k = 0; k < 3; k++) { m.Normals[i + k] = -m.Normals[i + k]; m.Smooth[i + k] = -m.Smooth[i + k]; }
            }
        }

        static void Collar(M m, Color32 mat, float low, float high, float r0, float r1, float gap, float backUp = 0f, float frontDrop = 0f, float z = 0.008f)
        {
            const int cols = 25;
            Lined(m, mat, C(Math.Max(24, mat.r * 5 / 9), 20), cols, 3, (c, r) =>
            {
                float a = gap + (Mathf.PI * 2f - gap * 2f) * c / (cols - 1), k = r / 2f, rad = r0 + (r1 - r0) * k;
                float back = (1f - Mathf.Cos(a)) * 0.5f;
                return V(Mathf.Sin(a) * rad, low + (high - low + backUp * back) * k - frontDrop * (1f - back) * (1f - k), z - Mathf.Cos(a) * rad);
            }, z, V(0f, high, z));
        }

        static void Lapels(M m, Color32 mat, float wide = 1f, float low = 1.08f, float z = -0.128f)
        {
            m.At(0f, 0f, z, -4f);
            m.CutPair(mat, 0.016f, 0.12f, 1.4f, 0.006f, low, 0.05f * wide, 1.27f, 0.088f * wide, 1.31f, 0.07f, 1.34f, 0.06f, 1.42f, 0.036f, 1.44f);
        }

        // ---------------------------------------------------------------- everyone

        static Figure Build(Who who)
        {
            var g = new Figure();
            Face f;
            Dress d;
            switch (who)
            {
                case Who.Clerk: Clerk(g); break;
                case Who.Bettany: Bettany(g); break;
                case Who.Ossian: Ossian(g); break;
                case Who.Wren: Wren(g, false); break;
                case Who.WrenGrown: Wren(g, true); break;
                case Who.Dov: Dov(g); break;
                case Who.Thole: Thole(g); break;
                case Who.Dray: Dray(g); break;
                case Who.Vantongeren: Vantongeren(g); break;
                case Who.Mostyn: Mostyn(g); break;
                case Who.Lisk: Lisk(g); break;
                case Who.Jory: Twin(g, -1f); break;
                case Who.Bram: Twin(g, 1f); break;
                case Who.Vey: Vey(g); break;
                case Who.Sunniva: Sunniva(g); break;
                case Who.Abara: Abara(g); break;
                case Who.Sharie: Sharie(g); break;
                default:
                    f = new Face { Skin = C(120, 40), Hair = C(40, 60) };
                    d = new Dress { Coat = C(70, 60), Trim = C(90, 60), Under = C(50, 40) };
                    Torso(g, f, d);
                    Head(g, f);
                    break;
            }
            return g;
        }

        /// <summary>Ines Quillon, 58: a high stiff collar, hair cut square as a ruler, a ledger held open.</summary>
        static void Clerk(Figure g)
        {
            var f = new Face { Skin = C(178, 50), Hair = C(60, 200), Jaw = 0.94f, Nose = 1.05f, Cheek = 1.2f, Age = 0.55f, Long = 1.05f, Lips = 0.8f, BrowThick = 0.8f };
            var d = new Dress { Coat = C(66, 120), Trim = C(190, 160), Under = C(40, 60), Wide = 0.93f, Hem = 0.03f, Flare = 1.12f, Waist = 0.94f };
            g.Scale = 1.0f;
            Torso(g, f, d, 0.92f);
            Head(g, f, false);
            // The bob: a fringe straight across and sides cut level with the jaw.
            Hair(g.Head, f, f.Hair, a => Line(a, 0.04f, -0.06f, -0.06f), (a, y) => 0.019f);
            Sheet(g.Head, f.Hair, 25, 4, (c, r) =>
            {
                float a = 0.78f + (Mathf.PI * 2f - 1.56f) * c / 24f, k = r / 3f, w = 0.099f + 0.012f * k;
                return V(Mathf.Sin(a) * w, 0.0f - k * 0.112f, 0.004f - Mathf.Cos(a) * (w + 0.004f));
            }, null, true);
            // Robe front, a pale band down it, and the fan collar.
            g.Body.At(0f, 0f, -0.131f, -2f);
            g.Body.Cut(d.Trim, 0.014f, 0.12f, 1.2f, -0.03f, 0.3f, 0.03f, 0.3f, 0.036f, 1.36f, 0f, 1.4f, -0.036f, 1.36f);
            Collar(g.Body, d.Trim, 1.41f, 1.5f, 0.085f, 0.15f, 0.62f, 0.085f);
            Collar(g.Body, d.Coat, 1.4f, 1.49f, 0.092f, 0.158f, 0.6f, 0.08f);
            // The ledger, open on both forearms.
            Arm(g, 0, d.Coat, d.Trim, f.Skin, V(-0.25f, 1.12f, -0.02f), V(-0.12f, 1.12f, -0.27f), 1.05f, 60f);
            Arm(g, 1, d.Coat, d.Trim, f.Skin, V(0.25f, 1.12f, -0.02f), V(0.12f, 1.12f, -0.27f), 1.05f, -60f);
            Vector3 o = g.Shoulder[0];
            foreach (float s in new[] { -1f, 1f })
            {
                g.Arm[0].At(V(s * 0.105f, 1.165f, -0.3f) - o, Quaternion.Euler(62f, 0f, s * 9f));
                g.Arm[0].Loft(C(70, 180), 4, 6f, new R(-0.013f, 0.118f, 0.16f), new R(0f, 0.118f, 0.16f));
                g.Arm[0].Loft(C(215, 20), 4, 6f, new R(0.0f, 0.104f, 0.146f), new R(0.017f, 0.1f, 0.144f));
            }
            // Spectacles on a chain, resting low.
            Glasses(g.Head, f, C(120, 255), 0.018f, -0.016f, true);
        }

        static void Glasses(M m, Face f, Color32 mat, float r, float drop, bool half = false)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 c = V(s * 0.031f, drop, -0.103f);
                int n = 14;
                for (int i = 0; i < n; i++)
                {
                    float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1) / (float)n * Mathf.PI * 2f;
                    if (half && Mathf.Sin((a0 + a1) * 0.5f) > 0.3f) continue;
                    m.At(0f, 0f, 0f);
                    m.Rod(mat, c + V(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, Mathf.Abs(Mathf.Cos(a0)) * 0.002f), c + V(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, Mathf.Abs(Mathf.Cos(a1)) * 0.002f), 0.0018f, 0.0018f, 4);
                }
                m.Rod(mat, c + V(s * r, 0.002f, 0f), V(s * 0.077f, -0.002f, 0.005f), 0.0018f, 0.0018f, 4);
            }
            m.Rod(mat, V(-0.031f + r, drop + 0.002f, -0.103f), V(0.031f - r, drop + 0.002f, -0.103f), 0.0018f, 0.0018f, 4);
        }

        /// <summary>Bettany Roake, 71: small, a knot of white hair, a towel round her neck and a stick cut from pump rod.</summary>
        static void Bettany(Figure g)
        {
            var f = new Face { Skin = C(196, 40), Hair = C(250, 70), Jaw = 1.02f, Chin = 0.8f, Nose = 1.08f, NoseWide = 1.2f, Bent = 0.007f, Cheek = 1.35f, Age = 1f, Lips = 0.55f, BrowTilt = 5f, BrowThick = 0.9f, Brow = 1.2f };
            var d = new Dress { Coat = C(92, 30), Trim = C(230, 30), Under = C(50, 40), Wide = 0.95f, Hem = 0.62f, Flare = 1f, Slope = 0.025f };
            g.Scale = 0.9f;
            g.HeadScale = 1.16f;
            Torso(g, f, d);
            Head(g, f);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.074f, 0.0f, -0.055f), (a, y) => 0.007f + 0.004f * Mathf.Abs(Mathf.Sin(a * 6f)));
            g.Head.At(0f, 0.135f, 0.035f, 24f);
            g.Head.Loft(f.Hair, 9, 2f, new R(-0.012f, 0.022f, 0.022f), new R(0.004f, 0.039f, 0.037f), new R(0.024f, 0.035f, 0.033f), new R(0.04f, 0.014f, 0.014f));
            g.Head.Rod(C(140, 230), V(-0.062f, 0.008f, 0f), V(0.062f, 0.026f, 0f), 0.0035f, 0.0025f, 5);
            // The towel: a roll round the neck and two ends down the front.
            Collar(g.Body, d.Trim, 1.4f, 1.475f, 0.128f, 0.088f, 0.42f, 0.03f, 0.03f);
            foreach (float s in new[] { -1f, 1f })
            {
                g.Body.Mirror(s).At(0.072f, 1.2f, -0.137f, -5f, -8f, s * 1.5f);
                g.Body.Cut(d.Trim, 0.022f, 0.12f, 1f, -0.042f, -0.11f - s * 0.03f, 0.042f, -0.1f - s * 0.03f, 0.038f, 0.18f, 0.012f, 0.23f, -0.03f, 0.2f);
                g.Body.Cut(C(120, 30), 0.024f, 0.05f, 1f, -0.043f, -0.075f - s * 0.03f, 0.043f, -0.066f - s * 0.03f, 0.043f, -0.05f - s * 0.03f, -0.043f, -0.058f - s * 0.03f);
            }
            g.Body.Mirror(1f);
            // Rolled sleeves. One hand on the stick, one hooked in the towel.
            Arm(g, 0, d.Coat, C(120, 30), f.Skin, V(-0.27f, 1.12f, 0.02f), V(-0.27f, 0.93f, -0.2f), 0.95f, 40f);
            Arm(g, 1, d.Coat, C(120, 30), f.Skin, V(0.26f, 1.13f, 0f), V(0.09f, 1.22f, -0.19f), 0.95f, -30f);
            Vector3 o = g.Shoulder[0];
            g.Arm[0].At(0f, 0f, 0f);
            g.Arm[0].Rod(C(150, 230), V(-0.285f, 0f, -0.27f) - o, V(-0.27f, 0.955f, -0.215f) - o, 0.0125f, 0.0125f, 8);
            g.Arm[0].Rod(C(190, 250), V(-0.33f, 0.955f, -0.215f) - o, V(-0.21f, 0.965f, -0.215f) - o, 0.019f, 0.019f, 8);
        }

        /// <summary>Ossian Pell, 34: long and stooped, a beard, a lamp on his brow, an apron of tools, a part in his hand.</summary>
        static void Ossian(Figure g)
        {
            var f = new Face { Skin = C(150, 40), Hair = C(48, 60), Jaw = 0.95f, Nose = 1.2f, NoseWide = 0.95f, Cheek = 0.9f, Age = 0.25f, Long = 1.1f, BrowTilt = 5f, BrowThick = 1.35f, Wide = 0.96f };
            var d = new Dress { Coat = C(120, 30), Trim = C(74, 70), Under = C(60, 40), Wide = 0.92f, Hem = 0.72f, Slope = 0.03f, Deep = 0.95f };
            g.Scale = 1.07f;
            Torso(g, f, d, 0.95f);
            g.Neck = V(0f, 1.455f, -0.022f);
            Head(g, f);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.066f, -0.02f, -0.06f), (a, y) => 0.016f + 0.014f * Mathf.Abs(Mathf.Sin(a * 4.3f + y * 60f)));
            Beard(g, f, 0.02f, 0.04f);
            // The lamp and its strap.
            g.Head.At(0f, 0.066f, 0f, -6f);
            g.Head.Loft(C(70, 120), 14, 2f, new R(-0.011f, 0.094f, 0.106f), new R(0.011f, 0.092f, 0.104f));
            g.Head.At(0f, 0f, 0f);
            g.Head.Rod(C(160, 230), V(0f, 0.078f, -0.098f), V(0f, 0.082f, -0.135f), 0.022f, 0.027f, 10);
            g.Head.Rod(M.Glow, V(0f, 0.082f, -0.134f), V(0f, 0.0825f, -0.138f), 0.02f, 0.02f, 10);
            // Apron with a bib full of tools.
            g.Body.At(0f, 0f, -0.127f);
            g.Body.Cut(d.Trim, 0.016f, 0.08f, 1.3f, -0.12f, 0.6f, 0.12f, 0.6f, 0.13f, 1.02f, 0.092f, 1.29f, -0.092f, 1.29f, -0.13f, 1.02f);
            g.Body.At(0f, 0f, -0.143f);
            g.Body.Cut(C(100, 70), 0.012f, 0.08f, 1.3f, -0.08f, 1.08f, 0.08f, 1.08f, 0.08f, 1.19f, -0.08f, 1.19f);
            for (int i = 0; i < 4; i++)
                g.Body.Rod(C(190, 250), V(-0.06f + i * 0.036f, 1.15f, -0.012f), V(-0.064f + i * 0.04f, 1.235f + (i % 2) * 0.026f, -0.012f), 0.0065f, 0.0085f, 6);
            foreach (float s in new[] { -1f, 1f }) { g.Body.At(0f, 0f, 0f); g.Body.Rod(d.Trim, V(s * 0.085f, 1.28f, -0.137f), V(s * 0.075f, 1.45f, -0.04f), 0.012f, 0.012f, 6); }
            Arm(g, 0, d.Coat, C(150, 40), f.Skin, V(-0.25f, 1.1f, 0.03f), V(-0.2f, 0.88f, -0.13f), 0.88f, 30f);
            Arm(g, 1, d.Coat, C(150, 40), f.Skin, V(0.27f, 1.12f, 0f), V(0.15f, 1.2f, -0.24f), 0.88f, -20f);
            // The part he's talking to: a small gear on a stub of shaft.
            Vector3 o = g.Shoulder[1];
            Vector3 at = V(0.13f, 1.275f, -0.28f) - o;
            g.Arm[1].At(0f, 0f, 0f);
            g.Arm[1].Rod(C(200, 255), at + V(0f, 0f, -0.018f), at + V(0f, 0f, 0.018f), 0.05f, 0.05f, 10);
            g.Arm[1].Rod(C(90, 200), at + V(0f, 0f, -0.032f), at + V(0f, 0f, 0.032f), 0.018f, 0.018f, 8);
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                Vector3 e = V(Mathf.Cos(a), Mathf.Sin(a), 0f);
                g.Arm[1].Rod(C(200, 255), at + e * 0.045f, at + e * 0.066f, 0.0115f, 0.008f, 4);
            }
        }

        /// <summary>A beard: a shell over the jaw, moving with it.</summary>
        static void Beard(Figure g, Face f, float thick, float drop, float upTo = -0.045f)
        {
            const int cols = 21, rows = 7;
            Vector3 At(int c, int r, bool jaw)
            {
                float a = -1.75f + 3.5f * c / (cols - 1), k = r / (float)(rows - 1);
                float top = Mathf.Abs(a) > 0.62f ? upTo + 0.03f * Mathf.Clamp01((Mathf.Abs(a) - 0.62f) / 0.8f) : -0.0905f, y = -0.123f + (top + 0.123f) * k;
                Vector3 p = Skin(f, a, y);
                float front = Mathf.Max(0f, Mathf.Cos(a));
                p += V(p.x, 0f, p.z).normalized * thick * (0.35f + 0.65f * Mathf.Sin(Mathf.Clamp01(1.15f - k) * 1.57f)) * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(a * 5f + r)));
                p.y -= drop * (1f - k) * (1f - k) * (0.25f + 0.75f * front);
                return p - Figure.JawPivot;
            }
            Sheet(g.Jaw, f.Hair, cols, rows, (c, r) => At(c, r, true), null, true, -0.01f);
            // The moustache stays on the lip.
            float mz = Skin(f, 0f, -0.07f).z;
            g.Head.At(0f, -0.0685f * f.Long, mz + 0.003f);
            g.Head.CutPair(f.Hair, 0.011f, 0.2f, 5f, 0f, 0.005f, 0.014f, 0.006f, 0.034f, -0.013f, 0.03f, -0.02f, 0.012f, -0.0075f, 0f, -0.006f);
        }

        /// <summary>Wren Adeyemi-Strand, 12: two puffs of hair, somebody else's jacket, a bucket. Grown: one crown of hair and a flight suit.</summary>
        static void Wren(Figure g, bool grown)
        {
            var f = grown
                ? new Face { Skin = C(142, 80), Hair = C(38, 30), Jaw = 0.92f, Nose = 0.85f, NoseWide = 1.25f, Cheek = 1.15f, Lips = 1.4f, Smile = 0.5f, BrowTilt = 2f }
                : new Face { Skin = C(142, 80), Hair = C(38, 30), Jaw = 0.9f, Nose = 0.65f, NoseWide = 1.25f, Cheek = 0.7f, Lips = 1.3f, Smile = 0.4f, BrowTilt = 4f, Long = 0.8f, Wide = 1.05f, BrowThick = 0.8f, Eyes = 1.3f };
            g.Scale = grown ? 0.99f : 0.8f;
            g.HeadScale = grown ? 1.1f : 1.3f;
            var d = grown
                ? new Dress { Coat = C(196, 80), Trim = C(90, 150), Under = C(180, 80), Wide = 0.9f, Hem = 0.86f, Waist = 0.95f }
                : new Dress { Coat = C(168, 40), Trim = C(90, 60), Under = C(70, 40), Wide = 1.02f, Hem = 0.66f, Flare = 1.08f, Slope = 0.03f, Waist = 1.05f };
            Torso(g, f, d, grown ? 0.9f : 0.78f);
            Head(g, f);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.07f, -0.01f, -0.055f), (a, y) => 0.008f);
            void Puff(Vector3 at, float r, int seed)
            {
                Sheet(g.Head, f.Hair, 15, 9, (c, i) =>
                {
                    float a = c % 14 / 14f * Mathf.PI * 2f, b = Mathf.PI * i / 8f, k = r * (1f + 0.1f * Mathf.Sin(a * 5f + i * 2.4f + seed) * Mathf.Sin(b));
                    return at + V(Mathf.Sin(b) * Mathf.Cos(a) * k, Mathf.Cos(b) * k * 0.95f, Mathf.Sin(b) * Mathf.Sin(a) * k);
                }, null, true, at.z);
            }
            if (grown)
            {
                Puff(V(0f, 0.15f, 0.045f), 0.098f, 1);
                g.Head.At(0f, 0.095f, 0.03f, 22f);
                g.Head.Loft(C(215, 90), 12, 2f, new R(-0.012f, 0.072f, 0.072f), new R(0.012f, 0.068f, 0.068f));
                // A flight suit: the neck ring, webbing, a pack on one shoulder.
                g.Body.At(0f, 1.455f, 0.004f, -6f);
                g.Body.Loft(C(150, 240), 16, 2f, new R(-0.022f, 0.118f, 0.112f), new R(0.004f, 0.124f, 0.118f), new R(0.022f, 0.108f, 0.102f));
                g.Body.At(0f, 0f, -0.128f);
                g.Body.CutPair(d.Trim, 0.018f, 0.1f, 1.2f, 0.07f, 0.95f, 0.1f, 0.95f, 0.105f, 1.4f, 0.075f, 1.4f);
                g.Body.Cut(d.Trim, 0.02f, 0.1f, 1.2f, -0.13f, 1.13f, 0.13f, 1.13f, 0.13f, 1.165f, -0.13f, 1.165f);
                g.Body.Cut(C(220, 240), 0.03f, 0.2f, 1.2f, -0.028f, 1.12f, 0.028f, 1.12f, 0.028f, 1.175f, -0.028f, 1.175f);
                Arm(g, 0, d.Coat, d.Trim, f.Skin, V(-0.24f, 1.11f, 0.03f), V(-0.2f, 0.89f, -0.06f), 0.92f, 20f);
                Arm(g, 1, d.Coat, d.Trim, f.Skin, V(0.24f, 1.12f, 0.02f), V(0.12f, 1.3f, -0.16f), 0.92f, -30f);
                g.Body.At(0.02f, 1.2f, 0.19f);
                g.Body.Loft(C(80, 60), 10, 3f, new R(-0.2f, 0.13f, 0.075f), new R(0f, 0.15f, 0.09f), new R(0.17f, 0.13f, 0.08f), new R(0.24f, 0.08f, 0.05f));
                return;
            }
            Puff(V(-0.083f, 0.108f, 0.02f), 0.058f, 0);
            Puff(V(0.083f, 0.108f, 0.02f), 0.058f, 2);
            foreach (float s in new[] { -1f, 1f }) { g.Head.At(0f, 0f, 0f); g.Head.Rod(C(230, 120), V(s * 0.046f, 0.082f, 0.012f), V(s * 0.056f, 0.09f, 0.014f), 0.03f, 0.03f, 10); }
            // The jacket: big collar, one long flap, sleeves turned back twice.
            Collar(g.Body, C(205, 40), 1.4f, 1.475f, 0.1f, 0.155f, 0.5f, 0.02f, 0.02f);
            g.Body.At(0f, 0f, -0.142f, -2f);
            g.Body.Cut(C(205, 40), 0.012f, 0.1f, 1.3f, -0.018f, 0.7f, 0.022f, 0.7f, 0.022f, 1.38f, -0.018f, 1.38f);
            for (int i = 0; i < 4; i++) g.Body.Rod(C(230, 250), V(0.05f, 0.84f + i * 0.13f, -0.004f), V(0.05f, 0.84f + i * 0.13f, -0.016f), 0.014f, 0.012f, 8);
            g.Body.CutPair(C(135, 40), 0.018f, 0.12f, 1.3f, 0.06f, 0.76f, 0.15f, 0.77f, 0.15f, 0.9f, 0.06f, 0.89f);
            Arm(g, 0, d.Coat, C(225, 40), f.Skin, V(-0.27f, 1.11f, 0.02f), V(-0.27f, 0.86f, -0.07f), 1.1f, 30f);
            Arm(g, 1, d.Coat, C(225, 40), f.Skin, V(0.28f, 1.13f, 0.04f), V(0.24f, 0.88f, -0.07f), 1.1f, -30f);
            // The bucket, sat in both views: hung from the hand on the left.
            Vector3 o = g.Shoulder[0];
            g.Arm[0].At(V(-0.29f, 0.5f, -0.11f) - o, Quaternion.identity);
            g.Arm[0].Loft(C(150, 220), 12, 2f, new R(-0.13f, 0.098f, 0.098f), new R(0.12f, 0.132f, 0.132f));
            g.Arm[0].Loft(C(210, 240), 12, 2f, new R(0.108f, 0.136f, 0.136f), new R(0.13f, 0.138f, 0.138f));
            g.Arm[0].Loft(C(30, 255), 12, 2f, new R(0.128f, 0.118f, 0.118f), new R(0.132f, 0.116f, 0.116f));
            for (int i = 0; i < 8; i++)
            {
                float a0 = i / 8f * Mathf.PI, a1 = (i + 1) / 8f * Mathf.PI;
                g.Arm[0].Rod(C(190, 250), V(Mathf.Cos(a0) * 0.135f, 0.12f + Mathf.Sin(a0) * 0.2f, 0f), V(Mathf.Cos(a1) * 0.135f, 0.12f + Mathf.Sin(a1) * 0.2f, 0f), 0.006f, 0.006f, 5);
            }
        }

        /// <summary>Dov Kessany, 19: ears, a cowlick, goggles pushed up, a knotted scarf and gloves two sizes too big.</summary>
        static void Dov(Figure g)
        {
            var f = new Face { Skin = C(205, 50), Hair = C(130, 60), Jaw = 0.93f, Nose = 0.95f, Cheek = 0.7f, Lips = 1f, Smile = 1f, BrowTilt = 6f, Long = 0.98f };
            var d = new Dress { Coat = C(104, 50), Trim = C(235, 40), Under = C(70, 40), Wide = 0.9f, Hem = 0.7f, Waist = 0.94f };
            g.Scale = 1.01f;
            Torso(g, f, d, 0.9f);
            Head(g, f, true, 1.55f);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.068f, 0.012f, -0.035f), (a, y) => 0.008f + 0.012f * Mathf.Abs(Mathf.Sin(a * 7f)) + 0.012f * Mathf.Clamp01((y - 0.07f) / 0.05f));
            for (int i = 0; i < 5; i++) { g.Head.At(-0.01f + i * 0.006f, 0.125f, -0.045f + i * 0.022f, -28f + i * 16f, i * 9f, 10f - i * 7f); g.Head.Rod(f.Hair, V(0f, -0.01f, 0f), V(0.004f, 0.05f, 0f), 0.017f, 0.002f, 5); }
            // Goggles.
            g.Head.At(0f, 0.062f, 0f, -8f);
            g.Head.Loft(C(60, 120), 14, 2f, new R(-0.009f, 0.09f, 0.104f), new R(0.009f, 0.088f, 0.102f));
            foreach (float s in new[] { -1f, 1f })
            {
                g.Head.At(0f, 0f, 0f);
                g.Head.Rod(C(70, 200), V(s * 0.03f, 0.067f, -0.088f), V(s * 0.031f, 0.071f, -0.118f), 0.026f, 0.025f, 10);
                g.Head.Rod(C(225, 255), V(s * 0.031f, 0.071f, -0.117f), V(s * 0.031f, 0.0713f, -0.121f), 0.0205f, 0.0195f, 10);
            }
            // The scarf, knotted at the side.
            Collar(g.Body, d.Trim, 1.385f, 1.48f, 0.115f, 0.076f, 0.05f, 0.01f, 0.03f);
            g.Body.At(0.04f, 1.385f, -0.122f, 0f, 0f, 12f);
            g.Body.Loft(d.Trim, 7, 2.2f, new R(-0.03f, 0.02f, 0.02f), new R(0f, 0.034f, 0.026f), new R(0.028f, 0.018f, 0.018f));
            g.Body.Cut(d.Trim, 0.012f, 0.2f, 0f, -0.01f, -0.01f, 0.014f, -0.01f, 0.06f, -0.14f, 0.004f, -0.125f);
            g.Body.Cut(d.Trim, 0.012f, 0.2f, 0f, -0.012f, -0.01f, 0.01f, -0.012f, -0.014f, -0.1f, -0.056f, -0.11f);
            // Work vest straps.
            g.Body.At(0f, 0f, -0.129f);
            g.Body.CutPair(C(160, 60), 0.014f, 0.1f, 1.3f, 0.075f, 0.78f, 0.15f, 0.8f, 0.158f, 1.3f, 0.1f, 1.36f, 0.075f, 1.2f);
            Arm(g, 0, d.Coat, C(165, 90), f.Skin, V(-0.25f, 1.12f, 0.01f), V(-0.17f, 1.0f, -0.22f), 0.86f, 50f, true);
            Arm(g, 1, d.Coat, C(165, 90), f.Skin, V(0.26f, 1.13f, 0.02f), V(0.27f, 0.88f, -0.08f), 0.86f, -20f, true);
        }

        /// <summary>Marguerite Thole, 52: a hat as wide as her shoulders, a blanket over them, a drover's staff.</summary>
        static void Thole(Figure g)
        {
            var f = new Face { Skin = C(136, 40), Hair = C(100, 50), Jaw = 1.14f, Chin = 0.4f, Nose = 0.95f, NoseWide = 1.3f, Cheek = 1.1f, Age = 0.5f, Wide = 1.08f, Lips = 0.95f, BrowTilt = 3f };
            var d = new Dress { Coat = C(110, 25), Trim = C(195, 25), Under = C(60, 40), Wide = 1.15f, Deep = 1.2f, Hem = 0.35f, Flare = 1.05f, Waist = 1.12f };
            g.Scale = 1.02f;
            Torso(g, f, d, 1.1f);
            Head(g, f);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.05f, -0.045f, -0.06f), (a, y) => 0.01f);
            // One thick plait over the shoulder.
            for (int i = 0; i < 7; i++)
            {
                g.Body.At(-0.105f - i * 0.004f, 1.43f - i * 0.05f, -0.062f - Mathf.Min(i, 2) * 0.034f, -12f, 0f, i % 2 == 0 ? 16f : -16f);
                g.Body.Loft(f.Hair, 7, 2f, new R(-0.03f, 0.014f, 0.014f), new R(0f, 0.03f - i * 0.0015f, 0.025f), new R(0.032f, 0.015f, 0.014f));
            }
            // The hat.
            g.Head.At(0f, 0.064f, 0.004f, -5f);
            Sheet(g.Head, C(182, 40), 29, 6, (c, r) =>
            {
                float a = c / 28f * Mathf.PI * 2f, k = r / 5f, w = 0.08f + 0.135f * k;
                return V(Mathf.Sin(a) * w * 1.08f, 0.066f + 0.012f * k - 0.03f * k * k * Mathf.Abs(Mathf.Cos(a)) + 0.022f * k * k * Mathf.Abs(Mathf.Sin(a)), -Mathf.Cos(a) * w * 0.98f);
            }, null, true);
            Sheet(g.Head, C(120, 40), 29, 3, (c, r) =>
            {
                float a = c / 28f * Mathf.PI * 2f, k = r / 2f, w = 0.08f + 0.135f * k;
                return V(Mathf.Sin(a) * w * 1.08f, 0.058f + 0.012f * k - 0.03f * k * k * Mathf.Abs(Mathf.Cos(a)) + 0.022f * k * k * Mathf.Abs(Mathf.Sin(a)), -Mathf.Cos(a) * w * 0.98f);
            }, null, true);
            g.Head.Loft(C(182, 40), 12, 2.2f, new R(0f, 0.09f, 0.1f), new R(0.07f, 0.082f, 0.09f), new R(0.105f, 0.062f, 0.068f, 0.004f), new R(0.095f, 0.03f, 0.04f));
            g.Head.Loft(C(60, 60), 12, 2.2f, new R(0.002f, 0.093f, 0.103f), new R(0.024f, 0.09f, 0.1f));
            // The blanket, striped, open at the front.
            for (int band = 0; band < 5; band++)
            {
                float y0 = 1.44f - band * 0.085f, y1 = y0 - 0.0855f, b0 = band, b1 = band + 1f;
                Color32 mat = band == 1 || band == 3 ? d.Trim : C(92, 25);
                float Rx(float b) => b < 0.5f ? 0.1f : 0.17f + 0.045f * Mathf.Pow(b, 0.7f) + 0.012f * b;
                Sheet(g.Body, mat, 27, 2, (c, r) =>
                {
                    float a = 0.22f + (Mathf.PI * 2f - 0.44f) * c / 26f, b = r == 0 ? b0 : b1;
                    float w = Rx(b) * (1f + 0.03f * Mathf.Sin(a * 9f) * b / 5f);
                    return V(Mathf.Sin(a) * w * 1.22f, r == 0 ? y0 : y1, 0.004f - Mathf.Cos(a) * w * 0.88f);
                }, null, true);
            }
            Arm(g, 0, d.Coat, C(150, 30), f.Skin, V(-0.31f, 1.1f, -0.03f), V(-0.31f, 1.06f, -0.28f), 1.1f, 40f);
            Arm(g, 1, d.Coat, C(150, 30), f.Skin, V(0.3f, 1.08f, -0.02f), V(0.13f, 1.0f, -0.24f), 1.1f, -40f);
            // The staff, with a loop at the top.
            Vector3 o = g.Shoulder[0];
            g.Arm[0].At(0f, 0f, 0f);
            g.Arm[0].Rod(C(150, 60), V(-0.33f, 0f, -0.33f) - o, V(-0.325f, 1.62f, -0.31f) - o, 0.016f, 0.013f, 7);
            for (int i = 0; i < 7; i++)
            {
                float a0 = -1.57f + i * 0.7f, a1 = a0 + 0.7f;
                Vector3 c = V(-0.325f, 1.69f, -0.31f) - o;
                g.Arm[0].Rod(C(150, 60), c + V(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 0.068f, c + V(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 0.068f, 0.012f, 0.012f, 6);
            }
        }

        /// <summary>Anselm Dray, 45: bald and broad, a welding mask tipped up over his head, a leather apron, a hammer.</summary>
        static void Dray(Figure g)
        {
            var f = new Face { Skin = C(164, 70), Hair = C(70, 40), Jaw = 1.16f, Chin = 0.4f, Nose = 1.1f, NoseWide = 1.35f, Cheek = 1f, Age = 0.8f, Wide = 1.05f, BrowTilt = 8f, BrowThick = 1.4f, Brow = 1.4f, Lips = 0.8f };
            var d = new Dress { Coat = C(120, 30), Trim = C(66, 130), Under = C(60, 40), Wide = 1.22f, Deep = 1.15f, Hem = 0.7f, Waist = 1.04f };
            g.Scale = 1.05f;
            Torso(g, f, d, 1.4f);
            Head(g, f);
            Beard(g, f, 0.008f, 0.006f, -0.04f);
            // The mask, hinged up.
            Lined(g.Head, C(104, 170), C(40, 20), 15, 7, (c, r) =>
            {
                float a = -1.35f + 2.7f * c / 14f, k = r / 6f;
                float w = 0.094f - 0.016f * k * k, y = 0.02f + 0.18f * k;
                return V(0f, 0.06f, -0.004f) + Quaternion.Euler(74f, 0f, 0f) * V(Mathf.Sin(a) * w, y - 0.01f, -Mathf.Cos(a) * w * 1.05f + 0.01f);
            }, 0.05f, V(0f, 0.05f, 0.06f));
            g.Head.At(V(0f, 0.06f, -0.004f) + Quaternion.Euler(74f, 0f, 0f) * V(0f, 0.05f, -0.09f), Quaternion.Euler(74f, 0f, 0f));
            g.Head.Cut(C(210, 255), 0.018f, 0.12f, 3f, -0.052f, -0.024f, 0.052f, -0.024f, 0.052f, 0.024f, -0.052f, 0.024f);
            foreach (float s in new[] { -1f, 1f }) { g.Head.At(0f, 0f, 0f); g.Head.Rod(C(160, 240), V(s * 0.07f, 0.045f, 0f), V(s * 0.1f, 0.05f, 0f), 0.02f, 0.018f, 9); }
            // Apron.
            g.Body.At(0f, 0f, -0.15f);
            g.Body.Cut(d.Trim, 0.018f, 0.06f, 1f, -0.16f, 0.5f, 0.16f, 0.5f, 0.165f, 1.02f, 0.12f, 1.32f, -0.12f, 1.32f, -0.165f, 1.02f);
            foreach (float s in new[] { -1f, 1f }) { g.Body.At(0f, 0f, 0f); g.Body.Rod(d.Trim, V(s * 0.11f, 1.31f, -0.155f), V(s * 0.12f, 1.44f, -0.03f), 0.016f, 0.016f, 6); }
            // Bare forearms, big hands, one on a hammer held head-down.
            Arm(g, 0, d.Coat, d.Coat, f.Skin, V(-0.32f, 1.08f, 0.02f), V(-0.27f, 0.85f, -0.16f), 1.3f, 30f, false);
            Arm(g, 1, d.Coat, d.Coat, f.Skin, V(0.32f, 1.08f, 0.02f), V(0.3f, 0.84f, -0.12f), 1.3f, -30f, false);
            Vector3 o = g.Shoulder[0];
            g.Arm[0].At(0f, 0f, 0f);
            g.Arm[0].Rod(C(130, 60), V(-0.265f, 0.92f, -0.2f) - o, V(-0.25f, 0.5f, -0.25f) - o, 0.016f, 0.019f, 7);
            g.Arm[0].Rod(C(150, 240), V(-0.36f, 0.48f, -0.252f) - o, V(-0.15f, 0.47f, -0.252f) - o, 0.048f, 0.048f, 8);
        }

        /// <summary>Pilar Vantongeren, 27: hair swept up like a wing, a flying scarf, a rigger's harness, chin raised.</summary>
        static void Vantongeren(Figure g)
        {
            var f = new Face { Skin = C(168, 90), Hair = C(222, 150), Jaw = 0.98f, Chin = 0.5f, Nose = 1f, NoseWide = 0.9f, Cheek = 1.35f, Lips = 1.35f, Smile = 0.9f, BrowTilt = 9f, BrowThick = 0.9f };
            var d = new Dress { Coat = C(72, 160), Trim = C(238, 60), Under = C(60, 140), Wide = 0.92f, Hem = 0.84f, Waist = 0.9f };
            g.Scale = 1.03f;
            Torso(g, f, d, 0.88f);
            Head(g, f);
            Hair(g.Head, f, C(120, 60), a => Line(a, 0.075f, 0.0f, -0.045f), (a, y) => 0.004f);
            // The sweep: from the brow up and back over one side.
            Sheet(g.Head, f.Hair, 9, 12, (c, r) =>
            {
                float u = c / 8f * 2f - 1f, k = r / 11f;
                float y = 0.07f + 0.115f * Mathf.Sin(Mathf.Min(1f, k * 1.25f) * 1.75f) , z = -0.092f + 0.215f * k - 0.035f * Mathf.Sin(k * 3.1f), w = 0.056f * (1f - 0.35f * k);
                return V(0.014f + 0.05f * k * k + u * w, y - 0.034f * u * u - 0.02f * k, z);
            }, null, true, 0f);
            Sheet(g.Head, C(150, 100), 9, 12, (c, r) =>
            {
                float u = c / 8f * 2f - 1f, k = r / 11f;
                float y = 0.055f + 0.09f * Mathf.Sin(Mathf.Min(1f, k * 1.25f) * 1.75f), z = -0.086f + 0.2f * k - 0.03f * Mathf.Sin(k * 3.1f), w = 0.064f * (1f - 0.3f * k);
                return V(0.012f + 0.045f * k * k + u * w, y - 0.03f * u * u - 0.02f * k, z);
            }, null, true, 0f);
            g.Head.At(0.078f, -0.044f, 0.008f);
            g.Head.Rod(C(255, 255), V(0f, 0f, 0f), V(0f, -0.022f, 0f), 0.005f, 0.008f, 6);
            // Fleece collar, thrown open; the scarf out behind on one side.
            Collar(g.Body, C(205, 20), 1.385f, 1.475f, 0.11f, 0.165f, 0.55f, 0.05f, 0.05f);
            Collar(g.Body, C(170, 20), 1.375f, 1.45f, 0.13f, 0.178f, 0.6f, 0.05f, 0.05f);
            for (int side = 0; side < 2; side++)
                Sheet(g.Body, d.Trim, 9, 3, (c, r) =>
                {
                    float k = c / 8f, w = 0.04f + 0.018f * k;
                    return V(0.07f + 0.4f * k, 1.4f - 0.09f * k + 0.035f * Mathf.Sin(k * 6f) + (r - 1) * w, 0.12f + 0.12f * k + (side == 0 ? -0.004f : 0.004f) + 0.03f * Mathf.Sin(k * 5f + 1f));
                }, null, true, side == 0 ? 0.6f : -0.6f);
            // Harness: straps to a ring, clips on the hips.
            g.Body.At(0f, 0f, -0.125f);
            g.Body.CutPair(C(170, 120), 0.016f, 0.1f, 1.3f, 0.012f, 1.1f, 0.036f, 1.09f, 0.13f, 1.35f, 0.1f, 1.38f);
            g.Body.CutPair(C(170, 120), 0.016f, 0.1f, 1.3f, 0.012f, 1.1f, 0.036f, 1.12f, 0.15f, 0.96f, 0.14f, 0.92f);
            g.Body.At(0f, 0f, 0f);
            g.Body.Rod(C(240, 255), V(0f, 1.1f, -0.15f), V(0f, 1.1f, -0.158f), 0.03f, 0.03f, 12);
            g.Body.Rod(C(40, 100), V(0f, 1.1f, -0.157f), V(0f, 1.1f, -0.161f), 0.017f, 0.017f, 10);
            // One fist on her hip.
            Arm(g, 0, d.Coat, C(170, 120), f.Skin, V(-0.34f, 1.12f, 0.05f), V(-0.18f, 0.96f, -0.1f), 0.88f, 60f);
            Arm(g, 1, d.Coat, C(170, 120), f.Skin, V(0.25f, 1.11f, 0.03f), V(0.23f, 0.88f, -0.05f), 0.88f, -30f);
        }

        /// <summary>Dr. Ifan Mostyn, 49: narrow, round spectacles, a long pale coat, hair parted to the millimetre, a slate.</summary>
        static void Mostyn(Figure g)
        {
            var f = new Face { Skin = C(188, 50), Hair = C(90, 170), Jaw = 0.88f, Chin = 0.2f, Nose = 1.15f, NoseWide = 0.8f, Hook = 0.5f, Cheek = 1.1f, Age = 0.45f, Wide = 0.93f, Long = 1.12f, Lips = 0.7f, BrowTilt = 4f, BrowThick = 0.8f };
            var d = new Dress { Coat = C(216, 60), Trim = C(180, 60), Under = C(60, 60), Wide = 0.88f, Hem = 0.32f, Flare = 0.98f, Slope = 0.012f, Waist = 0.95f };
            g.Scale = 1.06f;
            Torso(g, f, d, 0.85f);
            Head(g, f);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.07f, 0.012f, -0.04f), (a, y) => 0.009f + 0.014f * Mathf.Clamp01((Mathf.Sin(a) + 0.35f) * 1.2f) * Mathf.Clamp01((y - 0.03f) / 0.05f));
            Glasses(g.Head, f, C(250, 255), 0.021f, -0.002f);
            // Shirt and tie in the opening; long lapels.
            g.Body.At(0f, 0f, -0.121f, -3f);
            g.Body.Cut(C(70, 60), 0.012f, 0.1f, 1.3f, -0.044f, 1.36f, 0f, 1.08f, 0.044f, 1.36f, 0.03f, 1.44f, -0.03f, 1.44f);
            g.Body.Cut(C(235, 90), 0.02f, 0.2f, 0f, -0.012f, 1.38f, 0f, 1.12f, 0.012f, 1.38f, 0.008f, 1.43f, -0.008f, 1.43f);
            Lapels(g.Body, C(180, 60), 1.05f, 1.02f, -0.124f);
            Collar(g.Body, C(150, 60), 1.42f, 1.475f, 0.07f, 0.076f, 0.35f);
            g.Body.At(0f, 0f, -0.133f);
            g.Body.Cut(C(170, 60), 0.01f, 0.1f, 1.3f, 0.07f, 1.16f, 0.13f, 1.17f, 0.13f, 1.24f, 0.07f, 1.23f);
            for (int i = 0; i < 2; i++) g.Body.Rod(C(120, 240), V(0.09f + i * 0.02f, 1.2f, -0.004f), V(0.09f + i * 0.02f, 1.265f, -0.004f), 0.005f, 0.005f, 5);
            Arm(g, 0, d.Coat, C(180, 60), f.Skin, V(-0.24f, 1.12f, 0f), V(-0.09f, 1.1f, -0.23f), 0.86f, 50f);
            Arm(g, 1, d.Coat, C(180, 60), f.Skin, V(0.24f, 1.12f, 0f), V(0.12f, 1.14f, -0.2f), 0.86f, -50f);
            // The slate, held to his chest.
            Vector3 o = g.Shoulder[0];
            g.Arm[0].At(V(-0.03f, 1.16f, -0.215f) - o, Quaternion.Euler(-10f, 6f, 9f));
            g.Arm[0].Cut(C(80, 220), 0.02f, 0.06f, 0f, -0.095f, -0.13f, 0.095f, -0.13f, 0.095f, 0.13f, -0.095f, 0.13f);
        }

        /// <summary>Teodora Lisk, 63: hair wound up in a tall coil with a pen through it, a cape, a card drawer in both hands.</summary>
        static void Lisk(Figure g)
        {
            var f = new Face { Skin = C(134, 50), Hair = C(196, 80), Jaw = 0.9f, Nose = 1.15f, NoseWide = 1.05f, Hook = 0.8f, Cheek = 1.3f, Age = 0.8f, Wide = 0.96f, Long = 1.06f, Lips = 0.8f, BrowTilt = 6f, BrowThick = 0.7f };
            var d = new Dress { Coat = C(150, 50), Trim = C(84, 90), Under = C(50, 60), Wide = 0.9f, Hem = 0.03f, Flare = 1.05f, Waist = 0.92f };
            g.Scale = 0.98f;
            Torso(g, f, d, 0.88f);
            Head(g, f);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.07f, -0.005f, -0.05f), (a, y) => 0.012f);
            for (int i = 0; i < 5; i++)
            {
                float w = 0.062f - i * 0.0085f;
                g.Head.At(0.003f * (i % 2 == 0 ? 1f : -1f), 0.13f + i * 0.0275f, 0.026f + i * 0.004f, 8f, 0f, i % 2 == 0 ? 7f : -7f);
                g.Head.Loft(f.Hair, 12, 2f, new R(-0.016f, w * 0.86f, w * 0.86f), new R(0f, w, w), new R(0.016f, w * 0.86f, w * 0.86f));
            }
            g.Head.At(0f, 0f, 0f);
            g.Head.Rod(C(60, 220), V(-0.095f, 0.165f, 0.01f), V(0.1f, 0.21f, 0.05f), 0.005f, 0.004f, 6);
            // A short cape with a high neck and a brooch.
            Sheet(g.Body, d.Trim, 27, 5, (c, r) =>
            {
                float a = 0.12f + (Mathf.PI * 2f - 0.24f) * c / 26f, k = r / 4f, w = 0.072f + 0.19f * Mathf.Sqrt(k);
                return V(Mathf.Sin(a) * w, 1.465f - 0.03f * k - 0.23f * k * k, 0.006f - Mathf.Cos(a) * w * 0.76f);
            }, null, true);
            Collar(g.Body, d.Trim, 1.45f, 1.53f, 0.072f, 0.066f, 0.25f, 0.01f);
            g.Body.At(0f, 0f, 0f);
            g.Body.Rod(C(245, 255), V(0f, 1.44f, -0.082f), V(0f, 1.438f, -0.094f), 0.02f, 0.015f, 8);
            Arm(g, 0, d.Coat, C(220, 50), f.Skin, V(-0.24f, 1.1f, -0.01f), V(-0.13f, 1.04f, -0.24f), 0.9f, 50f);
            Arm(g, 1, d.Coat, C(220, 50), f.Skin, V(0.24f, 1.1f, -0.01f), V(0.13f, 1.04f, -0.24f), 0.9f, -50f);
            // The drawer, full of cards.
            Vector3 o = g.Shoulder[0];
            Vector3 b = V(0f, 1.05f, -0.29f) - o;
            g.Arm[0].At(b, Quaternion.Euler(8f, 0f, 0f));
            g.Arm[0].Loft(C(110, 90), 4, 8f, new R(-0.05f, 0.125f, 0.15f), new R(0.035f, 0.125f, 0.15f));
            for (int i = 0; i < 7; i++)
            {
                g.Arm[0].At(b + V(0f, 0.04f, -0.12f + i * 0.036f), Quaternion.Euler(-10f + i * 2f, 0f, 0f));
                g.Arm[0].Cut(C(i % 3 == 1 ? 235 : 200, 20), 0.006f, 0.05f, 0f, -0.1f, -0.03f, 0.1f, -0.03f, 0.1f, 0.045f + (i % 2) * 0.008f, -0.1f, 0.045f + (i % 2) * 0.008f);
            }
            g.Arm[0].At(b, Quaternion.identity);
            g.Arm[0].Rod(C(230, 255), V(0f, -0.01f, -0.155f), V(0f, -0.01f, -0.18f), 0.014f, 0.018f, 8);
        }

        /// <summary>Jory and Bram Escott, 31: mirror images, hair thrown out to opposite sides, one half each of the same ring.</summary>
        static void Twin(Figure g, float s)
        {
            var f = new Face { Skin = C(158, 60), Hair = C(66, 150), Jaw = 1.02f, Chin = 0.3f, Nose = 1.05f, Cheek = 1f, Age = 0.1f, Lips = 1f, Smile = 0.4f, BrowTilt = 3f, BrowThick = 1.1f, Bent = 0.002f * s };
            var d = new Dress { Coat = s < 0f ? C(186, 60) : C(96, 60), Trim = s < 0f ? C(80, 80) : C(214, 80), Under = C(64, 60), Wide = 1f, Hem = 0.76f, Waist = 0.95f };
            g.Scale = 1.0f;
            Torso(g, f, d);
            Head(g, f);
            Hair(g.Head, f, C(96, 40), a => Line(a, 0.072f, 0.0f, -0.045f), (a, y) => 0.004f);
            // Long on one side only, thrown out as if the ring were still turning; clipped close on the other.
            for (int layer = 0; layer < 2; layer++)
            {
                float big = layer == 0 ? 1f : 0.86f;
                Sheet(g.Head, layer == 0 ? f.Hair : C(100, 150), 13, 10, (c, r) =>
                {
                    float u = c / 12f, k = r / 9f;
                    float a = (0.62f + 2.0f * u) * s, w = 0.03f + 0.075f * Mathf.Min(1f, k * 2.4f) + 0.05f * k * k * k + 0.007f * Mathf.Sin(u * 22f);
                    return V(-0.014f * s + Mathf.Sin(a) * w * (0.95f + 0.05f * k), 0.134f * big - 0.02f * k - 0.17f * big * k * k * (0.72f + 0.28f * u) + 0.018f * Mathf.Sin(k * 3.1f), -0.01f - Mathf.Cos(a) * w * 1.12f);
                }, null, true, 0f);
            }
            // The spin crew's collar: a ring in segments.
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                g.Body.At(Mathf.Sin(a) * 0.125f, 1.445f + 0.02f * (1f - Mathf.Cos(a)) * 0.5f, 0.008f - Mathf.Cos(a) * 0.115f, 0f, -a * 180f / Mathf.PI, 0f);
                g.Body.Cut(i % 3 == 0 ? C(245, 220) : d.Trim, 0.026f, 0.15f, 2f, -0.031f, -0.022f, 0.031f, -0.022f, 0.027f, 0.03f, -0.027f, 0.03f);
            }
            // A half-disc badge that would be whole with the other's beside it, and a slash across the chest.
            g.Body.Mirror(s).At(0f, 0f, -0.128f);
            g.Body.Cut(d.Trim, 0.014f, 0.08f, 1.3f, -0.15f, 1.02f, -0.12f, 0.98f, 0.17f, 1.3f, 0.13f, 1.34f);
            g.Body.Cut(C(245, 220), 0.022f, 0.15f, 1.3f, 0.0f, 1.15f, 0.035f, 1.16f, 0.06f, 1.19f, 0.06f, 1.23f, 0.035f, 1.26f, 0.0f, 1.27f);
            g.Body.Mirror(1f);
            int near = s < 0f ? 1 : 0, far = 1 - near;
            float nx = near == 0 ? -1f : 1f;
            // The near arm is out, a hand on the other's shoulder if he's there; the far thumb is in the belt.
            Arm(g, near, d.Coat, d.Trim, f.Skin, V(nx * 0.27f, 1.12f, 0.02f), V(nx * 0.26f, 0.88f, -0.06f), 0.98f, -nx * 30f);
            Arm(g, far, d.Coat, d.Trim, f.Skin, V(-nx * 0.31f, 1.12f, 0.03f), V(-nx * 0.16f, 0.98f, -0.13f), 0.98f, nx * 40f);
        }

        /// <summary>Sharie B. Antoine-Desseray, 29: a long plain coat with a sash, her hair pinned up high, and a rolled seating plan in one hand.</summary>
        static void Sharie(Figure g)
        {
            var f = new Face { Skin = C(112, 80), Hair = C(48, 90), Jaw = 0.9f, Chin = 0.2f, Nose = 0.9f, NoseWide = 1.15f, Cheek = 1.25f, Lips = 1.35f, Smile = 0.35f, BrowTilt = 4f, BrowThick = 0.8f, Long = 1.03f };
            var d = new Dress { Coat = C(214, 90), Trim = C(104, 120), Under = C(70, 60), Wide = 0.88f, Hem = 0.18f, Flare = 1.16f, Waist = 0.86f };
            g.Scale = 1.0f;
            Torso(g, f, d, 0.88f);
            Head(g, f);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.074f, 0.0f, -0.05f), (a, y) => 0.012f);
            // Three rolls stacked, each a little further back, and one long pin.
            for (int i = 0; i < 3; i++)
            {
                float w = 0.07f - i * 0.012f;
                g.Head.At(0f, 0.132f + i * 0.036f, 0.02f + i * 0.014f, 14f);
                g.Head.Loft(f.Hair, 14, 2f, new R(-0.021f, w * 0.84f, w * 0.84f), new R(0f, w, w), new R(0.021f, w * 0.84f, w * 0.84f));
            }
            g.Head.At(0f, 0f, 0f);
            g.Head.Rod(C(240, 250), V(-0.1f, 0.15f, 0.03f), V(0.105f, 0.2f, 0.045f), 0.005f, 0.004f, 6);
            Collar(g.Body, C(236, 90), 1.42f, 1.5f, 0.08f, 0.1f, 0.35f, 0.02f, 0.01f);
            // The sash, shoulder to hip.
            g.Body.At(0f, 0f, -0.13f);
            g.Body.Cut(d.Trim, 0.016f, 0.1f, 1.2f, -0.13f, 1.34f, -0.08f, 1.38f, 0.14f, 1.02f, 0.1f, 0.98f);
            Arm(g, 0, d.Coat, d.Trim, f.Skin, V(-0.25f, 1.11f, 0.02f), V(-0.17f, 0.96f, -0.17f), 0.9f, 35f);
            Arm(g, 1, d.Coat, d.Trim, f.Skin, V(0.26f, 1.11f, 0.02f), V(0.24f, 0.87f, -0.06f), 0.9f, -20f);
            // The seating plan, rolled up tight.
            g.Arm[0].At(V(-0.15f, 0.97f, -0.21f) - g.Shoulder[0], Quaternion.identity);
            g.Arm[0].Rod(C(236, 60), V(-0.13f, -0.03f, 0f), V(0.13f, 0.05f, 0f), 0.02f, 0.02f, 10);
        }

        /// <summary>Halloran Vey, 57: a door of a man, hair cut flat, a storekeeper's half-coat, a ring of keys on his chest.</summary>
        static void Vey(Figure g)
        {
            var f = new Face { Skin = C(98, 70), Hair = C(170, 30), Jaw = 1.26f, Chin = 0.8f, Nose = 0.95f, NoseWide = 1.5f, Cheek = 1f, Age = 0.6f, Wide = 1.08f, Brow = 1.6f, Lips = 1f, BrowTilt = 9f, BrowThick = 1.3f };
            var d = new Dress { Coat = C(130, 40), Trim = C(74, 100), Under = C(60, 40), Wide = 1.42f, Deep = 1.35f, Hem = 0.4f, Flare = 0.92f, Waist = 1.12f };
            g.Scale = 1.1f;
            g.HeadScale = 1.14f;
            Torso(g, f, d, 1.6f);
            Head(g, f);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.066f, -0.02f, -0.04f), (a, y) => 0.007f + 0.012f * Mathf.Clamp01((y - 0.05f) / 0.03f) * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(a))));
            // A moustache like a shelf, in the same grey.
            float mz = Skin(f, 0f, -0.07f).z;
            g.Head.At(0f, -0.066f, mz + 0.004f);
            g.Head.CutPair(f.Hair, 0.02f, 0.22f, 5f, 0f, 0.009f, 0.02f, 0.011f, 0.046f, -0.01f, 0.052f, -0.034f, 0.036f, -0.032f, 0.022f, -0.012f, 0f, -0.009f);
            // Square shoulders on the coat, a yoke across them, straight front.
            foreach (float s in new[] { -1f, 1f })
            {
                g.Body.At(s * 0.2f, 1.375f, 0.004f, 0f, 0f, s * -4f);
                g.Body.Loft(d.Trim, 8, 4f, new R(-0.05f, 0.11f, 0.125f), new R(0.02f, 0.112f, 0.12f), new R(0.05f, 0.09f, 0.095f));
            }
            Collar(g.Body, d.Trim, 1.41f, 1.5f, 0.125f, 0.11f, 0.4f, 0.01f);
            g.Body.At(0f, 0f, -0.176f);
            g.Body.Cut(C(160, 40), 0.014f, 0.06f, 0.8f, -0.06f, 0.42f, 0.06f, 0.42f, 0.07f, 1.35f, -0.07f, 1.35f);
            for (int i = 0; i < 4; i++) foreach (float s in new[] { -1f, 1f })
                g.Body.Rod(C(225, 255), V(s * 0.05f, 0.72f + i * 0.17f, -0.01f), V(s * 0.05f, 0.72f + i * 0.17f, -0.026f), 0.014f, 0.011f, 8);
            // Keys: a hoop on a strap, seven of them fanned.
            Vector3 k0 = V(-0.15f, 1.1f, -0.2f);
            g.Body.At(0f, 0f, 0f);
            g.Body.Rod(d.Trim, V(-0.15f, 1.36f, -0.14f), k0 + V(0f, 0.05f, 0f), 0.014f, 0.014f, 6);
            for (int i = 0; i < 12; i++)
            {
                float a0 = i / 12f * 6.2832f, a1 = (i + 1) / 12f * 6.2832f;
                g.Body.Rod(C(240, 255), k0 + V(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 0.05f, k0 + V(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 0.05f, 0.0055f, 0.0055f, 5);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = -1.57f + (i - 3) * 0.2f;
                Vector3 q = V(Mathf.Cos(a), Mathf.Sin(a), 0f), e = k0 + q * (0.13f + (i % 3) * 0.018f);
                g.Body.Rod(C(200, 255), k0 + q * 0.05f + V(0f, 0f, -0.004f * (i % 2)), e, 0.006f, 0.006f, 5);
                g.Body.Rod(C(200, 255), e, e + V(q.y, -q.x, 0f) * 0.02f, 0.007f, 0.007f, 4);
            }
            // Arms folded high would hide the keys: they hang like the rest of him, straight down.
            Arm(g, 0, d.Coat, d.Trim, f.Skin, V(-0.35f, 1.08f, 0.02f), V(-0.34f, 0.8f, -0.08f), 1.45f, 10f);
            Arm(g, 1, d.Coat, d.Trim, f.Skin, V(0.35f, 1.08f, 0.02f), V(0.34f, 0.8f, -0.08f), 1.45f, -10f);
        }

        /// <summary>Sunniva Roake, 40: her mother's face under a Watch hood, a short cloak off one shoulder, a sealed file.</summary>
        static void Sunniva(Figure g)
        {
            var f = new Face { Skin = C(190, 50), Hair = C(84, 90), Jaw = 1.02f, Chin = 0.8f, Nose = 1.05f, NoseWide = 1.1f, Cheek = 1.35f, Age = 0.25f, Lips = 0.8f, BrowTilt = 6f, Brow = 1.2f };
            var d = new Dress { Coat = C(58, 150), Trim = C(150, 200), Under = C(40, 100), Wide = 0.95f, Hem = 0.28f, Waist = 0.93f, Flare = 0.95f };
            g.Scale = 1.0f;
            Torso(g, f, d, 0.9f);
            Head(g, f, false);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.062f, -0.01f, -0.06f), (a, y) => 0.008f);
            // The hood: pointed at the back, coming forward over the brow.
            Color32 hood = C(104, 130);
            Lined(g.Head, hood, C(58, 20), 25, 11, (c, r) =>
            {
                float a = -2.62f + 5.24f * c / 24f, k = r / 10f;            // round the face, from the front edge to the back
                float rim = 0.108f - 0.014f * k * k, up = a;
                Vector3 e = V(Mathf.Sin(up) * rim * 0.95f, 0.028f + Mathf.Cos(up) * rim * 1.12f, 0f);
                float point = Mathf.Max(0f, Mathf.Cos(up));
                float fade = Mathf.Sqrt(Mathf.Max(0f, 1f - k * k));
                return V(e.x * fade, 0.02f + (e.y - 0.02f) * fade + 0.012f * point * (1f - k), -0.098f - 0.018f * point * (1f - k) + 0.215f * k);
            }, 0.02f, V(0f, 0.02f, 0.02f));
            // Cowl round the neck, and the cloak from it over the shoulder on the right of the picture.
            Collar(g.Body, hood, 1.38f, 1.5f, 0.165f, 0.1f, 0.3f, 0.02f, 0.04f);
            Sheet(g.Body, hood, 15, 8, (c, r) =>
            {
                float a = 0.55f + 2.75f * c / 14f, k = r / 7f, w = 0.13f + 0.165f * Mathf.Pow(k, 0.45f);
                return V(Mathf.Sin(a) * w * 1.05f, 1.45f - 0.02f * k - 0.62f * k * k - 0.05f * k, 0.004f - Mathf.Cos(a) * w * (0.75f + 0.03f * Mathf.Sin(a * 9f) * k));
            }, null, true);
            g.Body.At(0f, 0f, 0f);
            g.Body.Rod(C(240, 255), V(0.075f, 1.405f, -0.135f), V(0.077f, 1.404f, -0.15f), 0.022f, 0.017f, 6);
            g.Body.At(0f, 0f, -0.128f);
            g.Body.Cut(d.Trim, 0.014f, 0.08f, 1.3f, -0.155f, 0.93f, 0.155f, 0.93f, 0.155f, 0.965f, -0.155f, 0.965f);
            Arm(g, 0, d.Coat, d.Trim, f.Skin, V(-0.25f, 1.12f, 0f), V(-0.09f, 1.09f, -0.22f), 0.92f, 50f);
            Arm(g, 1, d.Coat, d.Trim, f.Skin, V(0.25f, 1.1f, 0.02f), V(0.24f, 0.86f, -0.05f), 0.92f, -20f);
            File(g.Arm[0], V(-0.04f, 1.14f, -0.23f) - g.Shoulder[0], Quaternion.Euler(-12f, 4f, -8f));
        }

        /// <summary>The file: a grey folder tied across, with a seal where the ties meet.</summary>
        public static void File(M m, Vector3 at, Quaternion q)
        {
            m.At(at, q);
            m.Cut(C(200, 30), 0.022f, 0.04f, 0f, -0.105f, -0.14f, 0.105f, -0.14f, 0.105f, 0.14f, 0.03f, 0.14f, 0.02f, 0.158f, -0.06f, 0.158f, -0.07f, 0.14f, -0.105f, 0.14f);
            m.Cut(C(70, 60), 0.026f, 0.02f, 0f, -0.107f, -0.007f, 0.107f, -0.007f, 0.107f, 0.007f, -0.107f, 0.007f);
            m.Cut(C(70, 60), 0.026f, 0.02f, 0f, -0.007f, -0.142f, 0.007f, -0.142f, 0.007f, 0.142f, -0.007f, 0.142f);
            m.Rod(C(255, 200), V(0f, 0f, -0.024f), V(0f, 0f, -0.034f), 0.03f, 0.024f, 10);
        }

        /// <summary>Corin Abara, 44: close-cropped, a trimmed beard, a formal tunic, the chain of an office he hasn't been sworn into.</summary>
        static void Abara(Figure g)
        {
            var f = new Face { Skin = C(86, 100), Hair = C(26, 40), Jaw = 1.06f, Chin = 0.5f, Nose = 1f, NoseWide = 1.35f, Cheek = 1.15f, Age = 0.3f, Lips = 1.2f, BrowTilt = 4f, BrowThick = 1.1f, Long = 1.04f };
            var d = new Dress { Coat = C(168, 90), Trim = C(240, 200), Under = C(70, 90), Wide = 1.05f, Hem = 0.5f, Waist = 0.95f, Flare = 0.98f };
            g.Scale = 1.05f;
            Torso(g, f, d, 1.05f);
            Head(g, f);
            Hair(g.Head, f, f.Hair, a => Line(a, 0.07f, 0.0f, -0.045f), (a, y) => 0.0055f, false);
            Beard(g, f, 0.007f, 0.008f, -0.05f);
            Collar(g.Body, C(110, 90), 1.42f, 1.52f, 0.088f, 0.08f, 0.22f, 0.012f);
            // A tunic closed to one side with a pale edge, epaulettes and the chain.
            g.Body.At(0f, 0f, -0.131f, -1.5f);
            g.Body.Cut(C(110, 90), 0.014f, 0.05f, 1.2f, -0.105f, 0.55f, 0.075f, 0.55f, 0.095f, 1.24f, 0.05f, 1.42f, -0.05f, 1.42f, -0.115f, 1.24f);
            g.Body.Cut(d.Trim, 0.019f, 0.1f, 1.2f, 0.06f, 0.55f, 0.078f, 0.55f, 0.1f, 1.24f, 0.054f, 1.42f, 0.036f, 1.42f, 0.08f, 1.24f);
            foreach (float s in new[] { -1f, 1f })
            {
                g.Body.At(s * 0.165f, 1.418f, 0.004f, 0f, 0f, -s * 13f);
                g.Body.Loft(d.Trim, 6, 4f, new R(-0.012f, 0.062f, 0.05f), new R(0.006f, 0.058f, 0.046f));
            }
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f * 2f - 1f, y = 1.2f + 0.2f * t * t;
                g.Body.At(t * 0.128f, y, -0.187f + 0.055f * t * t, 0f, 0f, i % 2 == 0 ? 0f : 45f);
                g.Body.Cut(C(250, 255), 0.012f, 0.3f, 0f, -0.0135f, -0.0135f, 0.0135f, -0.0135f, 0.0135f, 0.0135f, -0.0135f, 0.0135f);
            }
            g.Body.At(0f, 0f, 0f);
            g.Body.Rod(C(250, 255), V(0f, 1.165f, -0.15f), V(0f, 1.165f, -0.2f), 0.036f, 0.03f, 12);
            g.Body.Rod(C(90, 200), V(0f, 1.165f, -0.199f), V(0f, 1.165f, -0.205f), 0.018f, 0.014f, 12);
            Arm(g, 0, d.Coat, d.Trim, f.Skin, V(-0.27f, 1.12f, 0.02f), V(-0.26f, 0.87f, -0.07f), 1f, 20f);
            Arm(g, 1, d.Coat, d.Trim, f.Skin, V(0.28f, 1.12f, 0f), V(0.17f, 1.03f, -0.2f), 1f, -40f);
            // The order, rolled.
            Vector3 o = g.Shoulder[1];
            g.Arm[1].At(0f, 0f, 0f);
            g.Arm[1].Rod(C(225, 20), V(0.03f, 1.12f, -0.27f) - o, V(0.26f, 0.98f, -0.25f) - o, 0.026f, 0.026f, 10);
        }
    }
}
