using UnityEngine;
using M = ScrapFighter.MetalBuilder;

namespace ScrapFighter
{
    /// <summary>
    /// The pilot's own arms (RSB-T26). They fill the bottom of the view a hand's width from the camera, so they carry far
    /// more detail than an opponent's: every finger is three armoured joints rolled into a fist, with domed knuckles, a
    /// thumb locked across the front, tendon rods over the back of the hand, a jointed wrist and a layered forearm.
    /// A fist drives along +Z with the back of the hand up and the thumb on the inside; the forearm runs up +Y to the wrist.
    /// </summary>
    public static class Gauntlet
    {
        static readonly Color32 Dark = new Color32(58, 0, 120, 255);
        static readonly Color32 StockShell = new Color32(132, 0, 220, 255), StockEdge = new Color32(190, 0, 255, 255), StockInner = new Color32(88, 0, 180, 255);
        static Color32 Shell = StockShell, Edge = StockEdge, Inner = StockInner;     // the paint for the piece being built

        /// <summary>The next pieces come off this fighter (RSB-T34): its armour and trim, as dark as the pilot's own are against RIVET's. Null is the stock paint.</summary>
        public static void Paint(Build donor)
        {
            Shell = StockShell;
            Edge = StockEdge;
            Inner = StockInner;
            if (donor == null) return;
            byte B(float v) => (byte)Mathf.Clamp(v, 0f, 255f);
            Shell = new Color32(B(donor.Armour.r * 0.71f), 0, B(donor.Armour.b * 1.22f), 255);
            Edge = new Color32(B(donor.Trim.r * 0.84f), 0, B(donor.Trim.b * 1.08f), 255);
            Inner = new Color32(B(Shell.r * 0.67f), 0, B(Shell.b * 0.82f), 255);
        }

        static Ring R(float y, float x, float z, float oz = 0f, float ox = 0f) => new Ring(y, x, z, oz, ox);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>A finger joint: a chamfered block from one point to the next, thick across the hand by w and through it by h.</summary>
        static void Joint(M m, Color32 mat, float x, float y0, float z0, float y1, float z1, float w, float h, float tip = 0.82f)
        {
            float dy = y1 - y0, dz = z1 - z0, len = Mathf.Sqrt(dy * dy + dz * dz);
            m.At(new Vector3(x, y0, z0), Quaternion.LookRotation(Vector3.Cross(Vector3.right, V(0f, dy, dz)), V(0f, dy, dz)));
            m.Loft(mat, 8, 3.4f, R(0f, w * 0.8f, h * 0.8f), R(len * 0.16f, w, h), R(len * 0.8f, w * 0.96f, h * 0.94f), R(len, w * tip, h * tip * 0.85f));
        }

