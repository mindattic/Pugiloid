using UnityEngine;
using M = ScrapFighter.MetalBuilder;

namespace ScrapFighter
{
    public enum Head { Contender, Furnace, Blade, Racer, Siege, Crown, Horned, Raptor, Fork, Cowl }

    /// <summary>How one machine is built: its proportions and the paint on it.</summary>
    public sealed class Build
    {
        public float Torso = 1f, Arm = 1f, Leg = 1f, Fist = 1f;     // breadth of each, 1 = a middleweight
        public float Thigh = 0.42f, Shin = 0.42f, Reach = 0.33f;    // lengths in metres; Reach is each half of the arm
        public Head Head;
        public Color32 Armour = M.Plate, Trim = M.Chrome, Under = M.Frame;
        public int Pauldron;                                        // 0 cap, 1 slab, 2 swept blade, 3 ringed, 4 tiered, 5 yoke, 6 wings, 7 discs, 8 mantle
    }

    /// <summary>
    /// The anatomy every fighter shares (RSB-T22): a boxer's body in armour. A dark machine frame shows at the joints and
    /// waist, sculpted plates ride on top of it, and light comes from inside at the eyes, the core and the seams. Parts
    /// are modelled round their own joint, front toward -Z; limbs run along Y with the far joint at the bottom, except
    /// the forearm, which runs from the elbow up to the wrist; a fist drives along +Z.
    /// </summary>
    public static class Chassis
    {
        static Ring R(float y, float x, float z, float oz = 0f, float ox = 0f) => new Ring(y, x, z, oz, ox);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Torso(M m, Build b)
        {
            float k = b.Torso;
            m.At(0f, 0f, 0f);
            m.Loft(b.Under, 14, 3f, R(-0.25f, 0.12f * k, 0.1f * k), R(-0.1f, 0.19f * k, 0.13f * k, -0.01f), R(0.06f, 0.255f * k, 0.16f * k, -0.01f),
                   R(0.16f, 0.24f * k, 0.14f * k), R(0.24f, 0.1f * k, 0.085f * k));
            // Trapezius: bars running down from the neck to the shoulders.
            m.Rod(M.Steel, V(0.04f, 0.27f, 0.01f), V(0.25f * k, 0.18f, 0.01f), 0.05f, 0.065f * k);
            m.Rod(M.Steel, V(-0.04f, 0.27f, 0.01f), V(-0.25f * k, 0.18f, 0.01f), 0.05f, 0.065f * k);
            // The chest: two broad plates split down the middle, swept up to the shoulders.
            m.At(0f, 0f, -0.15f * k, 11f);
            m.CutPair(b.Armour, 0.055f, 0.16f, 1.0f / k, 0.022f, -0.02f, 0.022f, 0.15f, 0.09f * k, 0.205f, 0.23f * k, 0.19f, 0.285f * k, 0.1f,
                      0.24f * k, 0f, 0.13f * k, -0.055f);
            // Ribs: slats that follow the taper to the waist.
            m.At(0f, 0f, -0.125f * k, -6f);
            for (int i = 0; i < 2; i++)
            {
                float y = -0.075f - i * 0.062f, w = (0.2f - i * 0.03f) * k;
                m.CutPair(b.Trim, 0.03f, 0.2f, 1.6f / k, 0.05f, y - 0.022f, 0.06f, y + 0.008f, w, y + 0.04f, w - 0.012f, y - 0.004f, 0.1f * k, y - 0.045f);
            }
            // The back: a plate over the shoulder blades and a spine.
            m.At(0f, 0.04f, 0.14f * k, 0f, 180f);
            m.Cut(b.Armour, 0.06f, 0.2f, 1.2f / k, -0.23f * k, 0.13f, 0.23f * k, 0.13f, 0.2f * k, -0.05f, 0.06f, -0.2f, -0.06f, -0.2f, -0.2f * k, -0.05f);
            m.Cut(b.Trim, 0.09f, 0.3f, 0f, -0.03f, 0.15f, 0.03f, 0.15f, 0.02f, -0.24f, -0.02f, -0.24f);
        }

        /// <summary>The light in the chest: a different shape for each fighter, so it reads across the ring.</summary>
        public static void Core(M m, Build b, params float[] xy)
        {
            float z = -0.15f * b.Torso - 0.045f;
            m.At(0f, 0.03f, z);
            var rim = (float[])xy.Clone();
            for (int i = 0; i < rim.Length; i++) rim[i] *= 1.4f;
            m.Cut(M.Frame, 0.028f, 0.1f, 0f, rim);
            m.At(0f, 0.03f, z - 0.02f);
            m.Cut(M.Glow, 0.018f, 0.2f, 0f, xy);
        }

        public static void Waist(M m, Build b)
        {
            float k = b.Torso;
            m.At(0f, 0f, 0f);
            m.Loft(b.Under, 12, 2.6f, R(-0.16f, 0.12f * k, 0.095f * k), R(0f, 0.115f * k, 0.09f * k), R(0.16f, 0.14f * k, 0.105f * k));
            for (int i = 0; i < 3; i++)
            {
                m.At(0f, 0.09f - i * 0.075f, -0.085f * k);
                m.CutPair(M.Steel, 0.03f, 0.24f, 2.5f, 0.008f, -0.03f, 0.008f, 0.03f, 0.075f * k, 0.034f, 0.088f * k, 0f, 0.07f * k, -0.03f);
            }
            foreach (float s in new[] { -1f, 1f })
                m.At(0f, 0f, 0f).Rod(M.Chrome, V(s * 0.13f * k, -0.14f, 0.01f), V(s * 0.155f * k, 0.15f, 0.01f), 0.016f, 0.016f, 6);
        }

