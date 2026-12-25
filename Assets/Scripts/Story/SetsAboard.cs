using System.Collections.Generic;
using UnityEngine;
using M = ScrapFighter.MetalBuilder;
using R = ScrapFighter.Ring;

namespace ScrapFighter
{
    /// <summary>The rest of the fleet (RSB-T49): the workshop, the Council gallery, the hull window and the lander's hatch.</summary>
    public static partial class Sets
    {
        // ---------------------------------------------------------------- Arc Nine's workshop

        static void Shop(List<SetPiece> s)
        {
            M m = Add(s).Shape;
            for (int x = -6; x < 6; x++) for (int z = -2; z < 5; z++) Box(m, C(((x + z) & 1) == 0 ? 52 : 60, 40), x * 0.9f + 0.45f, -0.03f, z * 0.9f + 0.45f, 0.87f, 0.06f, 0.87f);
            // Back wall: hull frames, patched plate, a shelf of labelled bins.
            var rng = new System.Random(19);
            for (int i = 0; i < 11; i++) for (int j = 0; j < 4; j++) Box(m, C(38 + rng.Next(0, 22), 40), -5f + i, 0.55f + j * 1.0f, 4.35f + (rng.Next(3) == 0 ? -0.04f : 0f), 0.97f, 0.97f, 0.1f);
            // The side walls, plated the same, so a wide shot never sees past the room.
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 6; i++) for (int j = 0; j < 4; j++) Box(m, C(34 + rng.Next(0, 18), 40), side * 5.5f, 0.55f + j * 1.0f, 3.85f - i, 0.1f, 0.97f, 0.97f);
            foreach (float x in new[] { -4.4f, -1.45f, 3.6f })
            {
                Box(m, C(70, 110), x, 1.9f, 4.1f, 0.22f, 3.9f, 0.34f);
                Box(m, C(70, 110), x, 3.55f, 2.4f, 0.22f, 0.26f, 4f);
                for (int i = 0; i < 6; i++) Box(m, C(20), x, 0.6f + i * 0.55f, 3.92f, 0.1f, 0.2f, 0.02f);
            }
            for (int i = 0; i < 4; i++) m.Rod(C(i % 2 == 0 ? 88 : 60, 150), V(-5f, 2.95f + i * 0.17f, 3.95f - i * 0.05f), V(5f, 2.95f + i * 0.17f, 3.95f - i * 0.05f), 0.055f + 0.012f * (i % 3), 0.055f + 0.012f * (i % 3), 7);
            for (int row = 0; row < 3; row++)
            {
                Box(m, C(92, 90), -2.95f, 1.0f + row * 0.58f, 3.95f, 2.6f, 0.05f, 0.5f);
                for (int i = 0; i < 7; i++)
                {
                    int k = rng.Next(4);
                    float x = -4.05f + i * 0.365f, y = 1.03f + row * 0.58f;
                    if (k < 2) { Box(m, C(70 + rng.Next(40), 60), x, y + 0.15f, 3.88f, 0.31f, 0.3f, 0.36f); Box(m, C(190), x, y + 0.13f, 3.69f, 0.16f, 0.07f, 0.02f); }
                    else if (k == 2) m.Rod(C(130, 220), V(x, y, 3.85f), V(x, y + 0.24f + 0.1f * (i % 2), 3.85f), 0.1f, 0.1f, 9);
                    else { m.At(V(x, y + 0.13f, 3.85f), Quaternion.Euler(80f, 0f, i * 30f)); m.Loft(C(150, 230), 9, 2f, new R(-0.04f, 0.13f, 0.13f), new R(0.04f, 0.12f, 0.12f)); m.At(0f, 0f, 0f); }
                }
            }
            // The bench, a vice, a robot's arm laid open on it.
            Box(m, C(100, 60), -2.75f, 0.88f, 2.35f, 2.3f, 0.09f, 0.85f);
            foreach (float x in new[] { -3.8f, -1.7f }) Box(m, C(60, 90), x, 0.43f, 2.35f, 0.1f, 0.86f, 0.75f);
            Box(m, C(66, 60), -2.75f, 0.35f, 2.35f, 2.1f, 0.05f, 0.7f);
            m.Rod(C(150, 230), V(-3.3f, 1.02f, 2.2f), V(-2.72f, 1.03f, 2.3f), 0.075f, 0.055f, 9);
            m.Rod(C(110, 210), V(-2.72f, 1.03f, 2.3f), V(-2.2f, 1.02f, 2.12f), 0.05f, 0.06f, 9);
            Box(m, C(170, 200), -2.07f, 1.02f, 2.08f, 0.2f, 0.16f, 0.18f);
            Box(m, C(80, 170), -3.62f, 1.02f, 2.1f, 0.16f, 0.2f, 0.26f);
            for (int i = 0; i < 6; i++) m.Rod(C(190, 250), V(-3.1f + i * 0.13f, 0.94f, 2.62f), V(-3.06f + i * 0.14f, 0.94f, 2.76f), 0.012f, 0.018f, 5);
            // The cradle: a gantry, a hoist, a pair of clamps and a plinth.
            Vector3 k0 = V(1.55f, 0f, 2.5f);
            Box(m, C(74, 90), k0.x, 0.13f, k0.z, 1.9f, 0.26f, 1.5f);
            Box(m, C(150, 160), k0.x, 0.27f, k0.z, 1.7f, 0.05f, 1.3f);
            foreach (float x in new[] { -1f, 1f })
            {
                Box(m, C(96, 150), k0.x + x * 1.02f, 1.55f, k0.z + 0.35f, 0.15f, 2.9f, 0.2f);
                Box(m, C(170, 190), k0.x + x * 1.02f, 0.62f, k0.z + 0.24f, 0.17f, 0.1f, 0.03f);
                m.Rod(C(150, 230), k0 + V(x * 0.98f, 1.62f, 0.3f), k0 + V(x * 0.5f, 1.72f, 0.2f), 0.05f, 0.035f, 8);
                m.Rod(C(90, 160), k0 + V(x * 0.55f, 2.98f, 0.35f), k0 + V(x * 0.36f, 1.95f, 0.15f), 0.014f, 0.014f, 4);
            }
            Box(m, C(96, 150), k0.x, 3.02f, k0.z + 0.35f, 2.3f, 0.2f, 0.24f);
            Box(m, C(130, 190), k0.x, 2.86f, k0.z + 0.35f, 0.4f, 0.2f, 0.3f);
            for (int i = 0; i < 9; i++) m.Rod(C(70, 140), k0 + V(-0.95f + i * 0.05f, 2.9f - Mathf.Sin(i / 9f * 3.1416f) * 0.7f, 0.5f), k0 + V(-0.9f + i * 0.05f, 2.9f - Mathf.Sin((i + 1) / 9f * 3.1416f) * 0.7f, 0.5f), 0.02f, 0.02f, 4);
            // Crates by the door, and the list of where every piece came from, pinned up in strips.
            Box(m, C(84, 40), V(3.5f, 0.36f, 2.2f), V(0.72f, 0.72f, 0.72f), Quaternion.Euler(0f, 14f, 0f));
            Box(m, C(68, 40), V(3.62f, 0.98f, 2.25f), V(0.5f, 0.5f, 0.5f), Quaternion.Euler(0f, -10f, 0f));
            for (int i = 0; i < 6; i++) Box(m, C(150 + (i % 2) * 30, 10), V(-0.98f + i * 0.16f, 1.95f - (i % 3) * 0.05f, 4.26f), V(0.13f, 0.82f + (i % 3) * 0.1f, 0.015f), Quaternion.Euler(0f, 0f, i % 2 == 0 ? 1.5f : -1.5f));
            HangingLamp(s, V(-2.6f, 2.45f, 2.1f), 0.32f, 0f, 1.5f);
            HangingLamp(s, V(1.55f, 3.45f, 1.5f), 0.26f, 1.6f, 1f);
        }