        public static void Fist(M m, float side)
        {
            m.Mirror(side);
            // The hand under the armour.
            m.At(0f, 0f, 0f, 90f);
            m.Loft(Dark, 10, 3.2f, R(-0.085f, 0.05f, 0.04f), R(-0.04f, 0.074f, 0.046f), R(0.05f, 0.09f, 0.05f), R(0.085f, 0.084f, 0.044f));

            for (int i = 0; i < 4; i++)
            {
                // From the thumb side outward: the middle finger stands proudest, the little finger is shortest.
                float x = -0.069f + i * 0.046f, big = i == 3 ? 0.88f : i == 1 ? 1.05f : 1f, front = 0.108f * (i == 3 ? 0.94f : i == 1 ? 1.03f : 1f);
                float w = 0.0208f * (i == 3 ? 0.94f : 1f);
                // Knuckle: a dome in a socket at the end of its tendon.
                m.At(x, 0.05f, 0.072f);
                m.Rod(Dark, V(-w * 0.8f, 0f, 0f), V(w * 0.8f, 0f, 0f), 0.019f * big, 0.019f * big, 10);
                m.At(x, 0.056f, 0.078f, 38f);
                m.Loft(Edge, 8, 2.6f, R(-0.004f, w * 0.9f, 0.027f * big), R(0.014f, w * 0.78f, 0.021f * big), R(0.024f * big, w * 0.42f, 0.011f * big));
                // Down the striking face, back under the palm, and tucked in.
                Joint(m, Shell, x, 0.046f, front - 0.012f, -0.024f * big, front, w, 0.02f);
                m.At(x, -0.032f * big, front - 0.004f);
                m.Rod(Inner, V(-w * 0.9f, 0f, 0f), V(w * 0.9f, 0f, 0f), 0.017f, 0.017f, 8);
                Joint(m, Shell, x, -0.044f * big, front + 0.004f, -0.054f * big, 0.05f, w * 0.96f, 0.018f);
                Joint(m, Inner, x, -0.05f * big, 0.046f, -0.026f, 0.012f, w * 0.88f, 0.015f);
                // The tendon: a chrome rod from the wrist to the knuckle.
                m.At(0f, 0f, 0f);
                m.Rod(M.Chrome, V(x * 0.55f, 0.05f, -0.07f), V(x, 0.062f, 0.055f), 0.0055f, 0.0055f, 6);
            }

            // Over the back of the hand: two lames overlapping toward the wrist, clear of the knuckles.
            m.At(0f, 0.052f, 0.012f, 84f);
            m.Cut(Shell, 0.024f, 0.2f, 2.4f, -0.064f, -0.03f, 0f, -0.044f, 0.064f, -0.03f, 0.082f, 0.034f, 0.03f, 0.026f, 0f, 0.036f, -0.03f, 0.026f, -0.082f, 0.034f);
            m.At(0f, 0.052f, -0.036f, 80f);
            m.Cut(Edge, 0.026f, 0.22f, 2.6f, -0.046f, -0.036f, 0.046f, -0.036f, 0.066f, 0.014f, 0f, 0.034f, -0.066f, 0.014f);
            m.At(0f, 0.077f, 0.012f, 84f);
            m.Cut(M.Glow, 0.006f, 0.2f, 0f, -0.007f, -0.014f, 0.007f, -0.014f, 0.004f, 0.026f, -0.004f, 0.026f);
            // The outer edge of the hand.
            m.At(0.084f, 0.004f, 0.01f, 0f, -90f);
            m.Cut(Shell, 0.018f, 0.22f, 2f, -0.055f, 0.022f, 0.045f, 0.034f, 0.055f, -0.02f, -0.04f, -0.024f);

            // The thumb: a ball at the root, and two joints locked down across the first two fingers.
            m.At(-0.078f, -0.012f, -0.02f, 90f);
            m.Loft(Inner, 10, 2f, R(-0.032f, 0.012f, 0.014f), R(0f, 0.029f, 0.031f), R(0.032f, 0.018f, 0.02f));
            m.At(-0.094f, -0.016f, 0f, 84f, 0f, -4f);
            m.Loft(Shell, 8, 3f, R(-0.02f, 0.016f, 0.02f), R(0.006f, 0.024f, 0.028f), R(0.056f, 0.021f, 0.025f), R(0.07f, 0.015f, 0.018f));
            m.At(-0.098f, -0.022f, 0.076f);
            m.Rod(Inner, V(0f, -0.02f, 0f), V(0f, 0.02f, 0f), 0.017f, 0.017f, 8);
            m.At(-0.094f, -0.024f, 0.082f, 90f, 38f);
            m.Loft(Edge, 8, 3f, R(0f, 0.017f, 0.021f), R(0.012f, 0.0205f, 0.0245f), R(0.044f, 0.018f, 0.021f), R(0.062f, 0.009f, 0.011f));

            // The wrist: a dark ball joint in a bright cuff, braced by two rams.
            m.At(0f, 0f, 0f, 90f);
            m.Loft(Edge, 12, 2.6f, R(-0.1f, 0.05f, 0.043f), R(-0.092f, 0.058f, 0.05f), R(-0.074f, 0.06f, 0.052f), R(-0.066f, 0.052f, 0.044f));
            m.Loft(Dark, 10, 2f, R(-0.17f, 0.036f, 0.034f), R(-0.13f, 0.042f, 0.04f), R(-0.095f, 0.04f, 0.036f));
            m.At(0f, 0f, 0f);
            foreach (float s in new[] { -1f, 1f }) m.Rod(M.Chrome, V(s * 0.04f, 0.028f, -0.17f), V(s * 0.044f, 0.034f, -0.075f), 0.008f, 0.008f, 6);
            m.Mirror(1f);
        }

