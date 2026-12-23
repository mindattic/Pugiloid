using System.Collections.Generic;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>One cross-section of a loft: its height, half-width, half-depth and how far its centre is pushed off the axis.</summary>
    public struct Ring
    {
        public float Y, X, Z, Ox, Oz;
        public Ring(float y, float x, float z, float oz = 0f, float ox = 0f) { Y = y; X = x; Z = z; Oz = oz; Ox = ox; }
    }

    /// <summary>
    /// Builds sculpted armour (RSB-T22): lofted bodies with chamfered sections, bevelled plates cut to any outline, and
    /// rods. Every face is flat and carries its own normal, so the ScrapFighter/Metal shader lights each facet like cut
    /// steel, and each solid also carries a smoothed normal its black outline is pushed out along. A face's colour is
    /// its material: red = how light the paint is, green = how much it glows, blue = how polished it is.
    /// </summary>
    public sealed class MetalBuilder
    {
        public static readonly Color32 Frame = new Color32(88, 0, 130, 255);      // the machine under the armour
        public static readonly Color32 Steel = new Color32(140, 0, 200, 255);
        public static readonly Color32 Plate = new Color32(172, 0, 170, 255);
        public static readonly Color32 Chrome = new Color32(215, 0, 255, 255);
        public static readonly Color32 Glow = new Color32(255, 255, 0, 255);

        public readonly List<Vector3> Verts = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector3> Smooth = new List<Vector3>();
        public readonly List<Color32> Colors = new List<Color32>();
        public readonly List<int> Tris = new List<int>();

        Vector3 pos;
        Quaternion rot = Quaternion.identity;
        float mirror = 1f;
        int start;

        /// <summary>Where the next solids go. The mirror (-1 = flip left to right) is applied last.</summary>
        public MetalBuilder At(Vector3 p, Quaternion r)
        {
            pos = p;
            rot = r;
            return this;
        }

        public MetalBuilder At(float x, float y, float z, float rx = 0f, float ry = 0f, float rz = 0f) =>
            At(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz));

        public MetalBuilder Mirror(float side)
        {
            mirror = side;
            return this;
        }

        Vector3 P(Vector3 v)
        {
            v = pos + rot * v;
            v.x *= mirror;
            return v;
        }

        void Begin() => start = Verts.Count;

        /// <summary>A triangle facing away from the solid's middle, whichever way round its corners were given.</summary>
        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 middle, Color32 mat)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(n, (a + b + c) / 3f - middle) < 0f)
            {
                (b, c) = (c, b);
                n = -n;
            }
            n = n.normalized;
            int i = Verts.Count;
            Verts.Add(a); Verts.Add(b); Verts.Add(c);
            for (int k = 0; k < 3; k++) { Normals.Add(n); Smooth.Add(n); Colors.Add(mat); Tris.Add(i + k); }
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 middle, Color32 mat)
        {
            Tri(a, b, c, middle, mat);
            Tri(a, c, d, middle, mat);
        }

        void End()
        {
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x * 5000f), Mathf.RoundToInt(v.y * 5000f), Mathf.RoundToInt(v.z * 5000f));
            for (int i = start; i < Verts.Count; i++)
            {
                Vector3Int k = Key(Verts[i]);
                sum.TryGetValue(k, out Vector3 n);
                sum[k] = n + Normals[i];
            }
            for (int i = start; i < Verts.Count; i++)
            {
                Vector3 n = sum[Key(Verts[i])];
                Smooth[i] = n.sqrMagnitude > 1e-8f ? n.normalized : Normals[i];
            }
        }

        /// <summary>
        /// A body drawn through a stack of sections along +Y. power 2 makes the sections round, 3 to 5 squares them off
        /// with chamfered corners; few sides give broad facets.
        /// </summary>
        public void Loft(Color32 mat, int sides, float power, params Ring[] rings)
        {
            Begin();
            var last = new Vector3[sides];
            var cur = new Vector3[sides];
            Vector3 lastMid = default;
            for (int r = 0; r < rings.Length; r++)
            {
                Ring g = rings[r];
                Vector3 mid = P(new Vector3(g.Ox, g.Y, g.Oz));
                for (int i = 0; i < sides; i++)
                {
                    float a = (i + 0.5f) / sides * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / power), z = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2f / power);
                    cur[i] = P(new Vector3(g.Ox + x * g.X, g.Y, g.Oz + z * g.Z));
                }
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    if (r > 0) Quad(last[i], cur[i], cur[j], last[j], (mid + lastMid) * 0.5f, mat);
                    if (r == 0) Tri(mid, cur[i], cur[j], P(new Vector3(g.Ox, g.Y + 0.1f, g.Oz)), mat);
                    if (r == rings.Length - 1) Tri(mid, cur[i], cur[j], P(new Vector3(g.Ox, g.Y - 0.1f, g.Oz)), mat);
                }
                (last, cur) = (cur, last);
                lastMid = mid;
            }
            End();
        }

        /// <summary>
        /// A bevelled plate facing -Z, cut to an outline given as x, y pairs round its edge. bow wraps it round the body
        /// behind (how fast it falls back with x squared); inset is how much smaller the raised face is than the edge.
        /// </summary>
        public void Cut(Color32 mat, float thick, float inset, float bow, params float[] xy)
        {
            Begin();
            int n = xy.Length / 2;
            var c = Vector2.zero;
            for (int i = 0; i < n; i++) c += new Vector2(xy[i * 2], xy[i * 2 + 1]) / n;
            Vector3 On(Vector2 p, float z) => P(new Vector3(p.x, p.y, z + bow * p.x * p.x));
            Vector3 mid = On(c, -thick * 0.4f), face = On(c, -thick), back = On(c, 0f), behind = On(c, thick * 4f), front = On(c, -thick * 5f);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector2 a = new Vector2(xy[i * 2], xy[i * 2 + 1]), b = new Vector2(xy[j * 2], xy[j * 2 + 1]);
                Vector2 ai = Vector2.Lerp(a, c, inset), bi = Vector2.Lerp(b, c, inset);
                Vector3 a0 = On(a, 0f), b0 = On(b, 0f), a1 = On(a, -thick * 0.4f), b1 = On(b, -thick * 0.4f), a2 = On(ai, -thick), b2 = On(bi, -thick);
                Quad(a0, a1, b1, b0, mid, mat);
                Quad(a1, a2, b2, b1, mid, mat);
                Tri(face, a2, b2, behind, mat);
                Tri(back, a0, b0, front, mat);
            }
            End();
        }

        /// <summary>The same plate on both sides of the body's centre line.</summary>
        public void CutPair(Color32 mat, float thick, float inset, float bow, params float[] xy)
        {
            Cut(mat, thick, inset, bow, xy);
            var flipped = (float[])xy.Clone();
            for (int i = 0; i < flipped.Length; i += 2) flipped[i] = -flipped[i];
            Cut(mat, thick, inset, bow, flipped);
        }

        /// <summary>A round bar from a to b: pistons, joints, pipes.</summary>
        public void Rod(Color32 mat, Vector3 a, Vector3 b, float r0, float r1, int sides = 8)
        {
            Begin();
            Vector3 d = (b - a).normalized;
            Vector3 u = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized, v = Vector3.Cross(d, u);
            Vector3 mid = P((a + b) * 0.5f), pa = P(a), pb = P(b);
            for (int i = 0; i < sides; i++)
            {
                float t0 = i / (float)sides * Mathf.PI * 2f, t1 = (i + 1) / (float)sides * Mathf.PI * 2f;
                Vector3 e0 = u * Mathf.Cos(t0) + v * Mathf.Sin(t0), e1 = u * Mathf.Cos(t1) + v * Mathf.Sin(t1);
                Vector3 a0 = P(a + e0 * r0), a1 = P(a + e1 * r0), b0 = P(b + e0 * r1), b1 = P(b + e1 * r1);
                Quad(a0, b0, b1, a1, mid, mat);
                Tri(pa, a0, a1, mid, mat);
                Tri(pb, b0, b1, mid, mat);
            }
            End();
        }

        /// <summary>Makes everything built so far bigger about the part's own joint.</summary>
        public void Grow(float by)
        {
            for (int i = 0; i < Verts.Count; i++) Verts[i] *= by;
        }

        public Bounds Bounds
        {
            get
            {
                if (Verts.Count == 0) return new Bounds();
                var b = new Bounds(Verts[0], Vector3.zero);
                foreach (Vector3 v in Verts) b.Encapsulate(v);
                return b;
            }
        }
    }
}
