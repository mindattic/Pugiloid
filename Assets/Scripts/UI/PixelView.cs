using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The low-resolution display (RSB-T2): the 3D view renders to a small target about 240-270 lines high, scaled up by
    /// a whole number with point filtering, so every wireframe edge is a chunky one-pixel LED line. A second camera that
    /// draws nothing clears the window to black behind it. V switches back to full resolution.
    /// </summary>
    public sealed class PixelView : MonoBehaviour
    {
        public static PixelView I { get; private set; }
        const string Key = "scrapjockey.pixel";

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
            Link(fighting);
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

        // ---------------------------------------------------------------- the link failing (RSB-T115)

        /// <summary>The share of its health under which the picture itself starts to break.</summary>
        public const float Critical = 0.15f;
        const int Snow = 128, Blocks = 26;
        Texture2D[] snow;
        float weak, broken;

        /// <summary>How much static there is (0 whole .. 1 nearly gone), and how badly the picture is breaking up.</summary>
        public float Weak => weak;
        public float Broken => broken;

        /// <summary>The less health, the worse the line to the machine: static from the first damage, and under 15% the picture itself goes.</summary>
        void Link(bool fighting)
        {
            float left = fighting && PlayerRig.I.MaxHp > 0f ? Mathf.Clamp01(PlayerRig.I.Hp / PlayerRig.I.MaxHp) : 1f;
            float to = Mathf.Pow(1f - left, 1.6f), bad = left < Critical ? Mathf.Lerp(0.45f, 1f, 1f - left / Critical) : 0f;
            weak = fighting ? Mathf.MoveTowards(weak, to, Time.unscaledDeltaTime * 0.8f) : 0f;
            broken = fighting ? Mathf.MoveTowards(broken, bad, Time.unscaledDeltaTime * 1.5f) : 0f;
        }

        void MakeSnow()
        {
            // Four sheets, sparse to thick: specks one shade each, and short dashes, as a bad line has.
            snow = new Texture2D[4];
            var rng = new System.Random(7);
            for (int n = 0; n < snow.Length; n++)
            {
                var px = new Color32[Snow * Snow];
                int specks = (int)(Snow * Snow * (0.02f + 0.05f * n));
                for (int i = 0; i < specks; i++)
                {
                    int x = rng.Next(Snow), y = rng.Next(Snow), run = rng.Next(5) == 0 ? 2 + rng.Next(7) : 1;
                    byte r = (byte)(rng.Next(3) == 0 ? 0 : rng.Next(2) == 0 ? 170 : 255);
                    for (int k = 0; k < run; k++) px[y * Snow + (x + k) % Snow] = new Color32(r, 0, 0, 255);
                }
                snow[n] = new Texture2D(Snow, Snow, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                snow[n].SetPixels32(px);
                snow[n].Apply();
            }
        }

        /// <summary>Blocks of the picture stuck in the wrong place, and lines of it smeared across, as a stream that has lost its data.</summary>
        void DrawArtifacts()
        {
            if (broken < 0.02f) return;
            // A few times a second, and never the whole picture at once: broken, not strobing.
            int tick = Mathf.FloorToInt(Time.unscaledTime * 6f);
            var rng = new System.Random(tick);
            int n = Mathf.RoundToInt(Blocks * broken);
            const float cols = 32f, rows = 18f;
            float cw = Screen.width / cols, ch = Screen.height / rows;
            for (int i = 0; i < n; i++)
            {
                int x = rng.Next((int)cols), y = rng.Next((int)rows), wide = 1 + rng.Next(5), tall = 1 + rng.Next(2);
                float u = (x + rng.Next(-6, 7)) / cols, v = (y + rng.Next(-3, 4)) / rows;
                bool smear = rng.Next(3) == 0;
                // A smear is one column of the picture pulled out sideways.
                GUI.DrawTextureWithTexCoords(new Rect(x * cw, y * ch, wide * cw * (smear ? 2f : 1f), tall * ch), rt,
                    new Rect(u, 1f - v - tall / rows, smear ? 0.002f : wide / cols, tall / rows), false);
            }
        }

        /// <summary>The static, over the picture and under the readouts.</summary>
        void DrawStatic()
        {
            if (weak < 0.02f) return;
            if (snow == null) MakeSnow();
            int tick = Mathf.FloorToInt(Time.unscaledTime * 15f), k = Mathf.Max(2, Mathf.RoundToInt(Screen.height / Lines));
            var rng = new System.Random(tick * 31);
            Texture2D sheet = snow[Mathf.Clamp((int)(weak * snow.Length), 0, snow.Length - 1)];
            float across = Screen.width / (float)(k * Snow), down = Screen.height / (float)(k * Snow);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.15f, 0.7f, weak));
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, Screen.width, Screen.height), sheet, new Rect(rng.Next(Snow) / (float)Snow, rng.Next(Snow) / (float)Snow, across, down));
            // Bars of it, thicker, that come and go as the line gets worse.
            int bars = weak < 0.3f ? 0 : 1 + (int)(weak * 3f);
            for (int i = 0; i < bars; i++)
            {
                float y = (float)rng.NextDouble(), h = 0.01f + 0.035f * (float)rng.NextDouble() * weak;
                GUI.DrawTextureWithTexCoords(new Rect(0, y * Screen.height, Screen.width, h * Screen.height), snow[3], new Rect((float)rng.NextDouble(), (float)rng.NextDouble(), across, down * h));
            }
            GUI.color = old;
        }

        /// <summary>Called first in the HUD's OnGUI so the scene sits under everything else.</summary>
        public void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (On && rt != null)
            {
                DrawPicture();
                DrawArtifacts();
            }
            DrawStatic();
        }

        void DrawPicture()
        {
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
