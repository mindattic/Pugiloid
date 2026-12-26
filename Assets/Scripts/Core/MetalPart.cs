using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScrapJockey
{
    /// <summary>One piece of armour in the scene (RSB-T22): a MetalBuilder's shape as a mesh, with its own hit flash.</summary>
    public sealed class MetalPart : MonoBehaviour
    {
        static readonly Dictionary<MetalBuilder, Mesh> meshes = new Dictionary<MetalBuilder, Mesh>();
        static MaterialPropertyBlock block;
        MeshRenderer body;
        float tint = 1f;
        bool danger;

        /// <summary>1 = as painted; above it the part flashes.</summary>
        public float Tint
        {
            get => tint;
            set
            {
                if (Mathf.Approximately(tint, value)) return;
                tint = value;
                Paint();
            }
        }

        /// <summary>It glows and throbs in red: this is what's about to hit the pilot (RSB-T146). Damage is only ever a flash.</summary>
        public bool Danger
        {
            get => danger;
            set
            {
                if (danger == value) return;
                danger = value;
                Paint();
                Glow(value);
            }
        }

        static Material light;
        static Mesh disc;
        GameObject glow;

        /// <summary>The light round it (ScrapJockeyGlow): a card on the middle of the piece, made the first time it's wanted.</summary>
        void Glow(bool on)
        {
            if (glow == null)
            {
                if (!on) return;
                if (light == null) light = new Material(Resources.Load<Shader>("ScrapJockeyGlow"));
                if (disc == null)
                {
                    disc = new Mesh { name = "Glow" };
                    disc.vertices = new[] { new Vector3(-1f, -1f), new Vector3(1f, -1f), new Vector3(1f, 1f), new Vector3(-1f, 1f) };
                    disc.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                    disc.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
                }
                glow = new GameObject("Glow") { layer = gameObject.layer };
                glow.transform.SetParent(transform, false);
                glow.transform.localPosition = GetComponent<MeshFilter>().sharedMesh.bounds.center;
                glow.AddComponent<MeshFilter>().sharedMesh = disc;
                var r = glow.AddComponent<MeshRenderer>();
                r.sharedMaterial = light;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            glow.SetActive(on);
        }

        void Paint()
        {
            if (block == null) block = new MaterialPropertyBlock();
            block.SetColor(Pal.Tint, new Color(tint, tint, tint, 1f));
            block.SetFloat(Pal.Danger, danger ? 1f : 0f);
            body.SetPropertyBlock(block);
        }

        public static MetalPart Add(GameObject go, MetalBuilder shape)
        {
            var p = go.AddComponent<MetalPart>();
            go.AddComponent<MeshFilter>().sharedMesh = MeshOf(shape);
            p.body = go.AddComponent<MeshRenderer>();
            p.body.sharedMaterial = Pal.MetalMaterial;
            p.body.shadowCastingMode = ShadowCastingMode.Off;
            p.body.receiveShadows = false;
            return p;
        }

        /// <summary>Swaps the piece for another shape (RSB-T35).</summary>
        public void Show(MetalBuilder shape) => GetComponent<MeshFilter>().sharedMesh = MeshOf(shape);

        // The shapes belong to the roster and never change, so each is turned into a mesh once.
        static Mesh MeshOf(MetalBuilder b)
        {
            if (meshes.TryGetValue(b, out Mesh m) && m != null) return m;
            m = new Mesh { name = "Metal", indexFormat = b.Verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(b.Verts);
            m.SetNormals(b.Normals);
            m.SetColors(b.Colors);
            m.SetUVs(1, b.Smooth);
            m.SetTriangles(b.Tris, 0);
            m.RecalculateBounds();
            m.UploadMeshData(true);
            meshes[b] = m;
            return m;
        }
    }
}
