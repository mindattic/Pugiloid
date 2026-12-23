using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// The low-resolution display (RSB-T2): the 3D view renders to a small target about 240-270 lines high, scaled up by
    /// a whole number with point filtering, so every wireframe edge is a chunky one-pixel LED line. A second camera that
    /// draws nothing clears the window to black behind it. V switches back to full resolution.
    /// </summary>
    public sealed class PixelView : MonoBehaviour
    {
        public static PixelView I { get; private set; }
        const string Key = "scrapfighter.pixel";

        public bool On { get; private set; } = true;
        public RenderTexture Texture => rt;

        Camera screenCam;
        RenderTexture rt;
        int lastW, lastH;

        void Awake()
        {
            I = this;
            On = PlayerPrefs.GetInt(Key, 1) == 1;
            var go = new GameObject("ScreenCamera");
            go.transform.SetParent(transform, false);
            screenCam = go.AddComponent<Camera>();
            screenCam.cullingMask = 0;
            screenCam.clearFlags = CameraClearFlags.SolidColor;
            screenCam.backgroundColor = Color.black;
            screenCam.depth = -10;
        }

        public void Toggle()
        {
            On = !On;
            PlayerPrefs.SetInt(Key, On ? 1 : 0);
            lastW = lastH = 0;
        }

        /// <summary>About how many rows of pixels the picture is drawn at: enough for the armour's edges to stay crisp.</summary>
        public const float Lines = 360f;

        // Punch drunk (RSB-T40). As the pilot takes punishment the armour loses its outlines and smooth steps, and the
        // picture coarsens a whole pixel at a time until it looks like a 16-bit console's. Each hit also knocks the
        // reception about: bands of the picture tear sideways and roll. The dimming is slight and slow, never a strobe.
        static readonly int DrunkId = Shader.PropertyToID("_Drunk");
        const float DrunkLines = 120f;
        float knock, drunk;

        /// <summary>A hit on the pilot breaks up the reception for a moment, 0..1.</summary>
        public void Knock(float amount) => knock = Mathf.Max(knock, amount);

        void LateUpdate()
        {
            Game g = Game.I;
            bool fighting = g != null && (g.State == Game.Mode.Bout || g.State == Game.Mode.Online && OnlineMode.I.InRing) && PlayerRig.I != null;
            float want = fighting ? PlayerRig.I.Drunk : 0f;
            drunk = fighting ? Mathf.MoveTowards(drunk, want, Time.unscaledDeltaTime * 0.8f) : 0f;
            knock = fighting ? Mathf.MoveTowards(knock, 0f, Time.unscaledDeltaTime * 1.1f) : 0f;
            Shader.SetGlobalFloat(DrunkId, drunk);
            Camera cam = PlayerRig.I != null ? PlayerRig.I.Cam : null;
            if (cam == null) return;
            screenCam.enabled = On;
            if (!On)
            {
                if (cam.targetTexture != null) cam.targetTexture = null;
                cam.allowMSAA = true;
                Release();
                return;
            }
            int k = Mathf.Max(1, Mathf.RoundToInt(Screen.height / Mathf.Lerp(Lines, DrunkLines, Mathf.Round(drunk * 5f) / 5f)));
            int w = Mathf.Max(64, Screen.width / k), h = Mathf.Max(64, Screen.height / k);
            if (rt == null || w != lastW || h != lastH)
            {
                Release();
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, antiAliasing = 1, name = "PixelView" };
                rt.Create();
                lastW = w;
                lastH = h;
            }
            cam.allowMSAA = false;
            cam.targetTexture = rt;
        }

        void Release()
        {
            if (rt == null) return;
            if (PlayerRig.I != null && PlayerRig.I.Cam.targetTexture == rt) PlayerRig.I.Cam.targetTexture = null;
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        /// <summary>Called first in the HUD's OnGUI so the scene sits under everything else.</summary>
        public void Draw()
        {
            if (!On || rt == null || Event.current.type != EventType.Repaint) return;
            float bad = Mathf.Max(knock, drunk > 0.55f ? (drunk - 0.55f) * 0.5f : 0f);
            if (bad < 0.02f)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), rt, ScaleMode.StretchToFill, false);
                return;
            }
            // Torn into bands, each pushed sideways by its own amount, changing about fifteen times a second.
            int tick = Mathf.FloorToInt(Time.unscaledTime * 15f);
            const int Bands = 18;
            float roll = Mathf.Repeat(Time.unscaledTime * 0.7f, 1f);
            for (int i = 0; i < Bands; i++)
            {
                float v = i / (float)Bands, noise = Mathf.PerlinNoise(i * 0.73f + tick * 5.1f, tick * 0.37f) - 0.5f;
                float near = Mathf.Clamp01(1f - Mathf.Abs(v - roll) * 5f);    // worst round the rolling bar
                float shift = noise * bad * (0.03f + 0.16f * near);
                GUI.DrawTextureWithTexCoords(new Rect(0, v * Screen.height, Screen.width, Screen.height / (float)Bands + 1f), rt,
                    new Rect(shift, 1f - v - 1f / Bands, 1f, 1f / Bands), false);
            }
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.3f * bad);
            GUI.DrawTexture(new Rect(0, (roll - 0.06f) * Screen.height, Screen.width, 0.12f * Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
