using System;
using System.Collections.Generic;
using UnityEngine;
using M = ScrapFighter.MetalBuilder;
using R = ScrapFighter.Ring;

namespace ScrapFighter
{
    /// <summary>What a piece of a set does while a scene plays.</summary>
    public enum PieceKind { Still, Lamp, Crowd, Star, Door, Flame, Glare }

    public sealed class SetPiece
    {
        public M Shape = new M();
        public Vector3 At;
        public PieceKind Kind;
        public float Phase;
    }

    /// <summary>
    /// The places of the story (RSB-T49), built in code like everything else: the Well with its lamps and drained walls, the
    /// stool in your corner, Arc Nine's workshop, the Council gallery, the hull window and the lander's hatch. People stand
    /// round the origin and are looked at from -Z.
    /// </summary>
    public static partial class Sets
    {
        static readonly Dictionary<Place, List<SetPiece>> made = new Dictionary<Place, List<SetPiece>>();

        public static List<SetPiece> Of(Place p)
        {
            if (made.TryGetValue(p, out List<SetPiece> s)) return s;
            s = new List<SetPiece>();
            switch (p)
            {
                case Place.Well: Well(s); break;
                case Place.Corner: Corner(s); break;
                case Place.Shop: Shop(s); break;
                case Place.Gallery: Gallery(s); break;
                case Place.Window: Window(s); break;
                case Place.Hatch: Hatch(s); break;
            }
            made[p] = s;
            return s;
        }

        /// <summary>Where a robot stands in the place, if there's room for one.</summary>
        public static bool Robot(Place p, bool ours, out Vector3 at, out float yaw)
        {
            at = default;
            yaw = 0f;
            if (p == Place.Well) { at = ours ? new Vector3(-1.45f, 0.58f, 4.7f) : new Vector3(1.35f, 0.58f, 4.3f); yaw = ours ? -14f : 14f; return true; }
            if (p == Place.Shop && ours) { at = new Vector3(1.55f, 0.3f, 2.5f); yaw = 16f; return true; }
            return false;
        }

        static Color32 C(int light, int polish = 30) => new Color32((byte)light, 0, (byte)polish, 255);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static SetPiece Add(List<SetPiece> s, PieceKind kind = PieceKind.Still, float phase = 0f, Vector3 at = default)
        {
            var p = new SetPiece { Kind = kind, Phase = phase, At = at };
            s.Add(p);
            return p;
        }

        // ---------------------------------------------------------------- solids

        static void Face(M m, Color32 mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            // Wound to face the way it's lit from; a corner given twice makes a triangle.
            Vector3 turn = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
            if (Vector3.Dot(turn, n) < 0f) (b, d) = (d, b);
            int i = m.Verts.Count;
            foreach (Vector3 v in new[] { a, b, c, a, c, d }) { m.Verts.Add(v); m.Normals.Add(n); m.Smooth.Add(n); m.Colors.Add(mat); }
            for (int k = 0; k < 6; k++) m.Tris.Add(i + k);
        }