        public static void Pelvis(M m, Build b)
        {
            float k = b.Torso;
            m.At(0f, 0f, 0f);
            m.Loft(b.Under, 12, 2.8f, R(-0.11f, 0.09f * k, 0.08f * k), R(-0.02f, 0.165f * k, 0.12f * k), R(0.08f, 0.14f * k, 0.105f * k));
            m.Rod(M.Steel, V(-0.2f * k, -0.03f, 0f), V(0.2f * k, -0.03f, 0f), 0.06f, 0.06f, 10);
            m.At(0f, 0.01f, -0.11f * k);
            m.Cut(b.Armour, 0.045f, 0.2f, 1.2f, -0.1f * k, 0.075f, 0.1f * k, 0.075f, 0.075f * k, -0.01f, 0.03f, -0.13f, -0.03f, -0.13f, -0.075f * k, -0.01f);
            // Tassets: plates hung over the hips.
            foreach (float s in new[] { -1f, 1f })
            {
                m.At(s * 0.17f * k, 0f, -0.075f * k, 4f, -s * 38f, s * 6f);
                m.Cut(b.Armour, 0.04f, 0.24f, 2f, -0.07f, 0.055f, 0.05f, 0.075f, 0.085f, 0.01f, 0.035f, -0.13f, -0.05f, -0.06f);
            }
        }

        public static void Neck(M m, Build b)
        {
            m.At(0f, 0f, 0f);
            m.Loft(b.Under, 10, 2f, R(-0.1f, 0.075f, 0.075f), R(0f, 0.055f, 0.06f), R(0.09f, 0.06f, 0.065f));
            foreach (float s in new[] { -1f, 1f }) m.Rod(M.Chrome, V(s * 0.075f, -0.09f, -0.045f), V(s * 0.04f, 0.08f, -0.05f), 0.013f, 0.013f, 6);
        }

        public static void Shoulder(M m, Build b, float side)
        {
            float k = b.Arm;
            m.Mirror(side).At(0f, 0f, 0f);
            m.Rod(M.Steel, V(-0.06f, 0f, 0f), V(0.07f * k, 0f, 0f), 0.07f * k, 0.075f * k, 10);
            m.At(0.045f * k, 0.035f, 0f, 0f, 0f, -22f);
            switch (b.Pauldron)
            {
                case 1:   // a slab, squared off
                    m.Loft(b.Armour, 12, 4.5f, R(-0.12f, 0.09f * k, 0.125f * k, 0f, 0.03f), R(0f, 0.13f * k, 0.15f * k), R(0.08f, 0.115f * k, 0.13f * k), R(0.115f, 0.075f * k, 0.09f * k));
                    m.Cut(b.Trim, 0.17f * k, 0.12f, 0f, -0.05f * k, 0.03f, 0.05f * k, 0.03f, 0.04f * k, -0.075f, -0.04f * k, -0.075f);
                    break;
                case 2:   // a blade swept up and out
                    m.Loft(b.Armour, 8, 2.4f, R(-0.1f, 0.065f * k, 0.09f * k, 0f, 0.03f), R(0f, 0.095f * k, 0.11f * k), R(0.09f, 0.05f * k, 0.06f * k));
                    m.At(0.05f * k, 0.04f, 0.02f);
                    m.Cut(b.Trim, 0.035f, 0.18f, 0f, -0.09f, 0.03f, 0.03f, 0.075f, 0.17f, 0.2f, 0.1f, 0.03f, 0.03f, -0.05f);
                    break;
                case 3:   // a turbine housing
                    m.Loft(b.Armour, 12, 2f, R(-0.09f, 0.085f * k, 0.1f * k, 0f, 0.03f), R(0f, 0.12f * k, 0.125f * k), R(0.08f, 0.095f * k, 0.1f * k), R(0.11f, 0.05f * k, 0.055f * k));
                    m.At(0f, 0f, 0f);
                    m.Rod(b.Trim, V(0.12f * k, 0.02f, 0f), V(0.175f * k, 0.02f, 0f), 0.095f * k, 0.075f * k, 12);
                    m.Rod(M.Glow, V(0.172f * k, 0.02f, 0f), V(0.182f * k, 0.02f, 0f), 0.045f * k, 0.04f * k, 12);
                    break;
                case 4:   // three plates, one over the next
                    for (int i = 2; i >= 0; i--)
                    {
                        float y = 0.03f - i * 0.055f, g = 1f - i * 0.1f;
                        m.Loft(i == 1 ? b.Trim : b.Armour, 8, 2.8f, R(y - 0.05f, 0.125f * k * g, 0.145f * k * g, 0f, 0.012f * i), R(y + 0.03f, 0.1f * k * g, 0.12f * k * g), R(y + 0.065f, 0.05f * k * g, 0.07f * k * g));
                    }
                    m.At(0.045f * k, 0.1f, 0f);
                    m.Cut(b.Trim, 0.045f, 0.18f, 0f, -0.1f, -0.05f, -0.03f, 0.04f, 0.15f, 0.15f, 0.1f, -0.02f, 0.04f, -0.07f);
                    break;
                case 5:   // an ox yoke: a great dome with a ridge and two spikes (RSB-T38)
                    m.Loft(b.Armour, 10, 2.6f, R(-0.11f, 0.095f * k, 0.12f * k, 0f, 0.03f), R(-0.01f, 0.135f * k, 0.15f * k), R(0.08f, 0.115f * k, 0.12f * k), R(0.13f, 0.055f * k, 0.06f * k));
                    m.Loft(b.Trim, 10, 2.6f, R(-0.125f, 0.095f * k, 0.12f * k, 0f, 0.034f), R(-0.09f, 0.112f * k, 0.138f * k, 0f, 0.028f));
                    foreach (float z in new[] { -0.055f, 0.055f })
                    {
                        m.At(0f, 0f, 0f);
                        m.Rod(b.Trim, V(0.075f * k, 0.075f * k, z * k), V(0.14f * k, 0.15f * k, z * 1.25f * k), 0.04f * k, 0.03f * k, 8);
                        m.Rod(M.Chrome, V(0.138f * k, 0.147f * k, z * 1.25f * k), V(0.165f * k, 0.235f * k, z * 1.45f * k), 0.028f * k, 0.004f, 8);
                    }
                    break;
                case 6:   // folded wings: three long feathers standing up off the shoulder, raked back
                    m.Loft(b.Armour, 8, 2.4f, R(-0.09f, 0.065f * k, 0.09f * k, 0f, 0.025f), R(0f, 0.09f * k, 0.105f * k), R(0.075f, 0.05f * k, 0.06f * k));
                    for (int i = 2; i >= 0; i--)
                    {
                        float g = 1f - i * 0.2f;
                        m.At(0.02f + i * 0.036f, 0.03f - i * 0.012f, -0.035f + i * 0.06f, 24f + i * 11f, 12f, 6f - i * 13f);
                        m.Cut(i == 1 ? b.Trim : b.Armour, 0.022f, 0.16f, 0f, -0.045f, -0.02f, 0.055f, -0.02f, 0.085f, 0.15f * g, 0.075f, 0.42f * g, -0.01f, 0.24f * g);
                    }
                    m.At(0.02f, 0.03f, -0.062f, 24f, 12f, 6f);
                    m.Cut(M.Glow, 0.01f, 0.2f, 0f, 0.012f, 0.05f, 0.03f, 0.05f, 0.05f, 0.25f, 0.042f, 0.25f);
                    break;
                case 7:   // three weights on a post, with light between them
                    m.At(0.02f * k, 0f, 0f, 0f, 0f, -8f);
                    m.Rod(M.Steel, V(0f, -0.1f, 0f), V(0f, 0.15f, 0f), 0.05f * k, 0.035f * k, 10);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = -0.075f + i * 0.082f, r = (0.15f - i * 0.026f) * k;
                        m.Rod(i == 1 ? b.Trim : b.Armour, V(0f, y - 0.026f, 0f), V(0f, y + 0.026f, 0f), r, r * 0.88f, 14);
                        if (i < 2) m.Rod(M.Glow, V(0f, y + 0.024f, 0f), V(0f, y + 0.058f, 0f), r * 0.62f, r * 0.62f, 14);
                    }
                    break;
                case 8:   // a mantle: long plates hung down over the arm like a cloak
                    m.Loft(b.Armour, 8, 2.6f, R(-0.07f, 0.09f * k, 0.115f * k, 0f, 0.02f), R(0.015f, 0.105f * k, 0.12f * k), R(0.085f, 0.04f * k, 0.055f * k));
                    for (int i = 0; i < 3; i++)
                    {
                        float yaw = -34f - i * 52f, drop = i == 1 ? 0.4f : 0.32f;
                        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                        m.At(turn * V(0f, 0.03f, -0.115f * k) + V(0.02f, 0f, 0f), turn * Quaternion.Euler(-9f, 0f, 0f));
                        m.Cut(i == 1 ? b.Trim : b.Armour, 0.026f, 0.16f, 2f, -0.06f * k, 0.03f, 0.06f * k, 0.03f, 0.078f * k, -drop * 0.35f, 0.02f * k, -drop, -0.05f * k, -drop * 0.6f);
                    }
                    break;
                default:  // a smooth cap with a cut-back rim
                    m.Loft(b.Armour, 10, 2.5f, R(-0.1f, 0.085f * k, 0.105f * k, 0f, 0.025f), R(-0.02f, 0.115f * k, 0.13f * k), R(0.06f, 0.1f * k, 0.11f * k), R(0.11f, 0.045f * k, 0.055f * k));
                    m.Loft(b.Trim, 10, 2.5f, R(-0.115f, 0.085f * k, 0.105f * k, 0f, 0.03f), R(-0.085f, 0.1f * k, 0.12f * k, 0f, 0.022f));
                    break;
            }
            m.Mirror(1f);
        }