        // ---------------------------------------------------------------- the Council gallery

        static void Gallery(List<SetPiece> s)
        {
            M m = Add(s).Shape;
            Vector3 c = Vector3.zero, k = V(0f, 0f, 0.6f);
            for (int i = 0; i < 6; i++) Disc(m, C(74 - i * 7, 90), C(66 - i * 7, 90), i * 1.3f, i * 1.3f + 1.27f, 24, 0f, c);
            Drum(m, c, 8.2f, 0f, 7.5f, 24, 0.1f, 3.04f, i => C(i % 2 == 0 ? 30 : 36, 60));
            // Twelve columns, with an arc's mark hung in each gap.
            for (int i = 0; i < 12; i++)
            {
                float t = 0.22f + i * 0.2453f;
                Vector3 p = V(Mathf.Cos(t), 0f, Mathf.Sin(t)) * 7.2f;
                m.Rod(C(78, 130), p, p + V(0f, 6.6f, 0f), 0.21f, 0.17f, 9);
                m.Rod(C(110, 160), p, p + V(0f, 0.35f, 0f), 0.33f, 0.25f, 9);
                m.Rod(C(110, 160), p + V(0f, 4.5f, 0f), p + V(0f, 4.75f, 0f), 0.24f, 0.32f, 9);
                if (i == 11) continue;
                float tm = t + 0.1226f;
                Vector3 d = V(Mathf.Cos(tm), 0f, Mathf.Sin(tm)), b = d * 7.35f + V(0f, 3.45f, 0f);
                Quaternion q = Quaternion.LookRotation(d, Vector3.up);
                Box(m, C(i == 8 ? 88 : 64, 20), b, V(0.92f, 2.3f, 0.03f), q);
                Mark(m, b + q * V(0f, 0.35f, -0.03f), q, i);
            }
            Loop(m, C(90, 150), V(0f, 4.95f, 0f), Vector3.right, Vector3.forward, 7.2f, 0.16f, 24, 0.1f, 3.04f, 6);
            // The bench: two tiers of a curved desk with the councillors behind.
            for (int tier = 0; tier < 2; tier++)
            {
                float r = 3.5f + tier * 1.15f, y = tier * 0.55f;
                Disc(m, C(58, 60), C(54, 60), r - 0.35f, r + 0.85f, 18, y + 0.01f, k, 0.45f, 2.69f);
                for (int i = 0; i < 16; i++)
                {
                    float t = 0.5f + i * 0.1427f;
                    Vector3 d = V(Mathf.Cos(t), 0f, Mathf.Sin(t));
                    Quaternion q = Quaternion.LookRotation(d, Vector3.up);
                    Box(m, C(i % 2 == 0 ? 92 : 84, 110), k + d * r + V(0f, y + 0.45f, 0f), V(r * 0.142f, 0.9f, 0.12f), q);
                    Box(m, C(150, 160), k + d * (r + 0.1f) + V(0f, y + 0.93f, 0f), V(r * 0.146f, 0.05f, 0.42f), q);
                }
                M people = Add(s, PieceKind.Crowd, tier * 2f).Shape;
                for (int i = 0; i < 5 + tier; i++)
                {
                    float t = 0.72f + i * (1.7f / (4 + tier));
                    Vector3 d = V(Mathf.Cos(t), 0f, Mathf.Sin(t));
                    Body(people, k + d * (r + 0.5f) + V(0f, y - 0.22f, 0f), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 21 + i * 3 + tier * 7, 60);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                float t = 0.78f + i * 0.396f;
                HangingLamp(s, V(Mathf.Cos(t) * 3.9f, 3.5f, 0.6f + Mathf.Sin(t) * 3.9f), 0.2f, i * 1.1f, 4f);
            }
            // A lectern off to one side.
            Box(m, C(80, 100), V(-2.5f, 0.55f, 1.1f), V(0.42f, 1.1f, 0.36f), Quaternion.Euler(0f, 20f, 0f));
            Box(m, C(170, 60), V(-2.5f, 1.14f, 1.06f), V(0.56f, 0.04f, 0.46f), Quaternion.Euler(-16f, 20f, 0f));
        }

        /// <summary>An arc's mark: a plain sign for what it does.</summary>
        static void Mark(M m, Vector3 at, Quaternion q, int i)
        {
            Color32 k = C(150, 90);
            void Bar(float x, float y, float w, float h, float turn = 0f) => Box(m, k, at + q * V(x, y, 0f), V(w, h, 0.03f), q * Quaternion.Euler(0f, 0f, turn));
            Vector3 u = q * Vector3.right, v = Vector3.up;
            switch (i)
            {
                case 0: Bar(0f, -0.12f, 0.5f, 0.1f); Bar(0f, 0.08f, 0.22f, 0.32f); break;                 // an anvil
                case 1: for (int j = -1; j <= 1; j++) Bar(j * 0.16f, 0f, 0.06f, 0.5f, j * -14f); break;    // stalks
                case 2: Loop(m, k, at, u, v, 0.22f, 0.03f, 12); Bar(0f, 0f, 0.44f, 0.05f, 45f); break;
                case 3: Bar(0f, 0.12f, 0.46f, 0.06f); Bar(-0.12f, -0.08f, 0.06f, 0.36f, 12f); Bar(0.12f, -0.08f, 0.06f, 0.36f, -12f); break;
                case 4: Bar(0f, 0f, 0.44f, 0.12f); Bar(0f, 0f, 0.12f, 0.44f); break;
                case 5: for (int j = 0; j < 4; j++) Bar(0f, 0.18f - j * 0.12f, 0.42f - (j % 2) * 0.12f, 0.05f); break;
                case 6: Loop(m, k, at, u, v, 0.24f, 0.028f, 12); Loop(m, k, at, u, v, 0.1f, 0.028f, 8); break;
                case 7: Bar(-0.11f, 0.11f, 0.18f, 0.18f); Bar(0.11f, 0.11f, 0.18f, 0.18f); Bar(-0.11f, -0.11f, 0.18f, 0.18f); break;
                case 8: Loop(m, C(245, 90), at, u, v, 0.22f, 0.035f, 12); Bar(0f, 0f, 0.05f, 0.3f); break; // Nine: the Well, from above
                case 9: Bar(0f, 0f, 0.5f, 0.05f, 28f); Bar(0f, 0f, 0.5f, 0.05f, -28f); break;
                default: Bar(0f, 0.02f, 0.3f, 0.3f, 45f); break;
            }
        }

        // ---------------------------------------------------------------- the hull window

        public static readonly Vector3 StarAt = new Vector3(2.2f, 3.9f, 30f);

        static void Window(List<SetPiece> s)
        {
            M m = Add(s).Shape;
            for (int x = -5; x < 5; x++) for (int z = -2; z < 3; z++) Box(m, C(46 + 7 * ((x + z) & 1), 90), x * 0.95f + 0.475f, -0.03f, z * 0.95f + 0.475f, 0.92f, 0.06f, 0.92f);
            // One great round light in the hull, bolted, with a deep sill.
            Vector3 c = V(0f, 2.05f, 2.75f);
            const int n = 32;
            for (int ring = 0; ring < 3; ring++)
            {
                float r = 2.12f + ring * 0.17f, z = 2.75f - ring * 0.17f;
                for (int i = 0; i < n; i++)
                {
                    float t0 = i / (float)n * 6.2832f, t1 = (i + 1) / (float)n * 6.2832f, tm = (t0 + t1) * 0.5f;
                    Vector3 a = V(Mathf.Cos(t0), Mathf.Sin(t0), 0f), b = V(Mathf.Cos(t1), Mathf.Sin(t1), 0f), o = V(c.x, c.y, z);
                    Face(m, C(ring == 1 ? 120 : 84, 170), o + a * r, o + b * r, o + b * (r + 0.17f), o + a * (r + 0.17f), V(0f, 0f, -1f));
                    Face(m, C(150, 220), o + a * r, o + b * r, o + b * r + V(0f, 0f, 0.17f), o + a * r + V(0f, 0f, 0.17f), V(-Mathf.Cos(tm), -Mathf.Sin(tm), 0f));
                }
            }
            for (int i = 0; i < 16; i++)
            {
                float t = (i + 0.5f) / 16f * 6.2832f;
                Vector3 d = V(Mathf.Cos(t), Mathf.Sin(t), 0f) * 2.54f;
                m.Rod(C(190, 240), c + d + V(0f, 0f, -0.36f), c + d + V(0f, 0f, -0.4f), 0.05f, 0.04f, 7);
            }
            // The wall round it, out to the edge of sight.
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n * 6.2832f, t1 = (i + 1) / (float)n * 6.2832f;
                Vector3 a = V(Mathf.Cos(t0), Mathf.Sin(t0), 0f), b = V(Mathf.Cos(t1), Mathf.Sin(t1), 0f), o = V(c.x, c.y, 2.41f);
                Face(m, C(34 + (i % 4 == 0 ? 8 : 0), 60), o + a * 2.63f, o + b * 2.63f, o + b * 8f, o + a * 8f, V(0f, 0f, -1f));
            }
            Box(m, C(96, 120), 0f, 0.22f, 2.15f, 5.2f, 0.44f, 0.6f);
            Box(m, C(150, 90), 0f, 0.46f, 2.12f, 5.2f, 0.05f, 0.66f);
            foreach (float x in new[] { -3.3f, 3.3f }) Box(m, C(58, 110), x, 2.6f, 1.9f, 0.3f, 5.6f, 0.7f);
            for (int i = 0; i < 3; i++) m.Rod(C(84, 150), V(-5f, 4.6f + i * 0.2f, 2.0f), V(5f, 4.6f + i * 0.2f, 2.0f), 0.07f, 0.07f, 6);
            // The sky.
            M sky = Add(s).Shape;
            var rng = new System.Random(5);
            for (int i = 0; i < 190; i++)
            {
                float x = ((float)rng.NextDouble() - 0.5f) * 44f, y = ((float)rng.NextDouble() - 0.4f) * 30f, big = i % 17 == 0 ? 0.075f : 0.045f;
                Color32 k = i % 4 == 0 ? M.Glow : C(i % 3 == 0 ? 220 : 130, 0);
                Face(sky, k, V(x - big, y - big, 31f), V(x + big, y - big, 31f), V(x + big, y + big, 31f), V(x - big, y + big, 31f), V(0f, 0f, -1f));
            }
            // Four more of the twelve, keeping their places in the ring: a hull, the drum that turns on it, a few lit ports.
            foreach (Vector3 at in new[] { V(-7.4f, 0.6f, 30.6f), V(-6.2f, 3.6f, 30.6f), V(-3.4f, 6.1f, 30.6f), V(7.2f, 1.2f, 30.6f) })
            {
                Box(sky, C(64, 60), at.x, at.y, at.z, 1.9f, 0.16f, 0.1f);
                Box(sky, C(92, 90), at.x - 0.15f, at.y, at.z - 0.05f, 0.7f, 0.46f, 0.1f);
                Box(sky, C(120, 90), at.x + 0.95f, at.y, at.z - 0.05f, 0.12f, 0.34f, 0.1f);
                for (int i = 0; i < 4; i++) Box(sky, M.Glow, at.x - 0.4f + i * 0.17f, at.y + 0.06f, at.z - 0.12f, 0.06f, 0.06f, 0.04f);
            }
            // Tau Ceti: a disc with long points, scaled by how far there is to go.
            SetPiece star = Add(s, PieceKind.Star, 0f, StarAt);
            for (int i = 0; i < 24; i++)
            {
                float t0 = i / 24f * 6.2832f, t1 = (i + 1) / 24f * 6.2832f;
                Vector3 a = V(Mathf.Cos(t0), Mathf.Sin(t0), 0f) * 0.3f, b = V(Mathf.Cos(t1), Mathf.Sin(t1), 0f) * 0.3f;
                Face(star.Shape, M.Glow, Vector3.zero, a, b, Vector3.zero, V(0f, 0f, -1f));
            }
            for (int i = 0; i < 8; i++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, i * 45f);
                float len = i % 2 == 0 ? 1.35f : 0.62f;
                Face(star.Shape, i % 2 == 0 ? M.Glow : C(230, 0), q * V(-0.055f, 0.2f, 0.02f), q * V(0.055f, 0.2f, 0.02f), q * V(0.004f, len, 0.02f), q * V(-0.004f, len, 0.02f), V(0f, 0f, -1f));
            }
        }

        // ---------------------------------------------------------------- the lander's hatch

        public const float HatchRise = 2.75f;

        static void Hatch(List<SetPiece> s)
        {
            // Outside: a low sun, long hills, and the lights of a town that has been building.
            M o = Add(s, PieceKind.Glare).Shape;
            Face(o, C(196, 0), V(-30f, -8f, 40f), V(30f, -8f, 40f), V(30f, 22f, 40f), V(-30f, 22f, 40f), V(0f, 0f, -1f));
            Vector3 sun = V(-1.6f, 5.2f, 39.5f);
            for (int i = 0; i < 28; i++)
            {
                float t0 = i / 28f * 6.2832f, t1 = (i + 1) / 28f * 6.2832f;
                Face(o, M.Glow, sun, sun + V(Mathf.Cos(t0), Mathf.Sin(t0), 0f) * 2.5f, sun + V(Mathf.Cos(t1), Mathf.Sin(t1), 0f) * 2.5f, sun, V(0f, 0f, -1f));
            }
            M h = Add(s).Shape;
            for (int layer = 0; layer < 3; layer++)
            {
                float z = 38f - layer * 7f, y0 = 3.1f - layer * 1.35f;
                float Y(float x) => y0 + (1.1f - layer * 0.25f) * Mathf.Sin(x * 0.33f + layer * 2.1f) + 0.4f * Mathf.Sin(x * 0.9f + layer);
                for (int i = 0; i < 26; i++)
                {
                    float x0 = -26f + i * 2f, x1 = x0 + 2f;
                    Face(h, C(130 - layer * 34, 0), V(x0, -9f, z), V(x1, -9f, z), V(x1, Y(x1), z), V(x0, Y(x0), z), V(0f, 0f, -1f));
                }
            }
            for (int i = 0; i < 16; i++)
            {
                float x = 0.6f + i * 0.62f, tall = 0.5f + Mathf.Repeat(i * 0.618f, 1f) * 1.2f;
                Box(h, C(40, 30), x, -0.9f + tall * 0.5f, 22f, 0.5f, tall, 0.5f);
                if (i % 3 != 1) Box(h, M.Glow, x, -0.75f + tall * 0.6f, 21.7f, 0.12f, 0.12f, 0.05f);
                if (i % 5 != 2) continue;
                h.Rod(C(40, 30), V(x, -0.5f, 22f), V(x, 2.6f, 22f), 0.05f, 0.04f, 4);      // a crane
                h.Rod(C(40, 30), V(x - 0.5f, 2.5f, 22f), V(x + 1.4f, 2.5f, 22f), 0.05f, 0.04f, 4);
            }
            Box(h, C(96, 0), 0f, -1.6f, 14f, 60f, 0.1f, 22f);
            // The inside: a door cut round at the corners, a sill, a ramp going down.
            M m = Add(s).Shape;
            const float W = 1.5f, H = 2.55f, Z = 2.0f;
            Box(m, C(56, 90), 0f, -0.04f, 0f, 9f, 0.08f, 4.2f);
            for (int i = 0; i < 7; i++) Box(m, C(84, 130), 0f, 0.005f, -1.8f + i * 0.6f, 2.6f, 0.012f, 0.06f);
            Box(m, C(40, 70), -3.5f, 2.5f, Z + 0.1f, 4f, 5.2f, 0.2f);
            Box(m, C(40, 70), 3.5f, 2.5f, Z + 0.1f, 4f, 5.2f, 0.2f);
            Box(m, C(40, 70), 0f, H + 1.35f, Z + 0.1f, 3.2f, 2.7f, 0.2f);
            foreach (float x in new[] { -1f, 1f })
            {
                Box(m, C(150, 190), x * (W + 0.07f), H * 0.5f - 0.1f, Z - 0.05f, 0.16f, H - 0.25f, 0.24f);
                Box(m, C(150, 190), V(x * (W - 0.12f), H - 0.17f, Z - 0.05f), V(0.6f, 0.16f, 0.24f), Quaternion.Euler(0f, 0f, x * -45f));
                for (int i = 0; i < 4; i++) Box(m, C(i % 2 == 0 ? 200 : 40, 90), V(x * (W + 0.27f), 0.7f + i * 0.17f, Z - 0.02f), V(0.13f, 0.09f, 0.03f), Quaternion.Euler(0f, 0f, x * 28f));
                // Seats folded to the side walls, straps hanging.
                for (int i = 0; i < 3; i++)
                {
                    float z = -1.1f + i * 0.95f;
                    Box(m, C(66, 60), x * 3.0f, 0.85f, z, 0.24f, 1.5f, 0.6f);
                    Box(m, C(90, 60), x * 2.78f, 0.55f, z, 0.24f, 0.12f, 0.55f);
                    Box(m, C(130, 90), x * 2.86f, 1.15f, z - 0.16f, 0.03f, 0.9f, 0.05f);
                    Box(m, C(130, 90), x * 2.86f, 1.15f, z + 0.16f, 0.03f, 0.9f, 0.05f);
                }
                Box(m, C(74, 130), V(x * 2.2f, 3.0f, 0.4f), V(0.2f, 1.9f, 0.3f), Quaternion.Euler(0f, 0f, x * 42f));
                Box(m, C(74, 130), V(x * 2.2f, 3.0f, -1.2f), V(0.2f, 1.9f, 0.3f), Quaternion.Euler(0f, 0f, x * 42f));
                m.Rod(C(190, 220), V(x * 1.3f, 0.95f, Z + 0.1f), V(x * 1.3f, -0.35f, Z + 3.4f), 0.035f, 0.035f, 6);
            }
            Box(m, C(150, 190), 0f, H, Z - 0.05f, 2.4f, 0.16f, 0.24f);
            Box(m, C(170, 160), V(0f, -0.62f, Z + 1.75f), V(2.7f, 0.08f, 3.6f), Quaternion.Euler(20f, 0f, 0f));
            // The door itself, which goes up.
            M door = Add(s, PieceKind.Door).Shape;
            Box(door, C(88, 150), 0f, H * 0.5f - 0.02f, Z + 0.12f, W * 2f, H, 0.1f);
            for (int i = 0; i < 4; i++) Box(door, C(60, 130), 0f, 0.35f + i * 0.6f, Z + 0.05f, W * 1.8f, 0.09f, 0.06f);
            Box(door, C(230, 60), 0f, 1.55f, Z + 0.05f, 0.5f, 0.26f, 0.04f);
            // The rest of the queue, down the sides.
            M q = Add(s, PieceKind.Crowd, 0.4f).Shape;
            float[] ax = { -2.05f, -2.35f, 2.1f, 2.4f, 2.2f }, az = { 0.95f, 0.2f, 0.9f, 0.15f, -0.6f };
            for (int i = 0; i < 5; i++) Body(q, V(ax[i], 0f, az[i]), ax[i] < 0f ? 150f : 210f, 31 + i * 4, 46);
        }
    }
}
