using UnityEngine;

namespace ServoBout
{
    /// <summary>
    /// The low-resolution display (RSB-T2): the 3D view renders to a small target about 240-270 lines high, scaled up by
    /// a whole number with point filtering, so every wireframe edge is a chunky one-pixel LED line. A second camera that
    /// draws nothing clears the window to black behind it. V switches back to full resolution.
    /// </summary>
    public sealed class PixelView : MonoBehaviour
    {
        public static PixelView I { get; private set; }
        const string Key = "servobout.pixel";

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

        void LateUpdate()
        {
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
            int k = Mathf.Max(1, Mathf.RoundToInt(Screen.height / Lines));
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
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), rt, ScaleMode.StretchToFill, false);
        }
    }
}