        /// <summary>The front of the upper arm: a full, round muscle under a plate, with the outer guard.</summary>
        public static void Bicep(M m, Build b, float side)
        {
            float k = b.Arm, h = b.Reach * 0.5f;
            m.Mirror(side).At(0f, 0f, 0f);
            m.Loft(b.Under, 10, 2.4f, R(-h, 0.034f * k, 0.03f * k, -0.012f * k), R(-h * 0.45f, 0.056f * k, 0.044f * k, -0.026f * k), R(h * 0.25f, 0.066f * k, 0.052f * k, -0.034f * k),
                   R(h * 0.75f, 0.054f * k, 0.042f * k, -0.022f * k), R(h, 0.04f * k, 0.034f * k, -0.012f * k));
            m.At(0f, 0f, -0.06f * k);
            m.Cut(M.Steel, 0.04f, 0.22f, 4f, -0.045f * k, h * 0.62f, 0.045f * k, h * 0.62f, 0.056f * k, h * 0.1f, 0.022f * k, -h * 0.7f, -0.022f * k, -h * 0.7f, -0.056f * k, h * 0.1f);
            m.At(0.05f * k, 0f, -0.006f * k, 0f, -90f);
            m.Cut(b.Armour, 0.04f, 0.22f, 4f, -0.05f * k, h * 0.7f, 0.05f * k, h * 0.7f, 0.055f * k, -h * 0.1f, 0f, -h * 0.85f, -0.055f * k, -h * 0.1f);
            m.Mirror(1f);
        }

        /// <summary>The back of the upper arm: a long horseshoe of muscle over a chrome ram.</summary>
        public static void Tricep(M m, Build b, float side)
        {
            float k = b.Arm, h = b.Reach * 0.5f;
            m.Mirror(side).At(0f, 0f, 0f);
            m.Loft(b.Under, 10, 2.4f, R(-h, 0.036f * k, 0.03f * k, 0.014f * k), R(-h * 0.3f, 0.05f * k, 0.036f * k, 0.03f * k), R(h * 0.45f, 0.06f * k, 0.044f * k, 0.036f * k), R(h, 0.042f * k, 0.034f * k, 0.016f * k));
            m.At(0f, 0f, 0.058f * k, 0f, 180f);
            m.CutPair(b.Trim, 0.032f, 0.22f, 4f, 0.007f, h * 0.7f, 0.045f * k, h * 0.6f, 0.054f * k, 0f, 0.034f * k, -h * 0.5f, 0.007f, -h * 0.1f);
            m.At(0f, 0f, 0f).Rod(M.Chrome, V(0f, -h * 0.95f, 0.05f * k), V(0f, h * 0.3f, 0.068f * k), 0.013f, 0.013f, 6);
            m.Mirror(1f);
        }

        // A plate's seat on the front (0) or back (180) of a limb.
        static Vector3 Seat(float yaw, float d) => new Vector3(0f, 0f, yaw == 0f ? -d : d);

