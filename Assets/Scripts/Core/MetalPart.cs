using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScrapFighter
{
    /// <summary>One piece of armour in the scene (RSB-T22): a MetalBuilder's shape as a mesh, with its own hit flash.</summary>
    public sealed class MetalPart : MonoBehaviour
    {
        static readonly Dictionary<MetalBuilder, Mesh> meshes = new Dictionary<MetalBuilder, Mesh>();
        static MaterialPropertyBlock block;
        MeshRenderer body;
        float tint = 1f;

        /// <summary>1 = as painted; above it the part flashes.</summary>
        public float Tint
        {
            get => tint;
            set
            {
                if (Mathf.Approximately(tint, value)) return;
                tint = value;
                if (block == null) block = new MaterialPropertyBlock();
                block.SetColor(Pal.Tint, new Color(value, value, value, 1f));
                body.SetPropertyBlock(block);
            }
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
