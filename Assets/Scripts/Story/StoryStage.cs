using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The picture in a story scene (RSB-T94): a still of the place, and of whoever is speaking, drifting slowly and fading one into
    /// the next, at the same chunky pixel and in the same reds as the ring. The stills are in Resources/People, made by
    /// tools/portraits. The pilot's camera rests while it's open. Everything eases; nothing here can flash.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class StoryStage : MonoBehaviour
    {
        public static StoryStage I { get; private set; }
        public const float Top = 40f, Tall = 512f;     // on the 720-high canvas
        const float Fade = 0.45f;
        const float Look = 2.2f;
        const Who Elsewhere = (Who)(-1);       // showing neither the place nor anyone in it

        /// <summary>One still, and how it's framed: a middle, a closeness, and which way it drifts.</summary>
        struct Shot
        {
            public Texture2D Still;
            public Vector2 At, Drift;
            public float Close, Time;
            public bool Place;
        }

        public bool Open { get; private set; }

        readonly Dictionary<string, Texture2D> stills = new Dictionary<string, Texture2D>();
        Scene scene;
        Shot from, to;
        Who shown, waiting;
        float since;
        float mix = 1f, light, wantLight = 1f, door;
        bool opening;
        int cuts;
        Material mat;
        RenderTexture rt;

        void Awake() => I = this;
        void OnDestroy() => Close();

        public void Show(Scene s)
        {
            if (mat == null) mat = new Material(Resources.Load<Shader>("ScrapJockeyStill"));
            Open = true;
            if (PlayerRig.I != null) PlayerRig.I.Cam.enabled = false;
            scene = s;
            light = door = 0f;
            wantLight = 1f;
            opening = false;
            cuts = 0;
            shown = waiting = Who.None;
            since = 0f;
            to = Of(PlaceName, true);
            from = to;
            mix = 1f;
        }

        public void Close()
        {
            if (!Open) return;
            Open = false;
            if (PlayerRig.I != null && PlayerRig.I.Cam != null) PlayerRig.I.Cam.enabled = true;
            if (rt == null) return;
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        string PlaceName => "Place" + (scene.Place == Place.Well && scene.Empty ? "WellEmpty" : scene.Place.ToString());

        Texture2D Still(string name)
        {
            if (stills.TryGetValue(name, out Texture2D t)) return t;
            t = Resources.Load<Texture2D>("People/" + name);
            if (t == null) Debug.LogError("[ScrapJockey] no still of " + name);
            else t.wrapMode = TextureWrapMode.Clamp;
            return stills[name] = t;
        }

        Shot Of(string name, bool place)
        {
            cuts++;
            float way = cuts % 2 == 0 ? 1f : -1f;
            if (place) return new Shot { Place = true, Still = Still(name), At = new Vector2(0.5f - way * 0.02f, 0.5f), Drift = new Vector2(way * 0.02f, 0f), Close = 1.08f };
            // A face, nearer on every third cut to it.
            bool near = cuts % 3 == 0;
            return new Shot { Still = Still(name), At = new Vector2(0.5f, near ? 0.56f : 0.52f), Drift = new Vector2(way * 0.008f, 0f), Close = near ? 1.28f : 1.05f };
        }

        void Cut(string name, bool place)
        {
            from = to;
            to = Of(name, place);
            mix = 0f;
        }

        void Person(Who w)
        {
            if (w == Who.None) { Wide(); return; }
            // The place comes first, long enough to see where this is.
            if (since < Look && cuts == 1) { waiting = w; return; }
            if (shown == w) return;
            shown = w;
            Cut(w.ToString(), false);
        }

        void Wide()
        {
            waiting = Who.None;
            if (shown == Who.None) return;
            shown = Who.None;
            Cut(PlaceName, true);
        }

        /// <summary>What a beat does to the picture.</summary>
        public void Apply(Beat b)
        {
            switch (b.Kind)
            {
                case BeatKind.Say:
                case BeatKind.Do:
                case BeatKind.Choose:
                    if (b.Who != Who.None || b.Kind == BeatKind.Say) Person(b.Who);
                    break;
                case BeatKind.Enter: Person(b.Who); break;
                case BeatKind.Leave:
                case BeatKind.Wide:
                case BeatKind.Caption: Wide(); break;
                case BeatKind.Light: wantLight = b.Level; break;
                case BeatKind.Open: opening = true; Wide(); break;
                case BeatKind.Burn: waiting = Who.None; shown = Elsewhere; Cut("PlaceBurn", true); break;
            }
        }

        public void Step(float dt)
        {
            if (!Open) return;
            since += dt;
            if (waiting != Who.None && since >= Look) { Who w = waiting; waiting = Who.None; Person(w); }
            from.Time += dt;
            to.Time += dt;
            mix = Mathf.MoveTowards(mix, 1f, dt / Fade);
            light = Mathf.MoveTowards(light, wantLight, dt * 0.8f);
            if (opening) door = Mathf.MoveTowards(door, 1f, dt / 4.5f);
        }

        static Vector4 Frame(Shot s, float aspect)
        {
            float run = 12f * (1f - Mathf.Exp(-s.Time / 12f)) / 12f;       // slows as it goes, and never quite stops
            float close = s.Close * (1f + 0.05f * run), h = 1f / close, w = h;
            float own = s.Still != null ? (float)s.Still.width / s.Still.height : 2.5f;
            if (aspect < own) w *= aspect / own; else h *= own / aspect;
            Vector2 c = s.At + s.Drift * run;
            return new Vector4(Mathf.Clamp(c.x - w * 0.5f, 0f, 1f - w), Mathf.Clamp(c.y - h * 0.5f, 0f, 1f - h), w, h);
        }

        void LateUpdate()
        {
            if (!Open) return;
            float line = Screen.height / Ui.RefHeight;
            bool chunky = PixelView.I == null || PixelView.I.On;
            int k = chunky ? Mathf.Max(1, Mathf.RoundToInt(Screen.height / PixelView.Lines)) : 1;
            int w = Mathf.Max(64, Screen.width / k), h = Mathf.Max(32, Mathf.RoundToInt(Tall * line / k));
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) { rt.Release(); Destroy(rt); }
                rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "Story" };
            }
            // The hatch is a crack of light until it opens.
            float lit = light * (0.96f + 0.04f * Mathf.Sin(Time.time * 0.9f)) * (scene.Place == Place.Hatch ? 0.3f + 0.7f * Mathf.SmoothStep(0f, 1f, door) : 1f);
            mat.SetTexture("_To", to.Still);
            mat.SetVector("_FromAt", Frame(from, (float)w / h));
            mat.SetVector("_ToAt", Frame(to, (float)w / h));
            mat.SetFloat("_Mix", Mathf.SmoothStep(0f, 1f, mix));
            mat.SetFloat("_FromLight", from.Place ? lit : light);
            mat.SetFloat("_ToLight", to.Place ? lit : light);
            Graphics.Blit(from.Still, rt, mat);
        }

        /// <summary>The picture between its two black bars, over whatever was on the screen.</summary>
        public void Draw(float dark = 0f)
        {
            Ui.Fill(new Rect(0f, 0f, Ui.Width, Ui.Height), Color.black);
            var r = new Rect(0f, Top, Ui.Width, Tall);
            if (rt != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(r, rt, ScaleMode.StretchToFill, false);
            if (dark > 0.001f) Ui.Fill(r, new Color(0f, 0f, 0f, dark));
        }
    }
}
