using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// Builds every mesh in the game from a few solids (RSB-T2). Each solid adds flat-shaded faces (submesh 0,
    /// triangles) whose shade is picked from a fixed light so the four reds still read as form, and its hard edges
    /// (submesh 1, lines) in a brighter shade, pushed a hair outward so they never z-fight the faces.
    /// </summary>
    public sealed class ShapeBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color32> cols = new List<Color32>();
        readonly List<int> tris = new List<int>();
        readonly List<int> lines = new List<int>();

        static readonly Vector3 Light = new Vector3(-0.45f, 0.75f, -0.5f).normalized;
        const float EdgePush = 0.006f;

        public bool Empty => verts.Count == 0;

        public Bounds Bounds
        {
            get
            {
                if (verts.Count == 0) return new Bounds();
                var b = new Bounds(verts[0], Vector3.zero);
                foreach (Vector3 v in verts) b.Encapsulate(v);
                return b;
            }
        }

        static int FaceShade(Vector3 normal, int baseShade)
        {
            float d = Vector3.Dot(normal, Light);
            int s = baseShade;
            if (d > 0.45f) s++;
            else if (d < -0.2f) s--;
            return Mathf.Clamp(s, 1, 3);
        }

        /// <summary>A plain black sheet, seen from both sides: nothing shows but what it hides.</summary>
        public void Black(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Color32 col = Pal.Vertex(0);
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            for (int k = 0; k < 4; k++) cols.Add(col);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 1); tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int shade)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Color32 col = Pal.Vertex(FaceShade(n, shade));
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            cols.Add(col); cols.Add(col); cols.Add(col); cols.Add(col);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        void Tri(Vector3 a, Vector3 b, Vector3 c, int shade)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Color32 col = Pal.Vertex(FaceShade(n, shade));
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            cols.Add(col); cols.Add(col); cols.Add(col);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        /// <summary>One line segment in the given shade (no faces).</summary>
        public void Line(Vector3 a, Vector3 b, int shade)
        {
            Color32 col = Pal.Vertex(shade);
            int i = verts.Count;
            verts.Add(a); verts.Add(b);
            cols.Add(col); cols.Add(col);
            lines.Add(i); lines.Add(i + 1);
        }

        void Edge(Vector3 a, Vector3 b, Vector3 centre, int shade)
        {
            if (shade <= 0) return;
            Line(a + (a - centre).normalized * EdgePush, b + (b - centre).normalized * EdgePush, shade);
        }

        /// <summary>A box; taper scales the +Y face (1 = box, below 1 = a wedge-topped block).</summary>
        public void Box(Vector3 centre, Vector3 size, Quaternion rot, int shade, int edge = 3, float taper = 1f)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z)
            {
                float t = y > 0 ? taper : 1f;
                return centre + rot * new Vector3(x * h.x * t, y * h.y, z * h.z * t);
            }
            Vector3[] c =
            {
                P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1),
                P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1)
            };
            Quad(c[0], c[3], c[2], c[1], shade);   // -Z (towards the camera)
            Quad(c[5], c[6], c[7], c[4], shade);   // +Z
            Quad(c[4], c[7], c[3], c[0], shade);   // -X
            Quad(c[1], c[2], c[6], c[5], shade);   // +X
            Quad(c[3], c[7], c[6], c[2], shade);   // +Y
            Quad(c[4], c[0], c[1], c[5], shade);   // -Y
            int[,] e = { { 0, 1 }, { 1, 2 }, { 2, 3 }, { 3, 0 }, { 4, 5 }, { 5, 6 }, { 6, 7 }, { 7, 4 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
            for (int i = 0; i < 12; i++) Edge(c[e[i, 0]], c[e[i, 1]], centre, edge);
        }

        public void Box(Vector3 centre, Vector3 size, int shade, int edge = 3, float taper = 1f) =>
            Box(centre, size, Quaternion.identity, shade, edge, taper);

        /// <summary>An n-sided prism along local +Y; topScale tapers it into a frustum.</summary>
        public void Prism(Vector3 centre, float radius, float height, int sides, Quaternion rot, int shade, int edge = 3,
                          float topScale = 1f, float phase = 0f)
        {
            var bottom = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides + phase) * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                bottom[i] = centre + rot * (d * radius + Vector3.down * height * 0.5f);
                top[i] = centre + rot * (d * radius * topScale + Vector3.up * height * 0.5f);
            }
            Vector3 cb = centre + rot * Vector3.down * height * 0.5f, ct = centre + rot * Vector3.up * height * 0.5f;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Quad(bottom[i], top[i], top[j], bottom[j], shade);
                Tri(ct, top[j], top[i], shade);
                Tri(cb, bottom[i], bottom[j], shade);
                Edge(bottom[i], bottom[j], centre, edge);
                Edge(top[i], top[j], centre, edge);
                Edge(bottom[i], top[i], centre, edge);
            }
        }

        public void Prism(Vector3 centre, float radius, float height, int sides, int shade, int edge = 3, float topScale = 1f) =>
            Prism(centre, radius, height, sides, Quaternion.identity, shade, edge, topScale);

        /// <summary>A low-poly ball: latitude bands by longitude slices, edges on the band rings only.</summary>
        public void Ball(Vector3 centre, float radius, int shade, int edge = 3, int bands = 4, int slices = 8, Vector3? stretch = null)
        {
            Vector3 s = stretch ?? Vector3.one;
            Vector3 P(int b, int l)
            {
                float lat = Mathf.PI * b / bands - Mathf.PI * 0.5f;
                float lon = Mathf.PI * 2f * l / slices;
                var v = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon)) * radius;
                return centre + Vector3.Scale(v, s);
            }
            for (int b = 0; b < bands; b++)
            for (int l = 0; l < slices; l++)
            {
                Vector3 a = P(b, l), bb = P(b, l + 1), c = P(b + 1, l + 1), d = P(b + 1, l);
                if (b == 0) Tri(a, d, c, shade);
                else if (b == bands - 1) Tri(a, d, bb, shade);
                else Quad(a, d, c, bb, shade);
                if (b > 0) Edge(a, bb, centre, edge);
                if (b == bands / 2 || bands <= 3) Edge(a, d, centre, edge);
            }
        }

        /// <summary>A ring of line segments (no faces), in the plane spanned by u and v.</summary>
        public void Circle(Vector3 centre, Vector3 u, Vector3 v, float radius, int segments, int shade)
        {
            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.PI * 2f * i / segments, a1 = Mathf.PI * 2f * (i + 1) / segments;
                Line(centre + (u * Mathf.Cos(a0) + v * Mathf.Sin(a0)) * radius,
                     centre + (u * Mathf.Cos(a1) + v * Mathf.Sin(a1)) * radius, shade);
            }
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetColors(cols);
            m.subMeshCount = 2;
            m.SetIndices(tris.ToArray(), MeshTopology.Triangles, 0);
            m.SetIndices(lines.ToArray(), MeshTopology.Lines, 1);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Makes a GameObject that draws the built mesh with the palette material.</summary>
        public GameObject Make(string name, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Build(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { Pal.Material, Pal.Material };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }

    /// <summary>Sets a renderer's tint (1 = as built; above 1 flashes every face toward bright red).</summary>
    public static class Tinter
    {
        static MaterialPropertyBlock block;

        public static void Set(Renderer r, float tint)
        {
            if (r == null) return;
            block ??= new MaterialPropertyBlock();
            block.SetColor(Pal.Tint, new Color(tint, tint, tint, 1f));
            r.SetPropertyBlock(block);
        }
    }
}
