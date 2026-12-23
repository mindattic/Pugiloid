using System.Collections.Generic;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// Puts a Tableau in front of a camera (RSB-T49): the set, the robots and the people as meshes in the game's own armour
    /// shading, drawn to a wide picture at the same chunky pixel as the ring. It stands well away from the ring, and the
    /// pilot's camera rests while it's open.
    /// </summary>
    [DefaultExecutionOrder(50)]     // after PixelView, which blurs the pilot's eye but not these
    public sealed class StoryStage : MonoBehaviour
    {
        public static StoryStage I { get; private set; }
        public const float Top = 40f, Tall = 512f;     // on the 720-high canvas

        static readonly Vector3 Site = new Vector3(0f, 0f, -400f);
        static readonly int DrunkId = Shader.PropertyToID("_Drunk");

        sealed class Body
        {
            public Actor Actor;
            public Transform Root, Head, Jaw, Eyes;
            public readonly Transform[] Arm = new Transform[2];
            public readonly List<MetalPart> Parts = new List<MetalPart>();
        }

        public readonly Tableau Tableau = new Tableau();
        public bool Open { get; private set; }

        readonly Dictionary<Place, (GameObject go, List<(SetPiece piece, Transform at, MetalPart part)> pieces)> sets =
            new Dictionary<Place, (GameObject, List<(SetPiece, Transform, MetalPart)>)>();
        readonly List<Body> bodies = new List<Body>();
        readonly List<MetalPart> robots = new List<MetalPart>();
        GameObject root, people;
        Camera cam;
        RenderTexture rt;

        void Awake() => I = this;
        void OnDestroy() => Close();

        public void Show(Scene scene, IList<Who> friends, float star)
        {
            if (root == null) Build();
            root.SetActive(true);
            Open = true;
            if (PlayerRig.I != null) PlayerRig.I.Cam.enabled = false;
            Tableau.Star = star;
            Tableau.Begin(scene, friends);
            foreach (var s in sets.Values) s.go.SetActive(false);
            SetOf(scene.Place).go.SetActive(true);
            Fill(scene);
            Follow();
        }

        public void Close()
        {
            if (!Open) return;
            Open = false;
            if (root != null) root.SetActive(false);
            if (PlayerRig.I != null && PlayerRig.I.Cam != null) PlayerRig.I.Cam.enabled = true;
            Release();
        }

        void Build()
        {
            root = new GameObject("Story");
            root.transform.SetParent(transform, false);
            root.transform.position = Site;
            var go = new GameObject("StoryCamera");
            go.transform.SetParent(root.transform, false);
            cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 80f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.depth = -20;
            cam.enabled = false;      // until it has somewhere to draw
        }

        static Transform Piece(Transform under, MetalBuilder shape, out MetalPart part, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(under, false);
            part = MetalPart.Add(go, shape);
            return go.transform;
        }

        (GameObject go, List<(SetPiece piece, Transform at, MetalPart part)> pieces) SetOf(Place p)
        {
            if (sets.TryGetValue(p, out var s)) return s;
            s = (new GameObject(p.ToString()), new List<(SetPiece, Transform, MetalPart)>());
            s.go.transform.SetParent(root.transform, false);
            foreach (SetPiece piece in Sets.Of(p))
            {
                Transform t = Piece(s.go.transform, piece.Shape, out MetalPart part, piece.Kind.ToString());
                t.localPosition = piece.At;
                s.pieces.Add((piece, t, part));
            }
            sets[p] = s;
            return s;
        }

        void Fill(Scene scene)
        {
            if (people != null) Destroy(people);
            people = new GameObject("People");
            people.transform.SetParent(root.transform, false);
            bodies.Clear();
            robots.Clear();
            if (Sets.Robot(scene.Place, true, out Vector3 at, out float yaw)) Robot(Workshop.Make(Garage.Robot), at, yaw);
            if (scene.Fighter != null && Sets.Robot(scene.Place, false, out at, out yaw)) Robot(Workshop.Fighter(scene.Fighter), at, yaw);
            foreach (Actor a in Tableau.Actors)
            {
                var b = new Body { Actor = a, Root = new GameObject(a.Who.ToString()).transform };
                b.Root.SetParent(people.transform, false);
                Figure f = a.Figure;
                MetalPart part;
                Vector3 s = Vector3.one * f.Scale;
                Piece(b.Root, f.Body, out part, "Body").localScale = s;
                b.Parts.Add(part);
                for (int i = 0; i < 2; i++)
                {
                    b.Arm[i] = Piece(b.Root, f.Arm[i], out part, "Arm");
                    b.Arm[i].localPosition = f.Shoulder[i] * f.Scale;
                    b.Arm[i].localScale = s;
                    b.Parts.Add(part);
                }
                b.Head = Piece(b.Root, f.Head, out part, "Head");
                b.Head.localScale = s * f.HeadScale;
                b.Parts.Add(part);
                b.Jaw = Piece(b.Head, f.Jaw, out part, "Jaw");
                b.Jaw.localPosition = Figure.JawPivot;
                b.Parts.Add(part);
                b.Eyes = Piece(b.Head, f.Eyes, out part, "Eyes");
                b.Eyes.localPosition = Figure.EyePivot;
                b.Parts.Add(part);
                bodies.Add(b);
            }
        }

        void Robot(RobotDef d, Vector3 at, float yaw)
        {
            if (d == null) return;
            var turn = new GameObject(d.Name).transform;
            turn.SetParent(people.transform, false);
            turn.localPosition = at;
            turn.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Pose q = Rigging.Stand(d, false);
            foreach (PartSpec p in d.Parts)
            {
                int a = (int)p.Anchor;
                Transform t = Piece(turn, p.Shape, out MetalPart part, p.Anchor.ToString());
                t.localPosition = q.Pos[a];
                t.localRotation = q.Rot[a];
                t.localScale = q.ScaleOf(p);
                robots.Add(part);
            }
        }

        public void Step(float dt, float mouth)
        {
            if (!Open) return;
            Tableau.Step(dt, mouth);
            Follow();
        }

        void Follow()
        {
            Tableau t = Tableau;
            foreach (var (piece, at, part) in SetOf(t.Scene.Place).pieces)
            {
                part.Tint = t.TintOf(piece);
                if (piece.Kind == PieceKind.Still || piece.Kind == PieceKind.Lamp) continue;
                at.localPosition = t.MoveOf(piece);
                Vector3 size = t.SizeOf(piece);
                bool there = size.x > 0.01f;
                if (at.gameObject.activeSelf != there) at.gameObject.SetActive(there);
                if (there) at.localScale = size;
            }
            foreach (MetalPart r in robots) r.Tint = t.Light * t.Back;
            foreach (Body b in bodies)
            {
                Actor a = b.Actor;
                if (b.Root.gameObject.activeSelf != a.Visible) b.Root.gameObject.SetActive(a.Visible);
                if (!a.Visible) continue;
                Figure f = a.Figure;
                b.Root.localPosition = a.Pos;
                b.Root.localRotation = Quaternion.Euler(0f, a.Yaw, a.Sway);
                for (int i = 0; i < 2; i++)
                {
                    b.Arm[i].localPosition = f.Shoulder[i] * f.Scale + Vector3.up * a.Breath;
                    b.Arm[i].localRotation = Quaternion.Euler((i == 1 ? a.Reach * 34f : 0f) + a.Gesture * (i == 1 ? 1f : 0.4f), 0f, 0f);
                }
                Quaternion hq = Quaternion.Euler(a.HeadPitch, a.HeadYaw, 0f);
                b.Head.localRotation = hq;
                b.Head.localPosition = f.Neck * f.Scale + hq * new Vector3(0f, f.EyeLift * f.Scale * f.HeadScale, 0f) + Vector3.up * a.Breath;
                b.Jaw.localRotation = Quaternion.Euler(-a.Jaw, 0f, 0f);
                b.Eyes.localScale = new Vector3(1f, 1f - a.Blink * 0.9f, 1f);
                foreach (MetalPart p in b.Parts) p.Tint = a.Tint * t.Light;
            }
            cam.transform.localPosition = t.CamPos;
            cam.transform.localRotation = Quaternion.LookRotation(t.CamLook - t.CamPos, Vector3.up);
        }

        void LateUpdate()
        {
            if (!Open) return;
            Shader.SetGlobalFloat(DrunkId, 0f);     // the pilot's eye may be failing; these are people's
            float line = Screen.height / Ui.RefHeight;
            bool chunky = PixelView.I == null || PixelView.I.On;
            int k = chunky ? Mathf.Max(1, Mathf.RoundToInt(Screen.height / PixelView.Lines)) : 1;
            int w = Mathf.Max(64, Screen.width / k), h = Mathf.Max(32, Mathf.RoundToInt(Tall * line / k));
            if (rt == null || rt.width != w || rt.height != h)
            {
                Release();
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, antiAliasing = 1, name = "Story" };
                rt.Create();
                cam.targetTexture = rt;
                cam.enabled = true;
            }
            // The shots are laid out for a picture two and a half times as wide as tall; a squarer window sees more height.
            float half = Mathf.Tan(Tableau.Fov * 0.5f * Mathf.Deg2Rad) * Mathf.Clamp(2.5f * h / w, 1f, 1.4f);
            cam.fieldOfView = 2f * Mathf.Atan(half) * Mathf.Rad2Deg;
        }

        void Release()
        {
            if (cam != null) { cam.targetTexture = null; cam.enabled = false; }
            if (rt == null) return;
            rt.Release();
            Destroy(rt);
            rt = null;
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
