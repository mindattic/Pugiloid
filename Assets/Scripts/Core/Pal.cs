using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The four-shade palette (RSB-T2): void black and three reds. The arena's meshes carry a shade index in their vertex
    /// colour and the ScrapJockey/Shade shader snaps to these levels; the HUD draws with the same four colours. The robots' armour is lit in finer steps of the same red.
    /// </summary>
    public static class Pal
    {
        public static readonly Color Black = new Color(0f, 0f, 0f, 1f);
        public static readonly Color Dark = new Color(0x55 / 255f, 0f, 0f, 1f);
        public static readonly Color Mid = new Color(0xAA / 255f, 0f, 0f, 1f);
        public static readonly Color Bright = new Color(1f, 0f, 0f, 1f);

        public static Color Of(int shade) => shade <= 0 ? Black : shade == 1 ? Dark : shade == 2 ? Mid : Bright;

        /// <summary>Vertex colour for a shade: only the red channel matters to the shader.</summary>
        public static Color32 Vertex(int shade)
        {
            byte r = (byte)(Mathf.Clamp(shade, 0, 3) * 85);
            return new Color32(r, 0, 0, 255);
        }

        static Material shared;
        static readonly int TintId = Shader.PropertyToID("_Tint");
        public static int Tint => TintId;
        public static readonly int Danger = Shader.PropertyToID("_Danger");

        static Material metal;

        /// <summary>The lit armour every robot and the pilot's arms draw with (RSB-T22).</summary>
        public static Material MetalMaterial
        {
            get
            {
                if (metal != null) return metal;
                metal = Resources.Load<Material>("Materials/servo-metal-00");
                if (metal == null)
                {
                    Shader s = Shader.Find("ScrapJockey/Metal");
                    metal = new Material(s != null ? s : Shader.Find("Universal Render Pipeline/Unlit"));
                }
                return metal;
            }
        }

        public static Material Material
        {
            get
            {
                if (shared != null) return shared;
                shared = Resources.Load<Material>("Materials/servo-shade-00");
                if (shared == null)
                {
                    Shader s = Shader.Find("ScrapJockey/Shade");
                    shared = s != null ? new Material(s) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                }
                return shared;
            }
        }
    }
}
