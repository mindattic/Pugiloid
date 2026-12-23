using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// IMGUI helpers on a 720-high virtual canvas (RSB-T2). Everything is drawn in the four reds: text gets a black
    /// drop shadow so it reads over the wireframe, bars are built from segments like an LED readout.
    /// </summary>
    public static class Ui
    {
        public const float RefHeight = 720f;
        public static float Scale => Screen.height / RefHeight;
        public static float Width => Screen.width / Scale;
        public static float Height => RefHeight;

        static GUIStyle label;
        static Font font;

        public static void Begin()
        {
            float s = Scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
        }

        public static void Reset() => GUI.matrix = Matrix4x4.identity;

        static GUIStyle Style(int size, TextAnchor anchor)
        {
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { wordWrap = false, richText = false, clipping = TextClipping.Overflow };
                if (font == null)
                {
                    try { font = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New" }, 32); }
                    catch { font = null; }
                }
                if (font != null) label.font = font;
            }
            label.fontSize = size;
            label.alignment = anchor;
            label.fontStyle = FontStyle.Bold;
            label.normal.textColor = Color.white;
            return label;
        }

        public static void Text(Rect r, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            GUIStyle st = Style(size, anchor);
            Color old = GUI.color;
            float off = Mathf.Max(2f, size / 14f);
            GUI.color = new Color(0f, 0f, 0f, color.a);
            GUI.Label(new Rect(r.x + off, r.y + off, r.width, r.height), text, st);
            GUI.color = color;
            GUI.Label(r, text, st);
            GUI.color = old;
        }

        public static void Fill(Rect r, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Frame(Rect r, Color color, float w = 2f)
        {
            Fill(new Rect(r.x, r.y, r.width, w), color);
            Fill(new Rect(r.x, r.yMax - w, r.width, w), color);
            Fill(new Rect(r.x, r.y, w, r.height), color);
            Fill(new Rect(r.xMax - w, r.y, w, r.height), color);
        }

        /// <summary>A segmented bar; rightToLeft drains from the left edge so the two health bars mirror.</summary>
        public static void Segments(Rect r, float fill, int count, Color on, Color off, bool rightToLeft = false)
        {
            float gap = 3f;
            float w = (r.width - gap * (count - 1)) / count;
            int lit = Mathf.CeilToInt(Mathf.Clamp01(fill) * count - 0.001f);
            for (int i = 0; i < count; i++)
            {
                int k = rightToLeft ? count - 1 - i : i;
                Fill(new Rect(r.x + i * (w + gap), r.y, w, r.height), k < lit ? on : off);
            }
        }

        /// <summary>A footprint seen from above, toes up the screen, turned by degrees (clockwise).</summary>
        public static void Foot(Vector2 at, float degrees, Color color)
        {
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, degrees), Vector3.one);
            Fill(new Rect(-8f, -24f, 16f, 6f), color);
            Fill(new Rect(-10f, -18f, 20f, 20f), color);
            Fill(new Rect(-7f, 2f, 14f, 8f), color);
            Fill(new Rect(-8f, 13f, 16f, 12f), color);
            GUI.matrix = old;
        }

        /// <summary>Darkens a band behind a banner so text reads over the scene.</summary>
        public static void Band(float y, float h, float alpha = 0.75f)
        {
            Fill(new Rect(0f, y, Width, h), new Color(0f, 0f, 0f, alpha));
            Fill(new Rect(0f, y, Width, 2f), Pal.Dark);
            Fill(new Rect(0f, y + h - 2f, Width, 2f), Pal.Dark);
        }
    }
}
