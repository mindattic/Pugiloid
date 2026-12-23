using System.Collections.Generic;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// The two robots of a room on their stands, turning (RSB-T61). It has a camera of its own, well away from the ring,
    /// which draws into a picture the room's page puts on the screen.
    /// </summary>
    public sealed class RobotPair : MonoBehaviour
    {
        static readonly Vector3 Place = new Vector3(-400f, 0f, 0f);
        const float Turn = 26f, Fov = 24f;

        sealed class Stand
        {
            public Transform Table;
            public readonly List<MetalPart> Parts = new List<MetalPart>();
            public string Shown = "";
        }

        readonly Stand[] stands = new Stand[2];
        GameObject stage;
        Camera cam;
        RenderTexture rt;
        Rect area;
        bool open, alone;

        /// <summary>Puts these robots up; null leaves a stand empty.</summary>
        /// <param name="where">The part of the screen it's for, on the 720-high canvas.</param>
        /// <param name="one">Only the first, in the middle.</param>
        public void Show(RobotPlan a, RobotPlan b, Rect where, bool one = false)
        {
            if (stage == null) Build();
            if (!open) { open = true; stage.SetActive(true); }
            area = where;
            alone = one;
            Fill(stands[0], a);
            Fill(stands[1], one ? null : b);
        }

        public void Hide()
        {
            if (!open) return;
            open = false;
            stage.SetActive(false);
            Drop();
        }

        void Build()
        {
            stage = new GameObject("RobotPair");
            stage.transform.SetParent(transform, false);
            stage.transform.position = Place;
            for (int s = 0; s < 2; s++)
            {
                var t = new GameObject("Stand" + s).transform;
                t.SetParent(stage.transform, false);
                var floor = new ShapeBuilder();
                floor.Circle(Vector3.zero, Vector3.right, Vector3.forward, 0.8f, 40, 2);
                floor.Circle(Vector3.zero, Vector3.right, Vector3.forward, 0.86f, 40, 1);
                for (int i = 0; i < 24; i++)
                {
                    Vector3 d = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward;
                    floor.Line(d * (i % 6 == 0 ? 0.6f : 0.72f), d * 0.8f, i % 6 == 0 ? 2 : 1);
                }
                floor.Make("Floor", t);
                stands[s] = new Stand { Table = t };
            }
            var go = new GameObject("RobotPairCamera");
            go.transform.SetParent(stage.transform, false);
            cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            cam.allowHDR = cam.allowMSAA = false;
            cam.depth = -20;
            cam.enabled = false;
        }

        static string KeyOf(RobotPlan p)
        {
            if (p == null) return "";
            var s = new System.Text.StringBuilder(p.@base);
            foreach (SlotChoice c in p.parts) s.Append('|').Append(c.slot).Append(c.from);
            return s.ToString();
        }

        static void Fill(Stand s, RobotPlan plan)
        {
            string key = KeyOf(plan);
            if (key == s.Shown) return;
            s.Shown = key;
            RobotDef d = plan != null ? Workshop.Make(plan) : null;
            Pose p = d != null ? Rigging.Stand(d, true) : null;
            int n = d != null ? d.Parts.Count : 0;
            for (int i = 0; i < Mathf.Max(n, s.Parts.Count); i++)
            {
                if (i >= s.Parts.Count)
                {
                    var go = new GameObject("Part");
                    go.transform.SetParent(s.Table, false);
                    s.Parts.Add(MetalPart.Add(go, d.Parts[i].Shape));
                }
                MetalPart m = s.Parts[i];
                m.gameObject.SetActive(i < n);
                if (i >= n) continue;
                PartSpec spec = d.Parts[i];
                m.Show(spec.Shape);
                m.transform.localPosition = p.Pos[(int)spec.Anchor];
                m.transform.localRotation = p.Rot[(int)spec.Anchor];
                m.transform.localScale = p.ScaleOf(spec);
            }
        }

        void LateUpdate()
        {
            if (!open) return;
            // As coarse as the ring's picture, or as fine when pixels are off.
            bool chunky = PixelView.I == null || PixelView.I.On;
            int k = chunky ? Mathf.Max(1, Mathf.RoundToInt(Screen.height / PixelView.Lines)) : 1;
            int w = Mathf.Max(32, Mathf.RoundToInt(area.width * Ui.Scale / k)), h = Mathf.Max(32, Mathf.RoundToInt(area.height * Ui.Scale / k));
            if (rt == null || rt.width != w || rt.height != h)
            {
                Drop();
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, antiAliasing = 1, name = "RobotPair" };
                rt.Create();
                cam.targetTexture = rt;
                cam.enabled = true;
            }
            const float tall = 2.55f;
            float half = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad), away = tall * 0.54f / half + 0.8f;
            cam.transform.localPosition = new Vector3(0f, 1.25f, -away);
            cam.transform.LookAt(Place + Vector3.up * 1.12f);
            // Each stands in the middle of its own half of the picture.
            float apart = alone ? 0f : half * away * w / h * 0.5f;
            for (int s = 0; s < 2; s++)
            {
                stands[s].Table.gameObject.SetActive(s == 0 || !alone);
                stands[s].Table.localPosition = new Vector3((s == 0 ? -1f : 1f) * apart, 0f, 0f);
                stands[s].Table.localRotation = Quaternion.Euler(0f, (s == 0 ? -22f : 22f) + Mathf.Sin(Time.unscaledTime * 0.5f + s * 1.7f) * Turn, 0f);
            }
        }

        void Drop()
        {
            if (rt == null) return;
            cam.targetTexture = null;
            cam.enabled = false;
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        public void Draw()
        {
            if (open && rt != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(area, rt, ScaleMode.StretchToFill, false);
        }
    }
}
