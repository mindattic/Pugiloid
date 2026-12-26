using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// What flies when machines hit each other (RSB-T2, RSB-T91): sparks as short streaks that bounce off the canvas, a star of light at the
    /// fist, and scrap: bolts, plates, washers and springs that tumble, clatter and stay where they fall until the bout is over.
    /// It's all one mesh rebuilt each frame, in the same reds as the rest, and freezes with everything else during hit-stop.
    /// </summary>
    public sealed class Effects : MonoBehaviour
    {
        public static Effects I { get; private set; }

        const int MostLitter = 70, MostFlying = 60;
        const float Canvas = 0.02f;

        struct Spark
        {
            public Vector3 Pos, Vel;
            public float Life, Max, Drag, Gravity, Stretch;
            public bool Bounces;
        }

        enum Kind { Plate, Bolt, Washer, Spring }

        struct Scrap
        {
            public Vector3 Pos, Vel, Axis;
            public Quaternion Rot;
            public float Size, Turn;
            public Kind Kind;
            public bool Down;
        }

        struct Star
        {
            public Vector3 Pos;
            public float Life, Max, Size, Twist;
            public int Rays;
        }

        readonly List<Spark> sparks = new List<Spark>();
        readonly List<Scrap> scraps = new List<Scrap>();
        readonly List<Star> stars = new List<Star>();
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color32> cols = new List<Color32>();
        readonly List<int> lines = new List<int>();
        readonly List<int> tris = new List<int>();
        Mesh mesh;
        int litter;

        void Awake()
        {
            I = this;
            mesh = new Mesh { name = "Sparks" };
            mesh.MarkDynamic();
            var go = new GameObject("Sparks");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { Pal.Material, Pal.Material };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>An impact: count sparks at up to speed. From a clean hit up (2.5) it also knocks scrap off, and a heavy one (4) a lot of it.</summary>
        public void Burst(Vector3 at, int count, float speed)
        {
            bool clean = speed >= 2.5f, heavy = speed >= 3.9f;
            int n = clean ? count * 2 : count;
            for (int i = 0; i < n; i++)
            {
                Vector3 v = Random.onUnitSphere * speed * Random.Range(0.4f, clean ? 1.5f : 1f);
                if (clean) v.y += speed * 0.25f;
                sparks.Add(new Spark { Pos = at, Vel = v, Max = Random.Range(0.18f, heavy ? 0.75f : 0.5f), Drag = clean ? 1.8f : 3f, Gravity = 7f, Stretch = heavy ? 0.045f : 0.03f, Bounces = true });
            }
            if (speed < 1.3f) return;
            stars.Add(new Star { Pos = at, Max = heavy ? 0.13f : 0.08f, Size = heavy ? 0.5f : clean ? 0.3f : 0.16f, Twist = Random.value * 6f, Rays = heavy ? 12 : 8 });
            if (!clean) return;
            Shed(at, heavy ? Mathf.Clamp(count / 3, 7, 18) : 4, speed);
        }

        /// <summary>Bits come off: up, out to the sides and mostly past the camera, not into it.</summary>
        void Shed(Vector3 at, int count, float speed)
        {
            for (int i = 0; i < count && scraps.Count - litter < MostFlying; i++)
            {
                float side = Random.value < 0.5f ? -1f : 1f;
                var v = new Vector3(side * Random.Range(0.35f, 1f), Random.Range(0.3f, 1f), Random.Range(-0.45f, 0.55f)) * speed * Random.Range(0.5f, 0.95f);
                scraps.Add(new Scrap
                {
                    Pos = at, Vel = v, Axis = Random.onUnitSphere, Rot = Random.rotation, Turn = Random.Range(300f, 1100f),
                    Size = Random.Range(0.018f, 0.05f), Kind = (Kind)Random.Range(0, 4)
                });
            }
        }

        public void Steam(Vector3 at)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(1.2f, 2.2f), Random.Range(-0.3f, 0.1f));
                sparks.Add(new Spark { Pos = at, Vel = v, Max = Random.Range(0.5f, 0.9f), Drag = 1.2f, Gravity = -0.6f, Stretch = 0.06f });
            }
        }

        public void Clear()
        {
            sparks.Clear();
            scraps.Clear();
            stars.Clear();
            litter = 0;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            verts.Clear();
            cols.Clear();
            lines.Clear();
            tris.Clear();
            Sparks(dt);
            Scraps(dt);
            Stars(dt);
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.subMeshCount = 2;
            mesh.SetIndices(tris, MeshTopology.Triangles, 0);
            mesh.SetIndices(lines, MeshTopology.Lines, 1);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
        }

        void Sparks(float dt)
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark s = sparks[i];
                s.Life += dt;
                if (s.Life >= s.Max) { sparks.RemoveAt(i); continue; }
                s.Vel *= Mathf.Exp(-s.Drag * dt);
                s.Vel += Vector3.down * s.Gravity * dt;
                s.Pos += s.Vel * dt;
                if (s.Bounces && s.Pos.y < Canvas && s.Vel.y < 0f)
                {
                    s.Pos.y = Canvas;
                    s.Vel = new Vector3(s.Vel.x * 0.7f, -s.Vel.y * 0.5f, s.Vel.z * 0.7f);
                }
                sparks[i] = s;
                float k = s.Life / s.Max;
                Line(s.Pos, s.Pos - s.Vel * s.Stretch - Vector3.up * 0.004f, k < 0.4f ? 3 : k < 0.75f ? 2 : 1);
            }
        }

        void Scraps(float dt)
        {
            for (int i = 0; i < scraps.Count; i++)
            {
                Scrap s = scraps[i];
                if (!s.Down)
                {
                    s.Vel += Vector3.down * 9f * dt;
                    s.Pos += s.Vel * dt;
                    s.Rot = Quaternion.AngleAxis(s.Turn * dt, s.Axis) * s.Rot;
                    float floor = Mathf.Abs(s.Pos.x) < 3.2f && s.Pos.z < 2.9f && s.Pos.z > -3.6f ? Canvas : -0.6f;
                    if (s.Pos.y < floor && s.Vel.y < 0f)
                    {
                        s.Pos.y = floor;
                        s.Vel = new Vector3(s.Vel.x * 0.55f, -s.Vel.y * 0.35f, s.Vel.z * 0.55f);
                        s.Turn *= 0.5f;
                        if (s.Vel.y < 0.5f)
                        {
                            // It lies flat where it stopped.
                            s.Down = true;
                            s.Rot = Quaternion.Euler(0f, s.Rot.eulerAngles.y, 0f);
                            litter++;
                        }
                    }
                    scraps[i] = s;
                }
                Draw(s);
            }
            // The oldest of what's lying about is swept up first.
            for (int i = 0; litter > MostLitter && i < scraps.Count;)
            {
                if (!scraps[i].Down) { i++; continue; }
                scraps.RemoveAt(i);
                litter--;
            }
        }

        void Draw(Scrap s)
        {
            int face = s.Down ? 1 : 2, edge = s.Down ? 1 : 3;
            Vector3 x = s.Rot * Vector3.right * s.Size, y = s.Rot * Vector3.up * s.Size, z = s.Rot * Vector3.forward * s.Size;
            switch (s.Kind)
            {
                case Kind.Plate:    // a torn corner of armour
                    Face(s.Pos - x - z, s.Pos + x * 1.3f - z * 0.4f, s.Pos + x * 0.5f + z * 1.2f, s.Pos - x * 0.8f + z * 0.7f, face, edge);
                    break;
                case Kind.Bolt:     // a shank and a head
                    Face(s.Pos - x * 1.4f - z * 0.3f, s.Pos + x * 0.8f - z * 0.3f, s.Pos + x * 0.8f + z * 0.3f, s.Pos - x * 1.4f + z * 0.3f, face, edge);
                    Face(s.Pos + x * 0.8f - y * 0.7f - z * 0.5f, s.Pos + x * 0.8f + y * 0.7f - z * 0.5f, s.Pos + x * 0.8f + y * 0.7f + z * 0.5f, s.Pos + x * 0.8f - y * 0.7f + z * 0.5f, face, edge);
                    break;
                case Kind.Washer:
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * Mathf.PI / 3f, b = a + Mathf.PI / 3f;
                        Line(s.Pos + x * Mathf.Cos(a) + z * Mathf.Sin(a), s.Pos + x * Mathf.Cos(b) + z * Mathf.Sin(b), edge);
                        Line(s.Pos + (x * Mathf.Cos(a) + z * Mathf.Sin(a)) * 0.45f, s.Pos + (x * Mathf.Cos(b) + z * Mathf.Sin(b)) * 0.45f, edge);
                    }
                    break;
                default:            // a spring, in zigzag
                    for (int k = 0; k < 6; k++) Line(s.Pos + x * (k * 0.6f - 1.8f) + z * (k % 2 == 0 ? 0.6f : -0.6f), s.Pos + x * (k * 0.6f - 1.2f) + z * (k % 2 == 0 ? -0.6f : 0.6f), edge);
                    break;
            }
        }

        void Stars(float dt)
        {
            if (stars.Count == 0) return;
            Transform cam = Camera.main != null ? Camera.main.transform : transform;
            for (int i = stars.Count - 1; i >= 0; i--)
            {
                Star s = stars[i];
                s.Life += dt;
                if (s.Life >= s.Max) { stars.RemoveAt(i); continue; }
                stars[i] = s;
                float k = s.Life / s.Max;
                for (int r = 0; r < s.Rays; r++)
                {
                    float a = s.Twist + r * Mathf.PI * 2f / s.Rays, reach = s.Size * (r % 2 == 0 ? 1f : 0.55f);
                    Vector3 d = cam.right * Mathf.Cos(a) + cam.up * Mathf.Sin(a);
                    Line(s.Pos + d * reach * Mathf.Lerp(0.15f, 0.8f, k), s.Pos + d * reach * Mathf.Lerp(0.6f, 1f, k), k < 0.6f ? 3 : 2);
                }
            }
        }

        void Line(Vector3 a, Vector3 b, int shade)
        {
            int n = Vert(a, shade);
            Vert(b, shade);
            lines.Add(n);
            lines.Add(n + 1);
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int shade, int edge)
        {
            int n = Vert(a, shade);
            Vert(b, shade);
            Vert(c, shade);
            Vert(d, shade);
            // Both ways round: a bit of plate has two sides.
            tris.Add(n); tris.Add(n + 1); tris.Add(n + 2); tris.Add(n); tris.Add(n + 2); tris.Add(n + 3);
            tris.Add(n); tris.Add(n + 2); tris.Add(n + 1); tris.Add(n); tris.Add(n + 3); tris.Add(n + 2);
            if (edge == shade) return;
            Line(a, b, edge); Line(b, c, edge); Line(c, d, edge); Line(d, a, edge);
        }

        int Vert(Vector3 p, int shade)
        {
            verts.Add(p);
            cols.Add(Pal.Vertex(shade));
            return verts.Count - 1;
        }
    }
}