        public static void Forearm(M m, Build b, float side)
        {
            float k = b.Arm, h = b.Reach * 0.5f;
            m.Mirror(side).At(0f, 0f, 0f);
            // The elbow: a round joint with a cap.
            m.Rod(M.Steel, V(-0.06f * k, -h, 0f), V(0.06f * k, -h, 0f), 0.055f * k, 0.055f * k, 10);
            m.Loft(b.Under, 10, 2f, R(-h, 0.045f * k, 0.045f * k), R(h, 0.045f * k, 0.045f * k));
            // The vambrace: broad behind the elbow, cut in at the wrist.
            m.Loft(b.Armour, 8, 2.8f, R(-h * 0.72f, 0.06f * k, 0.062f * k), R(-h * 0.35f, 0.09f * k, 0.09f * k), R(h * 0.35f, 0.077f * k, 0.077f * k), R(h * 0.78f, 0.058f * k, 0.058f * k));
            m.Loft(b.Trim, 8, 2.8f, R(h * 0.72f, 0.064f * k, 0.064f * k), R(h * 0.95f, 0.058f * k, 0.058f * k));
            // A fin along the outside, raked back past the elbow, with a lit seam either side of it.
            m.At(0f, 0f, 0.012f);
            m.Cut(b.Trim, 0.024f, 0.2f, 0f, 0.07f * k, h * 0.4f, 0.115f * k, -h * 0.25f, 0.135f * k, -h * 1.15f, 0.07f * k, -h * 0.6f);
            foreach (float yaw in new[] { 0f, 180f })
            {
                m.At(Seat(yaw, 0.078f * k), Quaternion.Euler(0f, yaw, 0f));
                m.Cut(M.Glow, 0.012f, 0.2f, 0f, -0.007f, h * 0.35f, 0.007f, h * 0.35f, 0.007f, -h * 0.35f, -0.007f, -h * 0.35f);
            }
            m.Mirror(1f);
        }

        /// <summary>A boxing gauntlet: a cuff, a back-of-hand shield, four finger blocks and a locked thumb.</summary>
        public static void Fist(M m, Build b, float side)
        {
            float k = b.Fist;
            m.Mirror(side).At(0f, 0f, 0f, 90f);   // loft along +Z; a section's depth is then its height, upside down
            m.Loft(b.Under, 10, 3f, R(-0.13f * k, 0.055f * k, 0.05f * k), R(-0.07f * k, 0.075f * k, 0.066f * k), R(0.03f * k, 0.094f * k, 0.078f * k), R(0.085f * k, 0.085f * k, 0.066f * k));
            m.Loft(b.Trim, 10, 3f, R(-0.135f * k, 0.066f * k, 0.06f * k), R(-0.1f * k, 0.078f * k, 0.07f * k), R(-0.08f * k, 0.072f * k, 0.064f * k));
            // Fingers: rolled into a flat striking face, each knuckle proud of the next joint.
            for (int i = 0; i < 4; i++)
            {
                float x = (-0.069f + i * 0.046f) * k, drop = (i == 0 || i == 3 ? 0.008f : 0f) * k;
                m.At(x, 0.022f * k - drop, 0.05f * k, 90f);
                m.Loft(b.Armour, 8, 4f, R(0f, 0.021f * k, 0.036f * k), R(0.052f * k - drop, 0.0215f * k, 0.036f * k), R(0.075f * k - drop, 0.015f * k, 0.024f * k));
                m.At(x, -0.042f * k, 0.045f * k, 90f);
                m.Loft(M.Steel, 8, 4f, R(0f, 0.02f * k, 0.028f * k), R(0.046f * k - drop, 0.02f * k, 0.026f * k), R(0.062f * k - drop, 0.014f * k, 0.017f * k));
            }
            // The shield over the back of the hand (up), with two lit vents.
            m.At(0f, 0.066f * k, -0.01f * k, 82f);
            m.Cut(b.Armour, 0.034f * k, 0.2f, 3f, -0.055f * k, -0.075f * k, 0.055f * k, -0.075f * k, 0.092f * k, 0.01f, 0.08f * k, 0.075f * k, -0.08f * k, 0.075f * k, -0.092f * k, 0.01f);
            m.At(0f, 0.097f * k, -0.014f * k, 82f);
            m.CutPair(M.Glow, 0.012f * k, 0.12f, 3f, 0.018f * k, 0.045f * k, 0.03f * k, 0.045f * k, 0.036f * k, -0.03f * k, 0.022f * k, -0.03f * k);
            // The thumb lies across the inside.
            m.At(-0.096f * k, -0.02f * k, -0.02f * k, 90f, 0f, -14f);
            m.Loft(b.Trim, 8, 3f, R(-0.03f * k, 0.022f * k, 0.032f * k), R(0.05f * k, 0.026f * k, 0.03f * k), R(0.1f * k, 0.016f * k, 0.02f * k));
            m.Mirror(1f);
        }

        public static void Thigh(M m, Build b, float side)
        {
            float k = b.Leg, h = b.Thigh * 0.5f;
            m.Mirror(side).At(0f, 0f, 0f);
            m.Loft(b.Under, 12, 2.4f, R(-h, 0.058f * k, 0.062f * k), R(-h * 0.4f, 0.075f * k, 0.082f * k), R(h * 0.45f, 0.095f * k, 0.105f * k), R(h, 0.075f * k, 0.085f * k));
            m.At(0f, 0f, -0.08f * k, 3f);
            m.Cut(b.Armour, 0.05f, 0.2f, 3f / k, -0.07f * k, h * 0.7f, 0.05f * k, h * 0.85f, 0.095f * k, h * 0.4f, 0.075f * k, -h * 0.35f, 0.04f * k, -h * 0.8f, -0.04f * k, -h * 0.8f, -0.07f * k, -h * 0.2f);
            m.At(0.08f * k, 0f, 0f, 0f, -90f);
            m.Cut(b.Trim, 0.035f, 0.22f, 3f, -0.05f * k, h * 0.55f, 0.05f * k, h * 0.55f, 0.06f * k, 0f, 0.02f, -h * 0.6f, -0.03f * k, -h * 0.45f);
            m.At(0f, 0f, 0f);
            m.Rod(M.Chrome, V(-0.02f, -h * 0.95f, 0.075f * k), V(-0.02f, h * 0.5f, 0.1f * k), 0.017f, 0.017f, 6);
            m.Mirror(1f);
        }