        static void Box(M m, Color32 mat, Vector3 at, Vector3 size, Quaternion q)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => at + q * new Vector3(x * h.x, y * h.y, z * h.z);
            int first = m.Verts.Count;
            Face(m, mat, P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), q * V(0, 0, -1));
            Face(m, mat, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), q * V(0, 0, 1));
            Face(m, mat, P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), q * V(-1, 0, 0));
            Face(m, mat, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), q * V(1, 0, 0));
            Face(m, mat, P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), q * V(0, 1, 0));
            Face(m, mat, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), q * V(0, -1, 0));
            for (int i = first; i < m.Verts.Count; i++) m.Smooth[i] = (m.Verts[i] - at).normalized;
        }

        static void Box(M m, Color32 mat, float x, float y, float z, float w, float h, float d) => Box(m, mat, V(x, y, z), V(w, h, d), Quaternion.identity);

        /// <summary>A flat ring on the floor, or part of one.</summary>
        static void Disc(M m, Color32 a, Color32 b, float r0, float r1, int n, float y, Vector3 c, float from = 0f, float to = 6.2832f)
        {
            for (int i = 0; i < n; i++)
            {
                float t0 = from + (to - from) * i / n, t1 = from + (to - from) * (i + 1) / n;
                Vector3 d0 = V(Mathf.Cos(t0), 0f, Mathf.Sin(t0)), d1 = V(Mathf.Cos(t1), 0f, Mathf.Sin(t1));
                Vector3 o = c + V(0f, y, 0f);
                Face(m, i % 2 == 0 ? a : b, o + d0 * r0, o + d1 * r0, o + d1 * r1, o + d0 * r1, Vector3.up);
            }
        }

        /// <summary>The inside of a round wall, one panel at a time.</summary>
        static void Drum(M m, Vector3 c, float r, float y0, float y1, int n, float from, float to, Func<int, Color32> mat)
        {
            for (int i = 0; i < n; i++)
            {
                float t0 = from + (to - from) * i / n, t1 = from + (to - from) * (i + 1) / n, tm = (t0 + t1) * 0.5f;
                Vector3 a = c + V(Mathf.Cos(t0) * r, 0f, Mathf.Sin(t0) * r), b = c + V(Mathf.Cos(t1) * r, 0f, Mathf.Sin(t1) * r);
                Face(m, mat(i), a + V(0f, y0, 0f), b + V(0f, y0, 0f), b + V(0f, y1, 0f), a + V(0f, y1, 0f), V(-Mathf.Cos(tm), 0f, -Mathf.Sin(tm)));
            }
        }

        static void Loop(M m, Color32 mat, Vector3 c, Vector3 u, Vector3 v, float r, float thick, int n, float from = 0f, float to = 6.2832f, int sides = 5)
        {
            m.At(0f, 0f, 0f);
            for (int i = 0; i < n; i++)
            {
                float t0 = from + (to - from) * i / n, t1 = from + (to - from) * (i + 1) / n;
                m.Rod(mat, c + (u * Mathf.Cos(t0) + v * Mathf.Sin(t0)) * r, c + (u * Mathf.Cos(t1) + v * Mathf.Sin(t1)) * r, thick, thick, sides);
            }
        }

        /// <summary>Somebody in the crowd: a coat, a head, now and then a hat or a knot of hair.</summary>
        static void Body(M m, Vector3 at, float yaw, int seed, int light)
        {
            float a = Mathf.Repeat(seed * 0.618f, 1f), b = Mathf.Repeat(seed * 0.377f + 0.2f, 1f), w = 0.9f + 0.3f * b, h = 0.94f + 0.12f * a;
            m.At(at, Quaternion.Euler(0f, yaw, (a - 0.5f) * 5f));
            Color32 coat = C(light + (int)(a * 22f), 40), skin = C(light + 26 + (int)(b * 30f), 30);
            m.Loft(coat, 7, 2.3f, new R(0f, 0.2f * w, 0.16f), new R(0.9f * h, 0.17f * w, 0.13f), new R(1.28f * h, 0.215f * w, 0.13f), new R(1.41f * h, 0.13f * w, 0.09f), new R(1.45f * h, 0.06f, 0.06f));
            m.Loft(skin, 7, 2f, new R(1.42f * h, 0.045f, 0.05f), new R(1.5f * h, 0.066f, 0.08f, -0.012f), new R(1.6f * h, 0.075f, 0.09f), new R(1.68f * h, 0.055f, 0.066f), new R(1.71f * h, 0.018f, 0.02f));
            Color32 hair = C(18 + (int)(b * 40f), 40);
            if (seed % 5 == 0) m.Loft(hair, 7, 2f, new R(1.6f * h, 0.15f, 0.15f), new R(1.62f * h, 0.15f, 0.15f), new R(1.63f * h, 0.085f, 0.095f), new R(1.74f * h, 0.07f, 0.08f));
            else m.Loft(hair, 7, 2f, new R(1.52f * h, 0.083f, 0.06f, 0.045f), new R(1.62f * h, 0.085f, 0.092f, 0.012f), new R(1.7f * h, 0.066f, 0.075f, 0.008f), new R(1.735f * h, 0.03f, 0.03f));
            if (seed % 4 == 1) m.Loft(hair, 6, 2f, new R(1.7f * h, 0.03f, 0.03f, 0.05f), new R(1.76f * h, 0.055f, 0.05f, 0.05f), new R(1.81f * h, 0.02f, 0.02f, 0.05f));
            m.At(0f, 0f, 0f);
        }

        static void HangingLamp(List<SetPiece> s, Vector3 at, float r, float phase, float up)
        {
            M m = Add(s).Shape;
            m.Rod(C(50, 90), at + V(0f, r * 0.7f, 0f), at + V(0f, up, 0f), 0.012f, 0.012f, 5);
            m.At(at, Quaternion.identity);
            m.Loft(C(74, 140), 12, 2f, new R(0f, r, r), new R(r * 0.35f, r * 0.72f, r * 0.72f), new R(r * 0.75f, r * 0.2f, r * 0.2f));
            M g = Add(s, PieceKind.Lamp, phase).Shape;
            g.At(at, Quaternion.identity);
            g.Loft(M.Glow, 12, 2f, new R(-r * 0.16f, r * 0.4f, r * 0.4f), new R(-0.004f, r * 0.86f, r * 0.86f));
        }

        /// <summary>One of the Well's emergency lamps: a glass on the wall behind a wire cage.</summary>
        static void CagedLamp(List<SetPiece> s, Vector3 at, Vector3 inward, float phase)
        {
            M m = Add(s).Shape, g = Add(s, PieceKind.Lamp, phase).Shape;
            Vector3 across = Vector3.Cross(inward, Vector3.up) * 0.17f, near = at + inward * 0.285f;
            m.Rod(C(80, 140), at, at + inward * 0.1f, 0.19f, 0.17f, 10);
            g.Rod(M.Glow, at + inward * 0.09f, at + inward * 0.26f, 0.125f, 0.085f, 10);
            for (int i = -1; i <= 1; i++) m.Rod(C(60, 160), near + V(0f, i * 0.09f, 0f) + across, near + V(0f, i * 0.09f, 0f) - across, 0.009f, 0.009f, 4);
            m.Rod(C(60, 160), near + V(0f, 0.15f, 0f), near - V(0f, 0.15f, 0f), 0.009f, 0.009f, 4);
        }

        // ---------------------------------------------------------------- the Well

        static void Tank(List<SetPiece> s, Vector3 c, float r)
        {
            M w = Add(s).Shape;
            var rng = new System.Random(7);
            const int n = 30;
            // Plates in courses, with the old water line showing as a band of scale.
            float[] y = { 0f, 1.6f, 3.2f, 4.6f, 5.0f, 5.35f, 7.2f, 9.4f, 11.8f };
            int[] tone = { 44, 52, 58, 72, 108, 60, 40, 30 };
            for (int row = 0; row < y.Length - 1; row++)
            {
                int k = row;
                Drum(w, c, r, y[row], y[row + 1], n, -0.35f, 3.4916f, i => C(tone[k] + rng.Next(-7, 8), 26));
            }
            for (int i = 0; i <= n; i += 3)
            {
                float t = -0.35f + 3.8416f * i / n;
                Vector3 d = V(Mathf.Cos(t), 0f, Mathf.Sin(t));
                Box(w, C(38, 70), c + d * (r - 0.12f) + V(0f, 5.9f, 0f), V(0.26f, 11.8f, 0.24f), Quaternion.LookRotation(d, Vector3.up));
            }
            foreach (float h in new[] { 3.2f, 7.2f }) Loop(w, C(48, 90), c + V(0f, h, 0f), Vector3.right, Vector3.forward, r - 0.1f, 0.075f, 30, -0.35f, 3.4916f);
            // The inlet the water came in by, and the ladder down.
            Vector3 pipe = V(Mathf.Cos(1.05f), 0f, Mathf.Sin(1.05f)), mouth = c + pipe * (r - 1.2f) + V(0f, 7.3f, 0f);
            w.Rod(C(66, 120), c + pipe * r + V(0f, 7.5f, 0f), mouth, 1.0f, 1.0f, 16);
            w.Rod(C(8, 0), mouth, mouth - pipe * 0.02f, 0.8f, 0.8f, 16);
            Loop(w, C(90, 160), mouth, Vector3.Cross(pipe, Vector3.up), Vector3.up, 0.94f, 0.08f, 16);
            Vector3 lad = V(Mathf.Cos(2.2f), 0f, Mathf.Sin(2.2f)), side = Vector3.Cross(lad, Vector3.up), foot = c + lad * (r - 0.35f);
            foreach (float k in new[] { -0.26f, 0.26f }) w.Rod(C(84, 150), foot + side * k, foot + side * k + V(0f, 11f, 0f), 0.035f, 0.035f, 5);
            for (int i = 0; i < 24; i++) w.Rod(C(84, 150), foot - side * 0.26f + V(0f, 0.4f + i * 0.45f, 0f), foot + side * 0.26f + V(0f, 0.4f + i * 0.45f, 0f), 0.022f, 0.022f, 4);
            for (int i = 0; i < 9; i++)
            {
                float t = 0.12f + i * 0.3625f;
                Vector3 d = V(Mathf.Cos(t), 0f, Mathf.Sin(t));
                CagedLamp(s, c + d * (r - 0.02f) + V(0f, 4.1f, 0f), V(-d.x, 0f, -d.z), i * 1.7f);
            }
        }

        static void Stands(List<SetPiece> s, Vector3 c, float r, int rows, float from, float to)
        {
            M bench = Add(s).Shape;
            int seed = 3;
            for (int row = 0; row < rows; row++)
            {
                float rad = r + row * 1.05f, y = 0.55f + row * 0.62f;
                Drum(bench, c, rad - 0.42f, row == 0 ? 0f : y - 0.62f, y, 22, from, to, i => C(i % 2 == 0 ? 34 : 40, 20));
                Disc(bench, C(46), C(52), rad - 0.42f, rad + 0.63f, 22, y, c, from, to);
                M people = Add(s, PieceKind.Crowd, row * 1.3f).Shape;
                float gap = 0.5f / rad;
                for (float t = from + 0.04f; t < to; t += gap * (0.92f + 0.3f * Mathf.Repeat(seed * 0.618f, 1f)))
                {
                    seed++;
                    if (seed % 9 == 0) continue;
                    Vector3 d = V(Mathf.Cos(t), 0f, Mathf.Sin(t));
                    Body(people, c + d * rad + V(0f, y, 0f), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, seed, 62 - row * 10);
                }
            }
        }

        static void RingOf(M m, Vector3 c, float half, float high)
        {
            Box(m, C(50, 40), c.x, high * 0.5f, c.z, half * 2.2f, high, half * 2.2f);
            Box(m, C(118, 20), c.x, high + 0.015f, c.z, half * 2.1f, 0.03f, half * 2.1f);
            for (int i = -5; i <= 5; i++) Box(m, C(34, 60), c.x + i * half * 0.21f, high * 0.45f, c.z - half * 1.1f, 0.05f, high * 0.9f, 0.05f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 Post(int k) => c + V((k == 0 || k == 3 ? -1f : 1f) * half, 0f, (k < 2 ? -1f : 1f) * half);
                Vector3 a0 = Post(i), b0 = Post((i + 1) % 4);
                m.Rod(C(110, 170), a0 + V(0f, high, 0f), a0 + V(0f, high + 1.42f, 0f), 0.075f, 0.065f, 8);
                m.Rod(C(190, 200), a0 + V(0f, high + 1.42f, 0f), a0 + V(0f, high + 1.5f, 0f), 0.1f, 0.07f, 8);
                for (int k = 0; k < 3; k++)
                    for (int p = 0; p < 4; p++)
                    {
                        float u0 = p / 4f, u1 = (p + 1) / 4f, y = high + 0.46f + k * 0.4f;
                        Vector3 a = Vector3.Lerp(a0, b0, u0) + V(0f, y - Mathf.Sin(u0 * 3.1416f) * 0.05f, 0f), b = Vector3.Lerp(a0, b0, u1) + V(0f, y - Mathf.Sin(u1 * 3.1416f) * 0.05f, 0f);
                        m.Rod(C(k == 2 ? 175 : 130, 90), a, b, 0.02f, 0.02f, 5);
                    }
            }
        }

        static void Well(List<SetPiece> s)
        {
            Vector3 c = V(0f, 0f, 4.7f);
            M f = Add(s).Shape;
            Disc(f, C(84), C(78), 0f, 4.6f, 20, 0f, c);
            Disc(f, C(60), C(54), 4.6f, 6.4f, 24, 0f, c);
            Disc(f, C(40), C(36), 6.4f, 13f, 30, 0f, c);
            Disc(f, C(20), C(20), 0.0f, 0.42f, 12, 0.006f, V(2.3f, 0f, 0.7f));     // the drain it all went down
            for (int i = -3; i <= 3; i++) f.Rod(C(110, 160), V(2.3f + i * 0.11f, 0.015f, 0.34f), V(2.3f + i * 0.11f, 0.015f, 1.06f), 0.018f, 0.018f, 4);
            Tank(s, c, 12.2f);
            Stands(s, c, 7.4f, 4, 0.02f, 3.12f);
            RingOf(Add(s).Shape, c, 2.55f, 0.55f);
            HangingLamp(s, V(-1.9f, 4.35f, 3.7f), 0.4f, 0.3f, 7f);
            HangingLamp(s, V(1.9f, 4.35f, 3.7f), 0.4f, 2.1f, 7f);
            HangingLamp(s, V(-1.9f, 4.35f, 6.3f), 0.4f, 3.9f, 7f);
            HangingLamp(s, V(1.9f, 4.35f, 6.3f), 0.4f, 5.2f, 7f);
            OldLamp(s, V(-2.45f, 0f, 0.75f));
        }

        /// <summary>The Well's oldest lamp: an open bowl on a post, where a file can burn.</summary>
        static void OldLamp(List<SetPiece> s, Vector3 at)
        {
            M m = Add(s).Shape;
            m.Rod(C(90, 160), at, at + V(0f, 0.06f, 0f), 0.2f, 0.16f, 10);
            m.Rod(C(90, 160), at + V(0f, 0.05f, 0f), at + V(0f, 1.12f, 0f), 0.035f, 0.03f, 7);
            m.At(at + V(0f, 1.2f, 0f), Quaternion.identity);
            m.Loft(C(100, 190), 12, 2f, new R(-0.1f, 0.06f, 0.06f), new R(-0.03f, 0.17f, 0.17f), new R(0.05f, 0.2f, 0.2f));
            M g = Add(s, PieceKind.Lamp, 0.9f).Shape;
            g.At(at + V(0f, 1.2f, 0f), Quaternion.identity);
            g.Loft(M.Glow, 10, 2f, new R(0.045f, 0.16f, 0.16f), new R(0.09f, 0.12f, 0.12f), new R(0.12f, 0.04f, 0.04f));
            SetPiece fl = Add(s, PieceKind.Flame, 0f, at + V(0f, 1.27f, 0f));
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.257f;
                fl.Shape.At(Mathf.Cos(a) * 0.06f, 0f, Mathf.Sin(a) * 0.06f);
                fl.Shape.Loft(M.Glow, 6, 2f, new R(0f, 0.05f, 0.05f), new R(0.1f, 0.055f, 0.05f), new R(0.24f + 0.05f * (i % 3), 0.025f, 0.025f, 0f, Mathf.Cos(a) * -0.03f), new R(0.4f + 0.08f * (i % 2), 0.002f, 0.002f, 0f, Mathf.Cos(a) * -0.05f));
            }
        }

        /// <summary>The far side of the ropes from the stool: your people, then the crowd, then the wall.</summary>
        static void Corner(List<SetPiece> s)
        {
            Vector3 c = V(0f, -0.75f, -5.2f);
            M f = Add(s).Shape;
            Disc(f, C(70), C(64), 0f, 14f, 30, 0.02f, c);
            Tank(s, c, 13f);
            Stands(s, c, 8.6f, 4, 0.6f, 2.54f);
            Box(f, C(84, 40), 0.4f, -0.06f, 0.75f, 7f, 0.12f, 2.1f);       // the step they stand on
            M r = Add(s).Shape;
            r.Rod(C(120, 190), V(-1.75f, -0.1f, -0.1f), V(-1.75f, 1.42f, -0.1f), 0.085f, 0.075f, 9);
            r.Rod(C(200, 200), V(-1.75f, 1.42f, -0.1f), V(-1.75f, 1.52f, -0.1f), 0.12f, 0.08f, 9);
            for (int k = 0; k < 2; k++)
            {
                float y = 0.42f + k * 0.4f;
                r.Rod(C(k == 1 ? 175 : 130, 90), V(-1.75f, y, -0.1f), V(3.8f, y - 0.02f, -0.1f), 0.022f, 0.022f, 6);
                r.Rod(C(k == 1 ? 175 : 130, 90), V(-1.75f, y, -0.1f), V(-2.4f, y, -3.4f), 0.022f, 0.022f, 6);
            }
            HangingLamp(s, V(1.3f, 3.3f, 1.6f), 0.36f, 0.4f, 6f);
            HangingLamp(s, V(-1.7f, 3.5f, 2.2f), 0.36f, 2.4f, 6f);
        }
    }
}
