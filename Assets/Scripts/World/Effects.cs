using System.Collections.Generic;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// Impact sparks and steam (RSB-T2): short streaks drawn as one line mesh rebuilt each frame. A spark starts at
    /// full red and dims through the two lower shades as it dies; it freezes with everything else during hit-stop.
    /// </summary>
    public sealed class Effects : MonoBehaviour
    {
        public static Effects I { get; private set; }

        struct Spark
        {
            public Vector3 Pos, Vel;
            public float Life, Max, Drag, Gravity, Stretch;
        }

        readonly List<Spark> sparks = new List<Spark>();
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color32> cols = new List<Color32>();
        readonly List<int> idx = new List<int>();
        Mesh mesh;

        void Awake()
        {
            I = this;
            mesh = new Mesh { name = "Sparks" };
            mesh.MarkDynamic();
            var go = new GameObject("Sparks");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Pal.Material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Burst(Vector3 at, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 v = Random.onUnitSphere * speed * Random.Range(0.4f, 1f);
                sparks.Add(new Spark { Pos = at, Vel = v, Life = 0f, Max = Random.Range(0.18f, 0.42f), Drag = 3f, Gravity = 6f, Stretch = 0.03f });
            }
        }

        public void Steam(Vector3 at)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector3 v = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(1.2f, 2.2f), Random.Range(-0.3f, 0.1f));
                sparks.Add(new Spark { Pos = at, Vel = v, Life = 0f, Max = Random.Range(0.5f, 0.9f), Drag = 1.2f, Gravity = -0.6f, Stretch = 0.06f });
            }
        }

        public void Clear() => sparks.Clear();

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            verts.Clear();
            cols.Clear();
            idx.Clear();
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark s = sparks[i];
                s.Life += dt;
                if (s.Life >= s.Max) { sparks.RemoveAt(i); continue; }
                s.Vel *= Mathf.Exp(-s.Drag * dt);
                s.Vel += Vector3.down * s.Gravity * dt;
                s.Pos += s.Vel * dt;
                sparks[i] = s;

                float k = s.Life / s.Max;
                int shade = k < 0.4f ? 3 : k < 0.75f ? 2 : 1;
                Vector3 tail = s.Pos - s.Vel * s.Stretch - Vector3.up * 0.004f;
                int n = verts.Count;
                verts.Add(s.Pos);
                verts.Add(tail);
                Color32 c = Pal.Vertex(shade);
                cols.Add(c);
                cols.Add(c);
                idx.Add(n);
                idx.Add(n + 1);
            }
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetIndices(idx.ToArray(), MeshTopology.Lines, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
        }
    }
}