        public static void Shin(M m, Build b, float side)
        {
            float k = b.Leg, h = b.Shin * 0.5f;
            m.Mirror(side).At(0f, 0f, 0f);
            m.Loft(b.Under, 12, 2.4f, R(-h, 0.045f * k, 0.05f * k), R(-h * 0.3f, 0.06f * k, 0.075f * k, 0.012f), R(h * 0.35f, 0.075f * k, 0.092f * k, 0.018f), R(h, 0.055f * k, 0.06f * k));
            // The greave: one long blade down the shin.
            m.At(0f, 0f, -0.06f * k, -3f);
            m.Cut(b.Armour, 0.055f, 0.22f, 4f / k, -0.07f * k, h * 0.62f, 0f, h * 0.78f, 0.07f * k, h * 0.62f, 0.078f * k, h * 0.1f, 0.045f * k, -h * 0.85f, -0.045f * k, -h * 0.85f, -0.078f * k, h * 0.1f);
            m.At(0f, 0f, 0.085f * k, 0f, 180f);
            m.Cut(b.Trim, 0.035f, 0.25f, 4f, -0.045f * k, h * 0.5f, 0.045f * k, h * 0.5f, 0.055f * k, h * 0.1f, 0f, -h * 0.6f, -0.055f * k, h * 0.1f);
            m.Mirror(1f);
        }

        /// <summary>The knee: a drum between thigh and shin, capped at each end, behind a pointed kneecap.</summary>
        public static void Knee(M m, Build b, float side)
        {
            float k = b.Leg;
            m.Mirror(side).At(0f, 0f, 0f);
            m.Rod(M.Steel, V(-0.07f * k, 0f, 0f), V(0.07f * k, 0f, 0f), 0.06f * k, 0.06f * k, 12);
            foreach (float s in new[] { -1f, 1f }) m.Rod(M.Chrome, V(s * 0.066f * k, 0f, 0f), V(s * 0.086f * k, 0f, 0f), 0.042f * k, 0.032f * k, 10);
            m.At(0f, 0.005f, -0.05f * k);
            m.Cut(b.Trim, 0.055f, 0.3f, 3f, -0.045f * k, 0.065f * k, 0.045f * k, 0.065f * k, 0.066f * k, 0.005f, 0f, -0.085f * k, -0.066f * k, 0.005f);
            m.Mirror(1f);
        }

        /// <summary>The ankle: a ball in a yoke, with two short rams that hold the foot flat.</summary>
        public static void Ankle(M m, Build b, float side)
        {
            float k = b.Leg;
            m.Mirror(side).At(0f, 0f, 0f);
            m.Loft(M.Steel, 10, 2f, R(-0.045f * k, 0.026f * k, 0.028f * k), R(0f, 0.05f * k, 0.052f * k), R(0.045f * k, 0.036f * k, 0.038f * k), R(0.075f * k, 0.042f * k, 0.046f * k));
            m.Rod(b.Trim, V(-0.064f * k, 0f, 0f), V(0.064f * k, 0f, 0f), 0.03f * k, 0.03f * k, 10);
            foreach (float s in new[] { -1f, 1f }) m.Rod(M.Chrome, V(s * 0.036f * k, -0.03f, 0.05f * k), V(s * 0.03f * k, 0.11f, 0.055f * k), 0.011f, 0.011f, 6);
            m.Mirror(1f);
        }

        /// <summary>The foot, round the ankle joint 0.09 m off the canvas.</summary>
        public static void Foot(M m, Build b, float side)
        {
            float k = b.Leg;
            m.Mirror(side).At(0f, 0f, 0f);
            m.At(0f, 0f, 0f, -90f);   // loft toward the toe; a section's depth is its height
            // The sole, flat on the canvas: a square heel, a waist, and the broad ball of the foot.
            m.Loft(b.Under, 10, 4f, R(-0.115f, 0.05f * k, 0.016f, -0.074f), R(-0.05f, 0.056f * k, 0.018f, -0.072f), R(0.04f, 0.056f * k, 0.016f, -0.074f), R(0.13f, 0.08f * k, 0.016f, -0.074f), R(0.2f, 0.074f * k, 0.014f, -0.076f));
            // The boot: tall at the ankle, sloping down the instep.
            m.Loft(b.Armour, 10, 3f, R(-0.085f, 0.044f * k, 0.036f, -0.03f), R(-0.03f, 0.056f * k, 0.05f, -0.018f), R(0.05f, 0.06f * k, 0.04f, -0.03f), R(0.12f, 0.07f * k, 0.026f, -0.045f));
            m.Loft(b.Trim, 8, 3f, R(-0.13f, 0.034f * k, 0.026f, -0.05f), R(-0.08f, 0.05f * k, 0.04f, -0.036f));
            // Two armoured toes.
            foreach (float s in new[] { -1f, 1f })
            {
                m.At(s * 0.037f * k, 0f, 0f, -90f);
                m.Loft(b.Trim, 8, 3f, R(0.115f, 0.034f * k, 0.026f, -0.048f), R(0.17f, 0.034f * k, 0.022f, -0.054f), R(0.225f, 0.024f * k, 0.012f, -0.068f));
            }
            m.Mirror(1f);
        }