        /// <summary>The forearm, half its length either side of the middle: a boxer's taper in two split shells round a lit channel.</summary>
        public static void Forearm(M m, float side, float length)
        {
            float h = length * 0.5f;
            m.Mirror(side).At(0f, 0f, 0f);
            m.Loft(Dark, 12, 2.2f, R(-h, 0.034f, 0.034f), R(-h * 0.5f, 0.05f, 0.048f), R(h * 0.2f, 0.045f, 0.042f), R(h * 0.9f, 0.03f, 0.028f));
            m.Rod(Inner, V(-0.05f, -h, 0f), V(0.05f, -h, 0f), 0.04f, 0.04f, 12);
            // Wrist end: two stepped collars.
            m.Loft(Edge, 12, 2.4f, R(h * 0.8f, 0.038f, 0.036f), R(h * 0.84f, 0.043f, 0.041f), R(h * 0.92f, 0.041f, 0.039f), R(h * 0.95f, 0.035f, 0.033f));
            m.Loft(Inner, 12, 2.4f, R(h * 0.66f, 0.039f, 0.037f), R(h * 0.72f, 0.043f, 0.04f), R(h * 0.8f, 0.037f, 0.035f));
            // Four long shells round the arm; the gaps between them are the dark frame.
            for (int i = 0; i < 4; i++)
            {
                float yaw = 45f + i * 90f;
                m.At(Quaternion.Euler(0f, yaw, 0f) * V(0f, 0f, -0.041f), Quaternion.Euler(0f, yaw, 0f));
                Color32 paint = i % 2 == 0 ? Shell : Inner;
                m.Cut(paint, 0.026f, 0.22f, 7f, -0.029f, -h * 0.5f, 0f, -h * 0.68f, 0.029f, -h * 0.5f, 0.033f, -h * 0.16f, 0.021f, h * 0.56f, 0f, h * 0.68f, -0.021f, h * 0.56f, -0.033f, -h * 0.16f);
            }
            // The guard: a long blade down the outside that sweeps back past the elbow.
            m.At(0.05f, 0f, 0f, 0f, -90f);
            m.Cut(Edge, 0.026f, 0.24f, 4f, -0.012f, h * 0.5f, 0.012f, h * 0.5f, 0.028f, -h * 0.35f, 0.014f, -h * 0.9f, 0f, -h * 1.2f, -0.014f, -h * 0.9f, -0.028f, -h * 0.35f);
            // Light along the top and the inside.
            foreach (float yaw in new[] { 0f, 90f, 180f })
            {
                m.At(Quaternion.Euler(0f, yaw, 0f) * V(0f, 0f, -0.05f), Quaternion.Euler(0f, yaw, 0f));
                m.Cut(M.Glow, 0.006f, 0.2f, 0f, -0.0035f, -h * 0.3f, 0.0035f, -h * 0.3f, 0.0035f, h * 0.42f, -0.0035f, h * 0.42f);
            }
            m.Mirror(1f);
        }

        /// <summary>The upper arm, half its length either side of the middle, up +Y to the elbow: a biceps and triceps in two shells, a shoulder ball and the elbow's drum (RSB-T77).</summary>
        public static void UpperArm(M m, float side, float length)
        {
            float h = length * 0.5f;
            m.Mirror(side).At(0f, 0f, 0f);
            m.Loft(Dark, 12, 2.2f, R(-h, 0.05f, 0.05f), R(-h * 0.4f, 0.058f, 0.06f), R(h * 0.3f, 0.05f, 0.052f), R(h, 0.036f, 0.036f));
            m.Loft(Shell, 12, 2.2f, R(-h - 0.05f, 0.03f, 0.03f), R(-h - 0.02f, 0.072f, 0.072f), R(-h * 0.75f, 0.082f, 0.08f), R(-h * 0.5f, 0.066f, 0.066f));
            foreach (float yaw in new[] { 0f, 180f })
            {
                m.At(Quaternion.Euler(0f, yaw, 0f) * V(0f, 0f, -0.056f), Quaternion.Euler(0f, yaw, 0f));
                m.Cut(yaw > 0f ? Inner : Shell, 0.03f, 0.22f, 7f, -0.036f, -h * 0.4f, 0.036f, -h * 0.4f, 0.046f, 0f, 0.028f, h * 0.68f, -0.028f, h * 0.68f, -0.046f, 0f);
            }
            m.At(0.058f, 0f, 0f, 0f, -90f);
            m.Cut(Edge, 0.02f, 0.24f, 4f, -0.024f, -h * 0.34f, 0.024f, -h * 0.34f, 0.018f, h * 0.55f, -0.018f, h * 0.55f);
            // The elbow: a drum on the hinge between two bright caps.
            m.At(0f, 0f, 0f);
            m.Rod(Inner, V(-0.048f, h, 0f), V(0.048f, h, 0f), 0.05f, 0.05f, 14);
            foreach (float s in new[] { -1f, 1f }) m.Rod(M.Chrome, V(s * 0.047f, h, 0f), V(s * 0.062f, h, 0f), 0.034f, 0.026f, 12);
            m.Mirror(1f);
        }
    }
}
