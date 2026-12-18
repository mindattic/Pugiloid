using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ServoBout
{
    /// <summary>
    /// One part's sprite sheet (RSB-T11): the part drawn from 16 turns round its vertical axis (columns, 22.5 degrees
    /// apart) and 5 tilts (rows, -60 to +60 degrees), each frame a square cell with the part's origin at its centre.
    /// One byte a pixel: 0 is clear, and 1-4 are the shades black, dark, mid and bright red.
    /// </summary>
    public sealed class SpriteSheet
    {
        public const int Yaws = 16, Pitches = 5;
        public static readonly float[] PitchDeg = { -60f, -30f, 0f, 30f, 60f };

        public Texture2D Tex;
        /// <summary>Half a cell's side in metres: the quad that shows a frame is twice this across.</summary>
        public float Half;
        public int Cell;

        public Vector4 CellUV(int col, int row) =>
            new Vector4(1f / Yaws, 1f / Pitches, col / (float)Yaws, row / (float)Pitches);

        public static int Column(float yawDeg) => ((Mathf.RoundToInt(yawDeg / (360f / Yaws)) % Yaws) + Yaws) % Yaws;

        public static int Row(float pitchDeg)
        {
            int best = 0;
            for (int i = 1; i < Pitches; i++)
                if (Mathf.Abs(PitchDeg[i] - pitchDeg) < Mathf.Abs(PitchDeg[best] - pitchDeg)) best = i;
            return best;
        }
    }

    /// <summary>
    /// Draws a part into a sprite sheet (RSB-T11). The part is designed from solids (ShapeBuilder) so every frame of
    /// the sheet - turned, tilted, seen from behind - is the same object; a small software rasteriser paints each
    /// frame with a depth buffer, lays its bright edge lines over the faces, and rings the silhouette with a one-pixel
    /// black outline so the part reads as a separate sprite layer against anything behind it.
    /// </summary>
    public static class SpriteBaker
    {
        const byte Clear = 0, Outline = 1;   // stored values; shade s is stored as s + 1
        static Vector3[] proj = new Vector3[256];
        static byte[] shade;
        static float[] depth;

        /// <param name="ppm">Texels per metre (capped so a cell is at most maxCell across).</param>
        public static SpriteSheet Bake(ShapeBuilder sb, string name, float ppm, int maxCell = 128)
        {
            float r = 0.02f;
            foreach (Vector3 v in sb.Verts) r = Mathf.Max(r, v.magnitude);
            r += 0.01f;
            int inner = Mathf.Clamp(Mathf.CeilToInt(2f * r * ppm), 8, maxCell - 4);
            int cell = inner + 4;   // a pixel of outline and a pixel of clear border round each frame
            ppm = inner / (2f * r);

            int w = cell * SpriteSheet.Yaws, h = cell * SpriteSheet.Pitches;
            var px = new byte[w * h];
            if (shade == null || shade.Length < cell * cell)
            {
                shade = new byte[cell * cell];
                depth = new float[cell * cell];
            }
            if (proj.Length < sb.Verts.Count) proj = new Vector3[sb.Verts.Count * 2];

            for (int row = 0; row < SpriteSheet.Pitches; row++)
            for (int col = 0; col < SpriteSheet.Yaws; col++)
            {
                Quaternion q = Quaternion.AngleAxis(SpriteSheet.PitchDeg[row], Vector3.right) *
                               Quaternion.AngleAxis(col * 360f / SpriteSheet.Yaws, Vector3.up);
                Frame(sb, q, ppm, cell);
                int ox = col * cell, oy = row * cell;
                for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                    px[(oy + y) * w + ox + x] = shade[y * cell + x];
            }

            var tex = new Texture2D(w, h, TextureFormat.R8, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixelData(Encode(px), 0);
            tex.Apply(false, true);
            return new SpriteSheet { Tex = tex, Half = cell * 0.5f / ppm, Cell = cell };
        }

        /// <summary>Stored value v becomes the texel the shader reads: 0 clear, then 51 * v.</summary>
        static byte[] Encode(byte[] px)
        {
            for (int i = 0; i < px.Length; i++) px[i] = (byte)(px[i] * 51);
            return px;
        }

        static void Frame(ShapeBuilder sb, Quaternion q, float ppm, int cell)
        {
            int n = cell * cell;
            for (int i = 0; i < n; i++) { shade[i] = Clear; depth[i] = float.MaxValue; }
            float c0 = cell * 0.5f;
            List<Vector3> verts = sb.Verts;
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 v = q * verts[i];
                proj[i] = new Vector3(v.x * ppm + c0, v.y * ppm + c0, v.z);   // the viewer looks down +Z
            }

            List<int> tris = sb.Tris;
            List<Color32> cols = sb.Colors;
            for (int t = 0; t < tris.Count; t += 3)
            {
                Vector3 a = proj[tris[t]], b = proj[tris[t + 1]], c = proj[tris[t + 2]];
                float area = Edge(a, b, c);
                if (Mathf.Abs(area) < 1e-6f) continue;
                byte s = (byte)(ShadeOf(cols[tris[t]]) + 2);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
                int x1 = Mathf.Min(cell - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
                int y1 = Mathf.Min(cell - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
                float inv = 1f / area;
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    float w0 = Edge(b, c, p) * inv, w1 = Edge(c, a, p) * inv, w2 = 1f - w0 - w1;
                    if (w0 < -1e-4f || w1 < -1e-4f || w2 < -1e-4f) continue;
                    float z = w0 * a.z + w1 * b.z + w2 * c.z;
                    int i = y * cell + x;
                    if (z >= depth[i]) continue;
                    depth[i] = z;
                    shade[i] = s;
                }
            }

            // Edge lines go over the faces they belong to, never through the faces in front of them.
            List<int> lines = sb.Lines;
            for (int l = 0; l < lines.Count; l += 2)
            {
                Vector3 a = proj[lines[l]], b = proj[lines[l + 1]];
                byte s = (byte)(ShadeOf(cols[lines[l]]) + 2);
                int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y))));
                for (int k = 0; k <= steps; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, k / (float)steps);
                    int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
                    if (x < 0 || y < 0 || x >= cell || y >= cell) continue;
                    int i = y * cell + x;
                    if (p.z - 0.02f > depth[i]) continue;
                    shade[i] = s;
                }
            }

            // A one-pixel black ring round the silhouette.
            for (int y = 0; y < cell; y++)
            for (int x = 0; x < cell; x++)
            {
                int i = y * cell + x;
                if (shade[i] != Clear) continue;
                if ((x > 0 && shade[i - 1] > Outline) || (x < cell - 1 && shade[i + 1] > Outline) ||
                    (y > 0 && shade[i - cell] > Outline) || (y < cell - 1 && shade[i + cell] > Outline))
                    shade[i] = Outline;
            }
        }

        static float Edge(Vector3 a, Vector3 b, Vector3 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        static int ShadeOf(Color32 c) => Mathf.Clamp((c.r + 42) / 85, 1, 3) - 1;   // 0..2 for dark..bright

        /// <summary>
        /// A limb strip: the side view of a rod, outlined, with a lit top edge and a shadowed underside; ribbed rods
        /// (hose, conduit, cable) carry bright bands across. It is stretched along the joint gap each frame.
        /// </summary>
        public static Texture2D Strip(float thickness, int baseShade, bool ribbed, float ppm, string name)
        {
            int hgt = Mathf.Clamp(Mathf.RoundToInt(thickness * ppm), 5, 40), wid = 24;
            var px = new byte[wid * hgt];
            for (int y = 0; y < hgt; y++)
            for (int x = 0; x < wid; x++)
            {
                int s;
                if (y == 0 || y == hgt - 1 || x == 0 || x == wid - 1) s = -1;
                else if (y == hgt - 2) s = Mathf.Min(3, baseShade + 1);
                else if (y == 1) s = Mathf.Max(1, baseShade - 1);
                else if (ribbed && x % 4 == 2) s = Mathf.Min(3, baseShade + 1);
                else s = baseShade;
                px[y * wid + x] = (byte)(s < 0 ? Outline : s + 1);
            }
            var tex = new Texture2D(wid, hgt, TextureFormat.R8, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixelData(Encode(px), 0);
            tex.Apply(false, true);
            return tex;
        }
    }

    /// <summary>
    /// A boxer part drawn as a sprite in 3D space (RSB-T11). The GameObject this sits on is the part's pose - the
    /// rigs move, turn and fling it exactly as before - and just before the camera draws, a camera-facing quad is put
    /// at the part's position showing the sheet frame for how the part is turned against the line of sight, rolled
    /// in the screen plane to match. A limb strip instead runs from its joint along the part's +Z for its Z scale,
    /// foreshortened as it swings toward or away from the camera.
    /// </summary>
    public sealed class SpritePart : MonoBehaviour
    {
        static readonly List<SpritePart> live = new List<SpritePart>();
        static readonly int MainTexId = Shader.PropertyToID("_MainTex"), CellId = Shader.PropertyToID("_Cell");
        static Mesh quad;
        static Transform root;
        static bool hooked;
        static MaterialPropertyBlock block;

        /// <summary>1 = as drawn; above 1 flashes the sprite brighter.</summary>
        public float Tint = 1f;

        SpriteSheet sheet;
        Texture2D tex;
        float thick;
        GameObject quadGo;
        Transform qt;
        MeshRenderer qr;

        public static SpritePart AddSheet(GameObject go, SpriteSheet sheet)
        {
            var p = Attach(go);
            p.sheet = sheet;
            p.tex = sheet.Tex;
            return p;
        }

        public static SpritePart AddStrip(GameObject go, float thickness, int shade, bool ribbed, float ppm)
        {
            var p = Attach(go);
            p.thick = thickness;
            p.tex = SpriteBaker.Strip(thickness, shade, ribbed, ppm, go.name);
            return p;
        }

        static SpritePart Attach(GameObject go)
        {
            if (!hooked)
            {
                hooked = true;
                RenderPipelineManager.beginCameraRendering += Orient;
            }
            if (root == null) root = new GameObject("Sprites").transform;
            quad ??= BuildQuad();
            bool was = go.activeSelf;
            go.SetActive(false);   // OnEnable runs once the quad exists
            var p = go.AddComponent<SpritePart>();
            p.quadGo = new GameObject(go.name + "-sprite");
            p.qt = p.quadGo.transform;
            p.qt.SetParent(root, false);
            p.quadGo.AddComponent<MeshFilter>().sharedMesh = quad;
            p.qr = p.quadGo.AddComponent<MeshRenderer>();
            p.qr.sharedMaterial = Pal.SpriteMaterial;
            p.qr.shadowCastingMode = ShadowCastingMode.Off;
            p.qr.receiveShadows = false;
            p.quadGo.SetActive(false);
            go.SetActive(was);
            return p;
        }

        static Mesh BuildQuad()
        {
            var m = new Mesh { name = "SpriteQuad" };
            m.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            m.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            m.RecalculateBounds();
            return m;
        }

        void OnEnable()
        {
            live.Add(this);
            if (quadGo != null) quadGo.SetActive(true);
        }

        void OnDisable()
        {
            live.Remove(this);
            if (quadGo != null) quadGo.SetActive(false);
        }

        void OnDestroy()
        {
            if (quadGo != null) Destroy(quadGo);
            if (tex != null) Destroy(tex);
        }

        static void Orient(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam.cullingMask == 0) return;   // the black backdrop camera draws nothing
            block ??= new MaterialPropertyBlock();
            Transform ct = cam.transform;
            for (int i = 0; i < live.Count; i++) live[i].Place(ct);
        }

        void Place(Transform cam)
        {
            Vector3 cp = cam.position;
            Vector4 cell;
            if (sheet != null)
            {
                Vector3 pos = transform.position;
                Vector3 v = pos - cp;
                if (v.sqrMagnitude < 1e-6f) v = cam.forward;
                Quaternion view = Quaternion.LookRotation(v, cam.up);
                Decompose(Quaternion.Inverse(view) * transform.rotation, out float yaw, out float pitch, out float roll);
                cell = sheet.CellUV(SpriteSheet.Column(yaw), SpriteSheet.Row(pitch));
                qt.SetPositionAndRotation(pos, view * Quaternion.AngleAxis(roll, Vector3.forward));
                float size = 2f * sheet.Half * transform.lossyScale.x;
                qt.localScale = new Vector3(size, size, 1f);
            }
            else
            {
                Vector3 a = transform.position, b = a + transform.forward * transform.lossyScale.z;
                Vector3 c = (a + b) * 0.5f;
                Vector3 v = c - cp;
                v = v.sqrMagnitude > 1e-6f ? v.normalized : cam.forward;
                Vector3 axis = b - a;
                Vector3 perp = axis - v * Vector3.Dot(axis, v);
                float len = perp.magnitude;
                Vector3 dir = len > 1e-4f ? perp / len : cam.right;
                qt.SetPositionAndRotation(c, Quaternion.LookRotation(v, Vector3.Cross(v, dir)));
                qt.localScale = new Vector3(len + thick * 0.6f, thick, 1f);
                cell = new Vector4(1f, 1f, 0f, 0f);
            }
            block.SetTexture(MainTexId, tex);
            block.SetVector(CellId, cell);
            block.SetColor(Pal.Tint, new Color(Tint, Tint, Tint, 1f));
            qr.SetPropertyBlock(block);
        }

        /// <summary>
        /// Splits the part's turn, seen from the camera, into roll x tilt x yaw: roll is done by turning the quad in
        /// the screen plane, and tilt and yaw pick the frame.
        /// </summary>
        static void Decompose(Quaternion rel, out float yaw, out float pitch, out float roll)
        {
            Vector3 u = rel * Vector3.up;
            roll = new Vector2(u.x, u.y).sqrMagnitude > 1e-6f ? Vector3.SignedAngle(Vector3.up, new Vector3(u.x, u.y, 0f), Vector3.forward) : 0f;
            Quaternion q = Quaternion.AngleAxis(-roll, Vector3.forward) * rel;
            Vector3 up = q * Vector3.up, fwd = q * Vector3.forward, right = q * Vector3.right;
            pitch = Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg;
            yaw = Mathf.Atan2(fwd.x, right.x) * Mathf.Rad2Deg;
        }
    }
}
