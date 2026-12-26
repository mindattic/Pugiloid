using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The wireframe ring (RSB-T2): a gridded canvas, three ropes on posts, a lighting truss overhead and, round
    /// it, the Well: the drained tank every matter is fought in (RSB-T92), as full as the matter is important. It's all real 3D, so dodging and ducking move the near ropes against the far crowd -
    /// the parallax does the work a stereo display would. The crowd gets to its feet for a knockdown, and flinches or leaps up at a heavy hit.
    /// </summary>
    public sealed class Arena : MonoBehaviour
    {
        const float HalfW = 3.2f, Near = -3.6f, Far = 2.9f;
        public static Arena I { get; private set; }
        float excitement;

        void Awake()
        {
            I = this;
            var floor = new ShapeBuilder();
            for (float x = -HalfW; x <= HalfW + 0.01f; x += 0.8f) floor.Line(new Vector3(x, 0f, Near), new Vector3(x, 0f, Far), 1);
            for (float z = Near; z <= Far + 0.01f; z += 0.8f) floor.Line(new Vector3(-HalfW, 0f, z), new Vector3(HalfW, 0f, z), 1);
            // The apron: the ring's edge drops to the arena floor.
            floor.Line(new Vector3(-HalfW, 0f, Far), new Vector3(HalfW, 0f, Far), 2);
            floor.Line(new Vector3(-HalfW, 0f, Far), new Vector3(-HalfW - 0.4f, -0.6f, Far + 0.4f), 1);
            floor.Line(new Vector3(HalfW, 0f, Far), new Vector3(HalfW + 0.4f, -0.6f, Far + 0.4f), 1);
            floor.Line(new Vector3(-HalfW - 0.4f, -0.6f, Far + 0.4f), new Vector3(HalfW + 0.4f, -0.6f, Far + 0.4f), 1);
            // The canvas is solid, and so is the skirt round it: the tank doesn't show through the ring (RSB-T149).
            const float under = -0.02f, skirt = 0.4f, drop = -0.62f;
            Vector3[] top = { new Vector3(-HalfW, under, Far), new Vector3(HalfW, under, Far), new Vector3(HalfW, under, Near), new Vector3(-HalfW, under, Near) };
            Vector3[] foot = { new Vector3(-HalfW - skirt, drop, Far + skirt), new Vector3(HalfW + skirt, drop, Far + skirt), new Vector3(HalfW + skirt, drop, Near - skirt), new Vector3(-HalfW - skirt, drop, Near - skirt) };
            floor.Black(top[0], top[1], top[2], top[3]);
            for (int i = 0; i < 4; i++) floor.Black(top[i] + Vector3.down * 0.01f, top[(i + 1) % 4] + Vector3.down * 0.01f, foot[(i + 1) % 4], foot[i]);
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
                if (i == 2) continue;   // no rope across the camera's own side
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
                }
            }
            truss.Line(new Vector3(-2.6f, ty + 0.3f, 2.4f), new Vector3(2.6f, ty + 0.3f, 2.4f), 1);
            truss.Make("Truss", transform);

            Tank();
            Fill(0.4f, 1);
        }

        // ------------------------------------------------------------------ the Well (RSB-T92)

        const int Sides = 16, Tiers = 7;
        const float FirstRow = 6.4f, RowDeep = 1.15f, RowHigh = 0.62f, Pit = -0.6f, Wall = FirstRow + Tiers * RowDeep + 0.5f, Rim = 7.6f;

        static float RowRadius(int t) => FirstRow + t * RowDeep;
        static float RowHeight(int t) => Pit + 0.35f + t * RowHigh;
        static Vector3 Round(float angle, float radius, float y) => new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius);

        static void Hoop(ShapeBuilder sb, float radius, float y, int shade)
        {
            for (int i = 0; i < Sides; i++) sb.Line(Round(i * Mathf.PI * 2f / Sides, radius, y), Round((i + 1) * Mathf.PI * 2f / Sides, radius, y), shade);
        }

        /// <summary>
        /// A drained water tank: benches in rings up the inside, the riveted wall with its old water lines, the inlet nobody has shut
        /// properly, a ladder, the emergency lamps round the rim. It's all in the darkest red, so the ring stands in front of it.
        /// </summary>
        void Tank()
        {
            var sb = new ShapeBuilder();
            Hoop(sb, FirstRow - 0.7f, Pit, 1);
            for (int t = 0; t < Tiers; t++)
            {
                Hoop(sb, RowRadius(t) - 0.35f, RowHeight(t), 1);
                if (t % 2 == 0) Hoop(sb, RowRadius(t) + 0.3f, RowHeight(t), 1);
            }
            // Gangways up through the benches, and the wall's plates above them.
            for (int i = 0; i < Sides; i++)
            {
                float a = i * Mathf.PI * 2f / Sides;
                if (i % 4 == 2)
                    for (int s = -1; s <= 1; s += 2)
                        sb.Line(Round(a + s * 0.06f, RowRadius(0) - 0.35f, RowHeight(0)), Round(a + s * 0.045f, RowRadius(Tiers - 1) + 0.3f, RowHeight(Tiers - 1)), 1);
                sb.Line(Round(a, Wall, RowHeight(Tiers - 1)), Round(a, Wall, Rim), 1);
            }
            Hoop(sb, Wall, RowHeight(Tiers - 1) + 0.9f, 1);
            Hoop(sb, Wall, Rim, 1);
            Hoop(sb, Wall - 0.5f, Rim + 0.7f, 1);
            // The inlet, straight ahead and high up: a pipe's mouth and its valve wheel.
            Vector3 mouth = Round(0f, Wall - 0.1f, 5.9f);
            sb.Circle(mouth, Vector3.right, Vector3.up, 0.95f, 14, 1);
            sb.Circle(mouth, Vector3.right, Vector3.up, 0.7f, 14, 1);
            Vector3 valve = Round(0.2f, Wall - 0.1f, 5.9f);
            sb.Circle(valve, Vector3.right, Vector3.up, 0.45f, 10, 1);
            for (int k = 0; k < 3; k++)
            {
                Vector3 d = new Vector3(Mathf.Cos(k * Mathf.PI / 3f), Mathf.Sin(k * Mathf.PI / 3f), 0f) * 0.45f;
                sb.Line(valve - d, valve + d, 1);
            }
            // The ladder they used to come down to clean it.
            for (int s = -1; s <= 1; s += 2) sb.Line(Round(-0.45f + s * 0.02f, Wall - 0.15f, RowHeight(Tiers - 1)), Round(-0.45f + s * 0.02f, Wall - 0.15f, Rim), 1);
            for (float y = RowHeight(Tiers - 1) + 0.2f; y < Rim; y += 0.35f) sb.Line(Round(-0.47f, Wall - 0.15f, y), Round(-0.43f, Wall - 0.15f, y), 1);
            // The lamps: the only thing up there that's any brighter.
            for (int i = 0; i < Sides; i++) sb.Prism(Round((i + 0.5f) * Mathf.PI * 2f / Sides, Wall - 0.3f, Rim + 0.2f), 0.13f, 0.24f, 6, 1, 2, 0.7f);
            sb.Make("Tank", transform);
        }

        GameObject crowd;
        float house = -1f;
        int seated;

        /// <summary>
        /// Lets the house in: how full the benches are, 0 to 1. The front rows go first, and people sit in knots, not evenly.
        /// They are cut-out stills (tools/portraits/crowd.py), and nobody in the crowd is ever as bright as anything in the ring.
        /// </summary>
        public void Fill(float full, int seed)
        {
            full = Mathf.Clamp01(full);
            if (Mathf.Approximately(full, house) && seed == seated) return;
            house = full;
            seated = seed;
            var rng = new System.Random(900 + seed);
            var row = new Row();
            // A few always stand in the pit, right up against the ring: for the smallest matters they're all there is (RSB-T153).
            float s = Mathf.Clamp01((full - Least) / (1f - Least));
            int pit = full <= 0f ? 0 : Mathf.RoundToInt(Mathf.Lerp(5f, 26f, s));
            for (int i = 0; i < pit; i++)
            {
                // Dealt round the three sides that can be seen, with some room between them.
                float along = ((i + 0.2f + 0.6f * (float)rng.NextDouble()) / pit) * 3f, off = 0.75f + 0.75f * (float)rng.NextDouble();
                int side = Mathf.Min(2, (int)along);
                along -= side;
                Vector3 at = side == 1 ? new Vector3(Mathf.Lerp(-HalfW, HalfW, along), 0f, Far + off) :
                             new Vector3((side == 0 ? -1f : 1f) * (HalfW + off), 0f, side == 0 ? Mathf.Lerp(-0.5f, Far, along) : Mathf.Lerp(Far, -0.5f, along));
                Person(row, rng, Mathf.Atan2(at.x, at.z), at.magnitude, Pit, 1.75f * (0.92f + 0.16f * (float)rng.NextDouble()), 2, 1.15f);
            }
            float stands = s <= 0f ? 0f : Mathf.Lerp(0.22f, 1f, s);
            for (int t = 0; t < Tiers; t++)
            {
                float r = RowRadius(t), y = RowHeight(t), odds = Mathf.Clamp01(stands * 1.5f - t / (float)Tiers * 0.6f * (1f - stands * 0.75f));
                int seats = Mathf.FloorToInt(Mathf.PI * 2f * r / 0.74f);
                float knot = (float)rng.NextDouble() * 6f;
                for (int i = 0; i < seats; i++)
                {
                    float a = i * Mathf.PI * 2f / seats;
                    float near = 0.6f + 0.55f * Mathf.Sin(a * 5f + knot);
                    double roll = rng.NextDouble(), size = rng.NextDouble();
                    float aisle = Mathf.Abs(Mathf.Repeat(a / (Mathf.PI * 0.5f), 1f) - 0.5f);    // 0 on a gangway
                    if (aisle < 0.045f || roll > odds * Mathf.Lerp(near, 1f, stands)) continue;
                    // The further up, the further from the lamps over the ring.
                    float tall = 0.9f + 0.2f * (float)size, light = 1f - t * 0.09f;
                    Person(row, rng, a, r, y - 0.3f, 1.2f * tall, 0, light);
                }
            }
            if (crowd != null)
            {
                Destroy(crowd.GetComponent<MeshFilter>().sharedMesh);
                Destroy(crowd);
            }
            if (people == null)
                people = new Material(Resources.Load<Shader>("ScrapJockeyCrowd")) { mainTexture = Resources.Load<Texture2D>("People/Crowd") };
            crowd = new GameObject("Crowd");
            crowd.transform.SetParent(transform, false);
            crowd.AddComponent<MeshFilter>().sharedMesh = row.Mesh("Crowd");
            crowd.AddComponent<MeshRenderer>().sharedMaterial = people;
        }

        const float Least = 0.12f;      // the smallest house: the people in the pit and nobody else
        const int People = 32, Across = 16, Down = 10;      // of each kind on the sheet, and how the sheet is laid out: two rows to a kind

        /// <summary>One of them: as they wait (0 sitting, 2 standing), and cheering, wincing and jeering.</summary>
        static void Person(Row row, System.Random rng, float a, float r, float y, float tall, int waits, float light)
        {
            float slow = (float)rng.NextDouble(), size = waits == 0 ? tall / 1.2f : tall / 1.75f;
            var person = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());
            row.Add(a, r, y, tall, rng.Next(People), waits, 0, light, slow, person);
            row.Add(a, r, y, 1.95f * size, rng.Next(People), 1, 1, light, slow, person);
            row.Add(a, r, y, 1.7f * size, rng.Next(People), 3, 2, light, slow, person);
            row.Add(a, r, y, 1.7f * size, rng.Next(People), 4, 3, light, slow, person);
        }

        Material people;

        /// <summary>Some of the crowd as one mesh: an upright card each, turned to the ring.</summary>
        sealed class Row
        {
            readonly List<Vector3> at = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>(), self = new List<Vector2>();
            readonly List<Color> shade = new List<Color>();
            readonly List<int> tris = new List<int>();

            public void Add(float a, float r, float y, float tall, int who, int kind, int card, float light, float slow, Vector2 person)
            {
                Vector3 right = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * (tall / 3f), up = Vector3.up * tall, foot = Round(a, r, y);
                int n = at.Count;
                at.Add(foot - right); at.Add(foot + right); at.Add(foot + right + up); at.Add(foot - right + up);
                float u0 = who % Across / (float)Across, u1 = u0 + 1f / Across, v0 = 1f - (kind * 2 + who / Across + 1) / (float)Down, v1 = v0 + 1f / Down;
                uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u1, v0)); uv.Add(new Vector2(u1, v1)); uv.Add(new Vector2(u0, v1));
                // The shader does the rest: which of their cards is up, and how they move.
                for (int i = 0; i < 4; i++) { shade.Add(new Color(light, slow, i < 2 ? 0f : 1f, card)); self.Add(person); }
                tris.Add(n); tris.Add(n + 2); tris.Add(n + 1); tris.Add(n); tris.Add(n + 3); tris.Add(n + 2);
            }

            public Mesh Mesh(string called)
            {
                var m = new Mesh { name = called, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(at);
                m.SetUVs(0, uv);
                m.SetUVs(1, self);
                m.SetColors(shade);
                m.SetTriangles(tris, 0);
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
                return m;
            }
        }

        // ------------------------------------------------------------------ what they make of a heavy hit (RSB-T138)

        static readonly int HitA = Shader.PropertyToID("_HitA"), HitB = Shader.PropertyToID("_HitB"), Mood = Shader.PropertyToID("_Mood");
        // The last hit and the one before, so a second one doesn't cut short what the first set going: when, how hard, how welcome, and its own draw.
        Vector4 last = new Vector4(-99f, 0f, 0f, 0f), before = new Vector4(-99f, 0f, 0f, 0f);
        float quietUntil;

        /// <summary>
        /// A heavy hit goes through the benches: some leap up cheering, some are thrown back in their seats, some lean in and jeer. The harder
        /// it was, 0 to 1, the more of them and the further; <paramref name="joy"/> is how many take it as good news. Each takes it in in
        /// their own time, up to a quarter of a second after it lands (RSB-T151).
        /// </summary>
        public void React(float power, float joy)
        {
            power = Mathf.Clamp01(power);
            float t = Time.unscaledTime;
            if (house <= 0f || t < quietUntil && power < 0.95f) return;
            quietUntil = t + 0.5f;
            before = last;
            last = new Vector4(t, power, joy, Random.value);
            // The gasp and the shout, as loud as there are people to make it.
            if (AudioHub.I == null) return;
            AudioHub.I.Crowd(0.75f + power * 0.25f);
            if (power >= 0.6f) AudioHub.I.Play(Sfx.Cheer, 0.45f * power * Mathf.Lerp(0.25f, 1f, house), joy >= 0.5f ? 1.15f : 0.75f);
        }

        void Update()
        {
            float target = Match.I != null && Match.I.InBout ? (Match.I.Phase == Match.Ph.Fight ? 0.4f : Match.I.Phase == Match.Ph.Result || Match.I.Phase == Match.Ph.OppDown ? 1f : 0.25f) : 0.1f;
            excitement = Mathf.MoveTowards(excitement, target, Time.unscaledDeltaTime * 0.8f);
            float t = Time.unscaledTime;
            if (people == null) return;
            people.SetVector(HitA, new Vector4(t - last.x, last.y, last.z, last.w));
            people.SetVector(HitB, new Vector4(t - before.x, before.y, before.z, before.w));
            people.SetVector(Mood, new Vector4(excitement, Mathf.Repeat(t, 600f), 0f, 0f));
        }
    }
}