        public static void HeadShape(M m, Build b)
        {
            m.At(0f, 0f, 0f);
            switch (b.Head)
            {
                case Head.Contender:   // a fighter's headguard: open face, one straight visor
                    m.Loft(b.Under, 12, 2.4f, R(-0.14f, 0.05f, 0.06f, -0.03f), R(-0.07f, 0.085f, 0.1f, -0.01f), R(0.04f, 0.1f, 0.115f), R(0.11f, 0.075f, 0.09f), R(0.14f, 0.03f, 0.04f));
                    m.At(0f, 0f, -0.095f);
                    m.Cut(b.Armour, 0.05f, 0.2f, 4f, -0.085f, 0.055f, -0.05f, 0.125f, 0.05f, 0.125f, 0.085f, 0.055f, 0.03f, 0.036f, -0.03f, 0.036f);
                    m.CutPair(b.Armour, 0.045f, 0.2f, 4f, 0.1f, 0.01f, 0.095f, -0.07f, 0.045f, -0.135f, 0.02f, -0.12f, 0.035f, -0.045f, 0.06f, -0.01f);
                    m.At(0f, 0.018f, -0.105f);
                    m.Cut(M.Glow, 0.02f, 0.15f, 4f, -0.082f, 0.016f, 0f, 0.008f, 0.082f, 0.016f, 0.078f, -0.012f, 0f, -0.018f, -0.078f, -0.012f);
                    foreach (float s in new[] { -1f, 1f }) m.At(0f, 0f, 0f).Rod(b.Trim, V(s * 0.09f, 0f, 0.01f), V(s * 0.125f, 0f, 0.01f), 0.05f, 0.038f, 10);
                    break;
                case Head.Furnace:   // low and wide, all brow and glowing grille
                    m.Loft(b.Under, 12, 3f, R(-0.13f, 0.09f, 0.09f, -0.03f), R(-0.05f, 0.125f, 0.125f, -0.01f), R(0.05f, 0.12f, 0.125f), R(0.1f, 0.075f, 0.085f));
                    m.At(0f, 0.045f, -0.095f, -10f);
                    m.Cut(b.Armour, 0.075f, 0.18f, 2.5f, -0.13f, 0.02f, -0.075f, 0.075f, 0.075f, 0.075f, 0.13f, 0.02f, 0.05f, -0.018f, 0f, -0.034f, -0.05f, -0.018f);
                    m.At(0f, 0f, -0.115f);
                    m.CutPair(M.Glow, 0.02f, 0.15f, 2.5f, 0.03f, -0.004f, 0.095f, 0.026f, 0.092f, 0.002f, 0.04f, -0.022f);
                    m.At(0f, 0f, -0.105f);
                    m.CutPair(b.Trim, 0.055f, 0.2f, 2.5f, 0.13f, -0.01f, 0.115f, -0.095f, 0.065f, -0.145f, 0.055f, -0.05f);
                    for (int i = 0; i < 3; i++) m.Cut(M.Glow, 0.028f, 0.1f, 1f, -0.048f, -0.05f - i * 0.028f, 0.048f, -0.05f - i * 0.028f, 0.044f, -0.064f - i * 0.028f, -0.044f, -0.064f - i * 0.028f);
                    foreach (float s in new[] { -1f, 1f }) m.At(0f, 0f, 0f).Rod(M.Steel, V(s * 0.09f, 0.03f, 0.08f), V(s * 0.12f, 0.17f, 0.13f), 0.034f, 0.026f, 8);
                    break;
                case Head.Blade:   // narrow, raked back into a crest
                    m.Loft(b.Under, 10, 2.4f, R(-0.17f, 0.03f, 0.04f, -0.05f), R(-0.08f, 0.065f, 0.09f, -0.02f), R(0.03f, 0.08f, 0.11f), R(0.12f, 0.055f, 0.09f, 0.03f), R(0.17f, 0.025f, 0.05f, 0.06f));
                    m.At(0f, 0f, -0.09f, -4f);
                    m.CutPair(b.Armour, 0.05f, 0.18f, 6f, 0.004f, -0.175f, 0.004f, -0.005f, 0.075f, 0.045f, 0.085f, -0.03f, 0.05f, -0.12f);
                    m.CutPair(b.Armour, 0.05f, 0.18f, 6f, 0.004f, 0.018f, 0.004f, 0.16f, 0.05f, 0.14f, 0.08f, 0.07f);
                    m.At(0f, 0f, -0.112f, -4f);
                    m.CutPair(M.Glow, 0.018f, 0.15f, 6f, 0.012f, -0.004f, 0.074f, 0.056f, 0.076f, 0.034f, 0.02f, -0.02f);
                    m.At(0f, 0.02f, 0.02f, 0f, 90f);   // the crest stands on the centre line: its x runs front to back
                    m.Cut(b.Trim, 0.024f, 0.15f, 0f, 0.1f, 0.12f, 0.02f, 0.19f, -0.18f, 0.29f, -0.11f, 0.1f, -0.1f, 0f);
                    break;
                case Head.Racer:   // a smooth helmet with a wrapped visor and swept ears
                    m.Loft(b.Armour, 14, 2.1f, R(-0.14f, 0.055f, 0.07f, -0.03f), R(-0.08f, 0.09f, 0.11f, -0.015f), R(0.02f, 0.112f, 0.13f), R(0.1f, 0.09f, 0.11f, 0.01f), R(0.15f, 0.035f, 0.05f, 0.02f));
                    m.At(0f, 0.012f, -0.115f);
                    m.Cut(M.Frame, 0.028f, 0.12f, 4.5f, -0.1f, 0.05f, 0f, 0.035f, 0.1f, 0.05f, 0.088f, -0.028f, 0.03f, -0.045f, 0f, -0.1f, -0.03f, -0.045f, -0.088f, -0.028f);
                    m.At(0f, 0.016f, -0.138f);
                    m.Cut(M.Glow, 0.014f, 0.12f, 4.5f, -0.088f, 0.03f, 0f, 0.012f, 0.088f, 0.03f, 0.084f, 0.008f, 0f, -0.016f, -0.084f, 0.008f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        m.Mirror(s).At(0.112f, 0.01f, 0.03f, 0f, 78f, 0f);
                        m.Cut(b.Trim, 0.026f, 0.2f, 0f, 0.07f, 0.02f, 0.02f, 0.055f, -0.17f, 0.15f, -0.08f, 0.01f, 0.02f, -0.05f);
                        m.Mirror(1f);
                    }
                    break;
                case Head.Siege:   // a bunker: what the face plate hides
                    m.Loft(b.Under, 12, 3.4f, R(-0.13f, 0.08f, 0.09f, -0.02f), R(-0.04f, 0.115f, 0.12f), R(0.07f, 0.11f, 0.115f), R(0.12f, 0.07f, 0.075f));
                    m.At(0f, 0.075f, -0.07f, -18f);
                    m.Cut(b.Armour, 0.06f, 0.2f, 2f, -0.115f, -0.01f, -0.08f, 0.06f, 0.08f, 0.06f, 0.115f, -0.01f);
                    m.At(0f, 0f, -0.112f);
                    m.CutPair(M.Glow, 0.022f, 0.2f, 2f, 0.022f, -0.012f, 0.03f, 0.022f, 0.08f, 0.028f, 0.076f, -0.006f);
                    m.CutPair(M.Steel, 0.03f, 0.2f, 2f, 0.012f, -0.04f, 0.09f, -0.03f, 0.07f, -0.11f, 0.012f, -0.125f);
                    foreach (float s in new[] { -1f, 1f }) m.At(0f, 0f, 0f).Rod(b.Trim, V(s * 0.1f, 0.01f, 0.01f), V(s * 0.15f, 0.01f, 0.01f), 0.06f, 0.05f, 8);
                    break;
                case Head.Horned:   // a long bull's mask under a pair of horns (RSB-T38)
                    m.Loft(b.Under, 12, 2.6f, R(-0.13f, 0.055f, 0.07f, -0.07f), R(-0.05f, 0.09f, 0.115f, -0.03f), R(0.05f, 0.115f, 0.12f), R(0.11f, 0.08f, 0.09f, 0.01f));
                    m.At(0f, 0f, -0.115f, 6f);
                    m.Cut(b.Armour, 0.06f, 0.2f, 3.5f, -0.062f, 0.105f, 0.062f, 0.105f, 0.045f, 0.01f, 0.062f, -0.1f, 0.04f, -0.175f, -0.04f, -0.175f, -0.062f, -0.1f, -0.045f, 0.01f);
                    m.CutPair(b.Armour, 0.07f, 0.2f, 3f, 0.05f, 0.11f, 0.125f, 0.085f, 0.135f, 0.045f, 0.052f, 0.02f);
                    m.CutPair(b.Trim, 0.04f, 0.2f, 3f, 0.075f, -0.03f, 0.125f, -0.005f, 0.115f, -0.08f, 0.07f, -0.13f);
                    m.At(0f, 0f, -0.12f, 6f);
                    m.CutPair(M.Glow, 0.03f, 0.15f, 3f, 0.05f, 0.0f, 0.118f, 0.036f, 0.112f, 0.008f, 0.06f, -0.022f);
                    m.At(0f, 0f, -0.178f, 6f);
                    m.CutPair(M.Glow, 0.012f, 0.2f, 0f, 0.012f, -0.125f, 0.034f, -0.112f, 0.034f, -0.13f, 0.018f, -0.148f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        m.Mirror(s).At(0f, 0f, 0f);
                        m.Rod(M.Steel, V(0.07f, 0.08f, 0.01f), V(0.135f, 0.09f, 0.01f), 0.05f, 0.05f, 10);
                        m.Rod(b.Trim, V(0.13f, 0.09f, 0.01f), V(0.215f, 0.1f, -0.015f), 0.044f, 0.036f, 10);
                        m.Rod(b.Trim, V(0.21f, 0.098f, -0.013f), V(0.27f, 0.16f, -0.06f), 0.036f, 0.026f, 10);
                        m.Rod(M.Chrome, V(0.268f, 0.156f, -0.058f), V(0.272f, 0.27f, -0.115f), 0.026f, 0.003f, 10);
                    }
                    break;
                case Head.Raptor:   // a bird of prey: a hooked beak under a flared brow, feathers swept behind
                    m.Loft(b.Under, 12, 2.3f, R(-0.14f, 0.045f, 0.055f, -0.02f), R(-0.06f, 0.075f, 0.095f), R(0.03f, 0.09f, 0.115f, 0.01f), R(0.1f, 0.065f, 0.09f, 0.03f), R(0.13f, 0.025f, 0.04f, 0.04f));
                    m.At(0f, 0.005f, -0.1f, 90f);   // the beak: a loft run forward (-Z) and down to a hook; a section's depth is its height
                    m.Loft(b.Trim, 8, 2.2f, R(-0.02f, 0.052f, 0.06f, 0.01f), R(-0.07f, 0.04f, 0.052f, 0.022f), R(-0.12f, 0.022f, 0.036f, 0.045f), R(-0.145f, 0.006f, 0.014f, 0.085f));
                    m.At(0f, 0.02f, -0.095f, -8f);
                    m.CutPair(b.Armour, 0.06f, 0.2f, 5f, 0.004f, 0.045f, 0.004f, 0.12f, 0.05f, 0.13f, 0.15f, 0.15f, 0.108f, 0.07f, 0.05f, 0.03f);
                    m.CutPair(b.Armour, 0.045f, 0.2f, 5f, 0.055f, -0.02f, 0.1f, 0.005f, 0.108f, -0.06f, 0.06f, -0.15f, 0.035f, -0.11f);
                    m.At(0f, 0.02f, -0.115f, -4f);
                    m.CutPair(M.Glow, 0.02f, 0.18f, 5f, 0.05f, 0.004f, 0.06f, 0.03f, 0.112f, 0.056f, 0.1f, 0.012f, 0.066f, -0.008f);
                    foreach (float s in new[] { -1f, 1f })
                        for (int i = 0; i < 2; i++)
                        {
                            m.Mirror(s).At(0.055f + i * 0.03f, 0.075f - i * 0.055f, 0.05f, 0f, 70f, 6f + i * 16f);
                            m.Cut(i == 0 ? b.Trim : b.Armour, 0.022f, 0.18f, 0f, 0.06f, 0f, 0.02f, 0.05f, -0.23f, 0.12f - i * 0.05f, -0.06f, -0.01f);
                        }
                    break;
                case Head.Fork:   // a tuning fork: a smooth wedge of a mask between two upright tines, four beats of light for eyes
                    m.Loft(b.Under, 10, 2.8f, R(-0.15f, 0.045f, 0.055f, -0.03f), R(-0.06f, 0.082f, 0.1f, -0.01f), R(0.04f, 0.088f, 0.11f), R(0.1f, 0.066f, 0.085f, 0.01f), R(0.12f, 0.04f, 0.055f, 0.015f));
                    m.At(0f, 0f, -0.095f, -3f);
                    m.CutPair(b.Armour, 0.055f, 0.16f, 5f, 0.003f, -0.16f, 0.003f, 0.002f, 0.092f, 0.002f, 0.096f, -0.05f, 0.05f, -0.14f);
                    m.At(0f, 0f, -0.09f, -14f);
                    m.CutPair(b.Armour, 0.06f, 0.16f, 5f, 0.003f, 0.05f, 0.003f, 0.12f, 0.055f, 0.112f, 0.092f, 0.05f);
                    m.At(0f, 0.026f, -0.112f, -5f);
                    m.CutPair(M.Glow, 0.02f, 0.12f, 5f, 0.006f, -0.013f, 0.006f, 0.013f, 0.04f, 0.015f, 0.044f, -0.013f);
                    m.CutPair(M.Glow, 0.02f, 0.12f, 5f, 0.05f, -0.013f, 0.047f, 0.015f, 0.084f, 0.017f, 0.09f, -0.013f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        m.Mirror(s).At(0f, 0f, 0f);
                        m.Loft(b.Trim, 8, 4f, R(-0.075f, 0.018f, 0.03f, 0.01f, 0.1f), R(-0.02f, 0.026f, 0.05f, 0.01f, 0.114f), R(0.09f, 0.025f, 0.046f, 0.02f, 0.126f), R(0.225f, 0.024f, 0.04f, 0.05f, 0.13f), R(0.24f, 0.016f, 0.03f, 0.054f, 0.13f));
                        m.At(0.127f, 0.14f, -0.013f, 12f);
                        m.Cut(M.Glow, 0.014f, 0.2f, 0f, -0.007f, -0.06f, 0.007f, -0.06f, 0.007f, 0.065f, -0.007f, 0.065f);
                    }
                    break;
                case Head.Cowl:   // a hood drawn forward over a face that's only two slits
                    m.Loft(M.Frame, 10, 2.2f, R(-0.16f, 0.04f, 0.05f, -0.03f), R(-0.06f, 0.07f, 0.085f, -0.02f), R(0.05f, 0.075f, 0.085f, -0.01f), R(0.12f, 0.04f, 0.05f));
                    m.Loft(b.Armour, 10, 2.2f, R(-0.14f, 0.08f, 0.06f, 0.06f), R(-0.04f, 0.122f, 0.095f, 0.045f), R(0.07f, 0.118f, 0.1f, 0.04f), R(0.16f, 0.07f, 0.08f, 0.05f), R(0.215f, 0.02f, 0.05f, 0.09f));
                    m.At(0f, 0f, -0.115f, -9f);
                    m.CutPair(b.Armour, 0.055f, 0.14f, 6f, 0f, 0.225f, 0f, 0.105f, 0.062f, 0.045f, 0.128f, 0.03f, 0.108f, 0.125f, 0.05f, 0.19f);
                    m.At(0f, 0f, -0.1f, 3f);
                    m.CutPair(b.Trim, 0.05f, 0.16f, 6f, 0.062f, 0.04f, 0.072f, -0.04f, 0.03f, -0.17f, 0.085f, -0.15f, 0.132f, -0.02f, 0.128f, 0.028f);
                    m.At(0f, 0f, -0.098f);
                    m.CutPair(M.Glow, 0.016f, 0.16f, 5f, 0.012f, -0.012f, 0.056f, 0.022f, 0.06f, 0.004f, 0.022f, -0.028f);
                    break;
                default:   // Crown: a mask under a rank of blades
                    m.Loft(b.Under, 12, 2.4f, R(-0.16f, 0.04f, 0.05f, -0.04f), R(-0.07f, 0.082f, 0.1f, -0.015f), R(0.04f, 0.095f, 0.115f), R(0.12f, 0.07f, 0.09f), R(0.15f, 0.03f, 0.04f));
                    m.At(0f, 0f, -0.095f, -3f);
                    m.CutPair(b.Armour, 0.05f, 0.18f, 5f, 0.005f, -0.165f, 0.005f, -0.02f, 0.035f, -0.012f, 0.092f, 0.02f, 0.1f, -0.05f, 0.06f, -0.13f);
                    m.Cut(b.Armour, 0.062f, 0.2f, 4f, -0.095f, 0.055f, -0.055f, 0.115f, 0f, 0.135f, 0.055f, 0.115f, 0.095f, 0.055f, 0f, 0.012f);
                    m.At(0f, 0f, -0.118f, -3f);
                    m.CutPair(M.Glow, 0.018f, 0.15f, 5f, 0.014f, 0.002f, 0.09f, 0.044f, 0.086f, 0.02f, 0.034f, -0.008f);
                    // Three blades raked back over the skull: a tall one down the middle, a shorter one off each temple.
                    m.At(0f, 0.05f, 0.02f, 0f, 90f);
                    m.Cut(b.Trim, 0.03f, 0.15f, 0f, 0.115f, 0.06f, 0.05f, 0.15f, -0.2f, 0.27f, -0.12f, 0.08f, -0.08f, 0f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        m.Mirror(s).At(0.088f, 0.05f, 0.02f, 0f, 78f, 14f);
                        m.Cut(b.Trim, 0.028f, 0.18f, 0f, 0.085f, 0.005f, 0.03f, 0.075f, -0.19f, 0.19f, -0.1f, 0.03f, -0.03f, -0.045f);
                    }
                    break;
            }
            m.Mirror(1f);
        }

        /// <summary>The siege fighter's face plate, which body blows crack off: a wedge with a sight slit.</summary>
        public static void FacePlate(M m)
        {
            m.At(0f, -0.01f, -0.15f, -4f);
            m.CutPair(M.Chrome, 0.07f, 0.16f, 3.2f, 0.004f, -0.17f, 0.004f, 0.012f, 0.13f, 0.03f, 0.145f, -0.04f, 0.09f, -0.14f);
            m.CutPair(M.Chrome, 0.07f, 0.16f, 3.2f, 0.004f, 0.03f, 0.004f, 0.15f, 0.085f, 0.14f, 0.14f, 0.085f, 0.13f, 0.048f);
        }
    }
}
