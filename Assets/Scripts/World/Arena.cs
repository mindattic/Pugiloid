using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// The wireframe ring (RSB-T2): a gridded canvas, three ropes on posts, a lighting truss overhead and tiers of
    /// crowd silhouettes behind. It's all real 3D, so dodging and ducking move the near ropes against the far crowd -
    /// the parallax does the work a stereo display would. The crowd rows bounce harder as the bout heats up.
    /// </summary>
    public sealed class Arena : MonoBehaviour
    {
        const float HalfW = 3.2f, Near = -3.6f, Far = 2.9f;
        Transform[] crowdRows;
        float excitement;

        void Awake()
        {
            var floor = new ShapeBuilder();
            for (float x = -HalfW; x <= HalfW + 0.01f; x += 0.8f) floor.Line(new Vector3(x, 0f, Near), new Vector3(x, 0f, Far), 1);
            for (float z = Near; z <= Far + 0.01f; z += 0.8f) floor.Line(new Vector3(-HalfW, 0f, z), new Vector3(HalfW, 0f, z), 1);
            // The apron: the ring's edge drops to the arena floor.
            floor.Line(new Vector3(-HalfW, 0f, Far), new Vector3(HalfW, 0f, Far), 2);
            floor.Line(new Vector3(-HalfW, 0f, Far), new Vector3(-HalfW - 0.4f, -0.6f, Far + 0.4f), 1);
            floor.Line(new Vector3(HalfW, 0f, Far), new Vector3(HalfW + 0.4f, -0.6f, Far + 0.4f), 1);
            floor.Line(new Vector3(-HalfW - 0.4f, -0.6f, Far + 0.4f), new Vector3(HalfW + 0.4f, -0.6f, Far + 0.4f), 1);
            floor.Make("Canvas", transform);

            var ropes = new ShapeBuilder();
            Vector3[] posts = { new Vector3(-HalfW, 0, Far), new Vector3(HalfW, 0, Far), new Vector3(HalfW, 0, Near), new Vector3(-HalfW, 0, Near) };
            foreach (Vector3 p in posts)
            {
                ropes.Box(p + Vector3.up * 0.75f, new Vector3(0.14f, 1.5f, 0.14f), 1, 2);
                ropes.Box(p + Vector3.up * 1.55f, new Vector3(0.2f, 0.1f, 0.2f), 2, 3);
            }
            float[] heights = { 0.5f, 0.88f, 1.26f };
            for (int i = 0; i < 4; i++)
            {
                if (i == 3) continue;   // no rope across the camera's own side
                Vector3 a = posts[i], b = posts[(i + 1) % 4];
                foreach (float h in heights)
                {
                    // A little sag in the middle, in a few straight pieces.
                    const int pieces = 6;
                    for (int k = 0; k < pieces; k++)
                    {
                        float u0 = k / (float)pieces, u1 = (k + 1) / (float)pieces;
                        Vector3 p0 = Vector3.Lerp(a, b, u0) + Vector3.up * (h - Mathf.Sin(u0 * Mathf.PI) * 0.06f);
                        Vector3 p1 = Vector3.Lerp(a, b, u1) + Vector3.up * (h - Mathf.Sin(u1 * Mathf.PI) * 0.06f);
                        ropes.Line(p0, p1, h > 1f ? 3 : 2);
                    }
                }
            }
            ropes.Make("Ropes", transform);

            var truss = new ShapeBuilder();
            const float ty = 5.2f;
            for (int s = -1; s <= 1; s += 2)
            {
                truss.Line(new Vector3(s * 2.6f, ty, -2f), new Vector3(s * 2.6f, ty, 2.4f), 1);
                truss.Line(new Vector3(s * 2.6f, ty + 0.3f, -2f), new Vector3(s * 2.6f, ty + 0.3f, 2.4f), 1);
                for (float z = -2f; z <= 2.41f; z += 0.55f)
                {
                    truss.Line(new Vector3(s * 2.6f, ty, z), new Vector3(s * 2.6f, ty + 0.3f, z + 0.275f), 1);
                    truss.Line(new Vector3(s * 2.6f, ty + 0.3f, z + 0.275f), new Vector3(s * 2.6f, ty, z + 0.55f), 1);
                }
                for (int i = 0; i < 4; i++)
                {
                    var lamp = new Vector3(s * 2.6f, ty - 0.15f, -1.6f + i * 1.3f);
                    truss.Prism(lamp, 0.12f, 0.2f, 6, 2, 3, 0.6f);
                    truss.Line(lamp + Vector3.down * 0.1f, new Vector3(s * 1.0f, 0f, lamp.z * 0.5f), 1);
                }
            }
            truss.Line(new Vector3(-2.6f, ty + 0.3f, 2.4f), new Vector3(2.6f, ty + 0.3f, 2.4f), 1);
            truss.Make("Truss", transform);

            // Crowd: tiers of heads and shoulders, further rows higher, wrapping round the sides.
            crowdRows = new Transform[6];
            for (int row = 0; row < crowdRows.Length; row++)
            {
                var sb = new ShapeBuilder();
                float z = 5f + row * 1.6f, y = -0.2f + row * 0.8f;
                float half = 5.5f + row * 1.1f;
                int shade = row < 2 ? 2 : 1;
                var rng = new System.Random(40 + row);
                for (float x = -half; x <= half; x += 0.62f + (float)rng.NextDouble() * 0.2f)
                {
                    float jitter = (float)rng.NextDouble() * 0.15f;
                    Vector3 hp = new Vector3(x, y + 0.55f + jitter, z);
                    sb.Circle(hp, Vector3.right, Vector3.up, 0.17f, 8, shade);
                    sb.Line(hp + new Vector3(-0.3f, -0.3f, 0), hp + new Vector3(-0.12f, -0.18f, 0), shade);
                    sb.Line(hp + new Vector3(0.3f, -0.3f, 0), hp + new Vector3(0.12f, -0.18f, 0), shade);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    for (float zz = -2.5f; zz < z - 0.5f; zz += 0.7f + (float)rng.NextDouble() * 0.2f)
                    {
                        Vector3 hp = new Vector3(s * (HalfW + 2.2f + row * 1.3f), y + 0.55f, zz);
                        sb.Circle(hp, Vector3.forward, Vector3.up, 0.17f, 8, 1);
                    }
                }
                crowdRows[row] = sb.Make("Crowd" + row, transform).transform;
            }
        }

        void Update()
        {
            float target = Match.I != null && Match.I.InBout ? (Match.I.Phase == Match.Ph.Fight ? 0.4f : Match.I.Phase == Match.Ph.Result || Match.I.Phase == Match.Ph.OppDown ? 1f : 0.25f) : 0.1f;
            excitement = Mathf.MoveTowards(excitement, target, Time.unscaledDeltaTime * 0.8f);
            float t = Time.unscaledTime;
            for (int i = 0; i < crowdRows.Length; i++)
            {
                float hop = Mathf.Abs(Mathf.Sin(t * (5f + i * 0.7f) + i * 1.9f)) * 0.12f * excitement;
                crowdRows[i].localPosition = new Vector3(0f, hop, 0f);
            }
        }
    }
}
