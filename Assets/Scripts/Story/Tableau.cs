using System.Collections.Generic;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>One person standing in a scene: where they are, where they're looking, how lit they are.</summary>
    public sealed class Actor
    {
        public Who Who;
        public Figure Figure;
        public Vector3 Home;
        public float Yaw;
        public bool Present, Friend;
        /// <summary>Which way they come in from and go out to, and how long it takes.</summary>
        public Vector3 Door;
        public float Walk = 1.5f;
        /// <summary>0 out of sight at the side .. 1 on their mark.</summary>
        public float Here;
        public float HeadYaw, HeadPitch, Jaw, Blink, Tint = 0.8f, Reach, Sway, Breath, Gesture;

        internal float WantYaw, WantPitch, WantTint = 0.8f, WantReach, blinkIn = 2f, blinkFor, phase;

        public float Side => Home.x < -0.05f ? -1f : 1f;
        public Vector3 Pos
        {
            get
            {
                float k = Mathf.SmoothStep(0f, 1f, Here);
                float step = Here > 0f && Here < 1f ? Mathf.Abs(Mathf.Sin(Here * 9f * Walk)) * 0.025f : 0f;
                return Home + Door * (1f - k) + new Vector3(0f, step, 0f);
            }
        }
        /// <summary>Between the eyes.</summary>
        public Vector3 Eye => Pos + new Vector3(0f, Figure.EyeY, -0.05f);
        public bool Visible => Present || Here > 0.01f;
    }

    /// <summary>
    /// The staging of a scene (RSB-T49), with nothing drawn: who stands where, who looks at whom, where the camera goes for
    /// each line and how it drifts, how the lights sit. The stage in the game and the picture tool both follow this, so a
    /// still shows what a player sees. Everything eases; nothing here can flash.
    /// </summary>
    public sealed class Tableau
    {
        public Scene Scene { get; private set; }
        public readonly List<Actor> Actors = new List<Actor>();
        public Vector3 CamPos, CamLook;
        public float Fov = 30f;
        /// <summary>How brightly the place behind the people is lit.</summary>
        public float Back { get; private set; } = 0.8f;
        public float Light { get; private set; } = 1f;
        /// <summary>0 shut .. 1 up.</summary>
        public float Door { get; private set; }
        public float Flame { get; private set; }
        public float Star = 0.6f;
        public float Clock { get; private set; }

        Vector3 shotPos, shotLook, drift;
        float shotFov, shotTime, wantBack = 0.8f, wantLight = 1f, burnFor;
        bool opening, wide;
        Actor speaker;
        Who lastSpeaker;
        int line;

        /// <param name="friends">Who stands with Nine by now, for the places where they'd be.</param>
        public void Begin(Scene scene, IList<Who> friends)
        {
            Scene = scene;
            Actors.Clear();
            Clock = 0f;
            Door = Flame = burnFor = 0f;
            opening = false;
            Light = 0f;
            wantLight = 1f;
            speaker = null;
            lastSpeaker = Who.None;
            line = 0;

            var entering = new HashSet<Who>();
            foreach (Beat b in scene.Beats) if (b.Kind == BeatKind.Enter) entering.Add(b.Who);
            float[] x = Marks(scene.Cast);
            for (int i = 0; i < scene.Cast.Length; i++)
            {
                Who w = scene.Cast[i];
                bool here = !entering.Contains(w);
                Add(w, new Vector3(x[i], 0f, Depth(scene.Place) + 0.13f * x[i] * x[i] + (scene.Cast.Length > 5 && i % 2 == 1 && scene.Cast[i] != Who.Bram ? 0.42f : 0f)), here, false);
            }
            if (friends != null && !scene.Empty) PlaceFriends(friends);
            Wide(true);
            Cut();
        }

        static float Depth(Place p) => p == Place.Corner ? 0.75f : p == Place.Hatch ? 0.35f : 0f;

        static float Room(Who w) => w == Who.Vey ? 0.62f : w == Who.Thole ? 0.58f : w == Who.Dray ? 0.52f : w == Who.Wren ? 0.4f : w == Who.Vantongeren ? 0.5f : 0.45f;

        static float[] Marks(Who[] cast)
        {
            var x = new float[cast.Length];
            float at = 0f;
            for (int i = 0; i < cast.Length; i++)
            {
                if (i > 0)
                {
                    bool twins = cast[i - 1] == Who.Jory && cast[i] == Who.Bram || cast[i - 1] == Who.Bram && cast[i] == Who.Jory;
                    at += twins ? 0.74f : Room(cast[i - 1]) + Room(cast[i]);
                }
                x[i] = at;
            }
            float squeeze = at > 5.4f ? 5.4f / at : 1f;       // a crowd stands closer
            for (int i = 0; i < x.Length; i++) x[i] = (x[i] - at * 0.5f) * squeeze;
            return x;
        }

        Actor Add(Who w, Vector3 at, bool here, bool friend)
        {
            var a = new Actor
            {
                Who = w, Figure = Cast.Of(w), Home = at, Present = here, Here = here ? 1f : 0f, Friend = friend,
                Yaw = friend ? 0f : Mathf.Atan2(at.x, 2.9f) * Mathf.Rad2Deg, phase = (int)w * 1.37f, blinkIn = 1f + (int)w * 0.31f
            };
            // At the hatch, going is going outside.
            bool outside = Scene.Place == Place.Hatch;
            a.Door = outside ? new Vector3(-at.x * 0.7f, -0.35f, 6.5f) : new Vector3(a.Side * 3.4f, 0f, 0.5f);
            if (outside) a.Walk = 5f;
            Actors.Add(a);
            return a;
        }

        /// <summary>Your corner fills up with the people you've beaten.</summary>
        void PlaceFriends(IList<Who> friends)
        {
            if (Scene.Place != Place.Well && Scene.Place != Place.Corner) return;
            var here = new List<Who>();
            foreach (Who w in friends) if (!Scene.Has(w)) here.Add(w);
            for (int i = 0; i < here.Count; i++)
            {
                Vector3 at;
                if (Scene.Place == Place.Well) at = new Vector3(-2.95f - (i / 2) * 0.62f - (i % 2) * 0.3f, 0f, 1.35f + (i % 2) * 0.75f + (i / 2) * 0.12f);
                else
                {
                    // Behind the ropes, out from the middle to both sides.
                    int step = (i + 2) / 2;
                    at = new Vector3((i % 2 == 0 ? 1f : -1f) * step * 0.6f + 0.35f, 0.04f + (step % 2) * 0.07f, 1.4f + (step % 2) * 0.42f);
                    if (at.x < -1.35f) at = new Vector3(1.6f + step * 0.42f, 0.1f, 1.75f);
                }
                Actor a = Add(here[i], at, true, true);
                a.Yaw = Scene.Place == Place.Well ? -28f : at.x * 9f;
                a.Tint = a.WantTint = 0.6f;
            }
        }

        public Actor Find(Who w)
        {
            foreach (Actor a in Actors) if (a.Who == w) return a;
            return null;
        }

        // ---------------------------------------------------------------- what each beat does to the picture

        public void Apply(Beat b)
        {
            Actor a = b.Who != Who.None ? Find(b.Who) : null;
            foreach (Actor o in Actors) o.WantReach = 0f;
            switch (b.Kind)
            {
                case BeatKind.Say: Line(b, a); break;
                case BeatKind.Do:
                    if (a != null)
                    {
                        a.WantReach = 1f;
                        Look(a, null);
                        Medium(a, null, 2.0f);
                        Focus(a);
                    }
                    speaker = null;
                    break;
                case BeatKind.Choose:
                    speaker = null;
                    if (a != null) { Look(a, null); Medium(a, null, 1.75f); Focus(a); }
                    break;
                case BeatKind.Enter:
                    if (a != null) { a.Present = true; foreach (Actor o in Actors) if (o != a) Turn(o, a.Home + Vector3.up * a.Figure.EyeY); }
                    speaker = null;
                    Wide(false);
                    break;
                case BeatKind.Leave:
                    if (a != null) a.Present = false;
                    speaker = null;
                    Wide(false);
                    break;
                case BeatKind.Wide:
                case BeatKind.Caption:
                    speaker = null;
                    if (!wide) Wide(false);
                    break;
                case BeatKind.Light: wantLight = b.Level; break;
                case BeatKind.Open: opening = true; speaker = null; Wide(false); break;
                case BeatKind.Burn: burnFor = 9f; speaker = null; Lamp(); break;
            }
        }

        void Line(Beat b, Actor a)
        {
            line++;
            if (a == null) { speaker = null; if (!wide) Wide(false); foreach (Actor o in Actors) o.WantTint = 0.72f; return; }
            Actor to = null;
            if (!b.ToNine)
            {
                to = Find(lastSpeaker);
                if (to == null || to == a || !to.Present || to.Friend) to = Nearest(a);
            }
            Look(a, to);
            speaker = a;
            bool first = wide && shotTime < 4.5f && line == 1;
            if (!first)
            {
                bool close = b.Text.Length < 46 && line % 3 != 0;
                if (!b.ToNine && to != null && line % 5 == 3 && Mathf.Abs(to.Home.x - a.Home.x) < 1.25f) Two(a, to);
                else if (lastSpeaker != a.Who || wide || line % 4 == 0) Medium(a, to, close ? 1.42f : 1.95f);
            }
            Focus(a);
            lastSpeaker = a.Who;
        }

        Actor Nearest(Actor a)
        {
            Actor best = null;
            foreach (Actor o in Actors)
                if (o != a && o.Present && !o.Friend && (best == null || Mathf.Abs(o.Home.x - a.Home.x) < Mathf.Abs(best.Home.x - a.Home.x))) best = o;
            return best;
        }

        /// <summary>Everyone watches whoever is speaking, who watches the one spoken to, or Nine.</summary>
        void Look(Actor a, Actor to)
        {
            foreach (Actor o in Actors) if (o != a) Turn(o, a.Home + Vector3.up * a.Figure.EyeY);
            if (to != null) Turn(a, to.Home + Vector3.up * to.Figure.EyeY);
            else { a.WantYaw = float.NaN; a.WantPitch = 0f; }      // follows the camera
        }

        static void Turn(Actor a, Vector3 at)
        {
            Vector3 d = at - (a.Home + Vector3.up * a.Figure.EyeY);
            // Nobody turns their back on the room: a glance, not a stare.
            float yaw = Mathf.Atan2(-d.x, -Mathf.Min(d.z, -0.55f)) * Mathf.Rad2Deg - a.Yaw;
            a.WantYaw = Mathf.Clamp(yaw, -36f, 36f);
            a.WantPitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude + 0.5f) * Mathf.Rad2Deg, -13f, 13f);
        }

        void Focus(Actor a)
        {
            foreach (Actor o in Actors) o.WantTint = o == a ? 1.16f : o.Friend ? 0.52f : 0.68f;
            wantBack = wide ? 0.85f : 0.66f;
        }

        // ---------------------------------------------------------------- where the camera goes

        void Shot(Vector3 pos, Vector3 look, float fov, Vector3 move, bool isWide)
        {
            shotPos = pos;
            shotLook = look;
            shotFov = fov;
            drift = move;
            shotTime = 0f;
            wide = isWide;
        }

        void Wide(bool first)
        {
            foreach (Actor o in Actors) o.WantTint = o.Friend ? 0.72f : 0.95f;
            wantBack = 0.95f;
            switch (Scene.Place)
            {
                case Place.Well: Shot(new Vector3(first ? 0.9f : -0.7f, 1.35f, -6.1f), new Vector3(-0.15f, 1.62f, 3f), 31f, new Vector3(first ? -0.05f : 0.05f, 0f, 0.1f), true); break;
                case Place.Corner: Shot(new Vector3(0.15f, 1.0f, -2.5f), new Vector3(0.2f, 1.36f, 2f), 33f, new Vector3(0.03f, 0.01f, 0.04f), true); break;
                case Place.Shop: Shot(new Vector3(first ? -1.1f : 0.8f, 1.5f, -5.3f), new Vector3(0.1f, 1.38f, 2f), 30f, new Vector3(first ? 0.07f : -0.06f, 0f, 0.06f), true); break;
                case Place.Gallery: Shot(new Vector3(first ? 1.3f : -0.9f, 1.15f, -5.9f), new Vector3(0f, 1.85f, 3f), 32f, new Vector3(first ? -0.07f : 0.06f, 0.02f, 0.05f), true); break;
                case Place.Window: Shot(new Vector3(first ? -0.6f : 0.5f, 1.3f, -5.0f), new Vector3(0.12f, 1.72f, 3f), 33f, new Vector3(first ? 0.05f : -0.05f, 0f, 0.08f), true); break;
                default: Shot(new Vector3(0f, 1.25f, -4.3f), new Vector3(0f, 1.38f, 3f), 33f, new Vector3(0f, 0.01f, 0.07f), true); break;
            }
        }

        void Medium(Actor a, Actor to, float away)
        {
            Vector3 eye = a.Home + new Vector3(0f, a.Figure.EyeY, 0f);
            float side = to != null ? Mathf.Sign(to.Home.x - a.Home.x) : 0f;
            // Round toward whoever they're speaking to, so the face stays open to us, with room left on that side.
            float turn = to != null ? side * 15f : -a.Side * 5f;
            if (Scene.Place == Place.Corner) turn *= 0.4f;
            Vector3 dir = Quaternion.Euler(0f, -turn, 0f) * new Vector3(0f, 0f, -1f);
            float low = a.Who == Who.Vey || a.Who == Who.Abara || a.Who == Who.Vantongeren ? -0.14f : a.Who == Who.Wren ? 0.03f : -0.03f;
            Vector3 aim = eye + new Vector3(side * 0.13f * away, -0.055f * away, 0f);
            Shot(eye + dir * away + new Vector3(0f, low, 0f), aim, 24f, dir * -0.014f + new Vector3(side * -0.012f, 0f, 0f), false);
        }

        void Two(Actor a, Actor b)
        {
            float x = (a.Home.x + b.Home.x) * 0.5f, y = (a.Figure.EyeY + b.Figure.EyeY) * 0.5f, gap = Mathf.Abs(a.Home.x - b.Home.x);
            Shot(new Vector3(x + 0.12f, y - 0.05f, a.Home.z - 2.2f - gap * 0.6f), new Vector3(x, y - 0.13f, a.Home.z), 27f, new Vector3(-0.02f, 0f, 0.02f), false);
        }

        void Lamp()
        {
            foreach (Actor o in Actors) o.WantTint = 0.7f;
            wantBack = 0.7f;
            Shot(new Vector3(-1.9f, 1.5f, -2.0f), new Vector3(-2.35f, 1.42f, 0.75f), 27f, new Vector3(-0.03f, 0f, 0.05f), false);
        }

        /// <summary>Straight to where this shot is going, with no easing.</summary>
        void Cut()
        {
            CamPos = shotPos;
            CamLook = shotLook;
            Fov = shotFov;
            Back = wantBack;
            foreach (Actor a in Actors) a.Tint = a.WantTint;
        }

        // ---------------------------------------------------------------- moving

        /// <param name="mouth">How far open the speaker's mouth is, 0..1.</param>
        public void Step(float dt, float mouth)
        {
            Clock += dt;
            shotTime += dt;
            float t = shotTime, run = 12f * (1f - Mathf.Exp(-t / 12f));       // slows as it goes, and never quite stops
            Fov = shotFov;
            CamPos = shotPos + drift * run;
            CamLook = shotLook + new Vector3(drift.x * run * 0.35f, 0f, 0f);
            Back = Mathf.MoveTowards(Back, wantBack, dt * 0.55f);
            Light = Mathf.MoveTowards(Light, wantLight, dt * 0.6f);
            if (opening) Door = Mathf.MoveTowards(Door, 1f, dt / 4.5f);
            if (burnFor > 0f)
            {
                burnFor -= dt;
                Flame = Mathf.MoveTowards(Flame, burnFor > 3f ? 1f : 0f, dt / 2.6f);
            }
            float ease = 1f - Mathf.Exp(-dt * 5f);
            foreach (Actor a in Actors)
            {
                a.Here = Mathf.MoveTowards(a.Here, a.Present ? 1f : 0f, dt / a.Walk);
                float yaw = a.WantYaw, pitch = a.WantPitch;
                if (float.IsNaN(yaw))
                {
                    Vector3 d = CamPos - a.Eye;
                    yaw = Mathf.Clamp(Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg - a.Yaw, -40f, 40f);
                    pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -12f, 12f);
                }
                bool talks = a == speaker;
                float beat = Clock * 1.1f + a.phase;
                if (talks) { yaw += Mathf.Sin(beat * 1.7f) * 2.6f * mouth; pitch += Mathf.Sin(beat * 2.9f) * 2.2f * mouth; }
                a.HeadYaw += (yaw + Mathf.Sin(beat * 0.37f) * 1.5f - a.HeadYaw) * ease;
                a.HeadPitch += (pitch + Mathf.Sin(beat * 0.53f) * 0.8f - a.HeadPitch) * ease;
                a.Jaw += ((talks ? mouth * 5.5f : 0f) - a.Jaw) * (1f - Mathf.Exp(-dt * 22f));
                a.Tint = Mathf.MoveTowards(a.Tint, a.WantTint, dt * 1.6f);
                a.Reach += (a.WantReach - a.Reach) * (1f - Mathf.Exp(-dt * 3.5f));
                a.Gesture += ((talks ? Mathf.Sin(beat * 1.3f) * 5f * (0.4f + mouth) : 0f) - a.Gesture) * (1f - Mathf.Exp(-dt * 4f));
                a.Sway = Mathf.Sin(beat * 0.61f) * 0.55f;
                a.Breath = Mathf.Sin(beat * 1.25f) * 0.0022f;
                a.blinkIn -= dt;
                if (a.blinkIn <= 0f) { a.blinkFor = 0.13f; a.blinkIn = 2.6f + 2.2f * Mathf.Repeat(Clock * 0.618f + a.phase, 1f); }
                a.blinkFor = Mathf.Max(0f, a.blinkFor - dt);
                a.Blink = a.blinkFor > 0f ? 1f : 0f;
            }
        }

        /// <summary>How brightly a piece of the set is drawn. Lamps breathe over seconds and never blink.</summary>
        public float TintOf(SetPiece p)
        {
            switch (p.Kind)
            {
                case PieceKind.Lamp: return Light * (0.86f + 0.12f * Mathf.Sin(Clock * 0.9f + p.Phase)) * (0.75f + 0.25f * Back);
                case PieceKind.Star: return Mathf.Max(Light, 0.4f);
                case PieceKind.Glare: return 0.62f + 0.38f * Light;
                case PieceKind.Flame: return 1f;
                case PieceKind.Crowd: return Light * Back * 0.95f;
                default: return Light * Back;
            }
        }

        public Vector3 MoveOf(SetPiece p)
        {
            if (p.Kind == PieceKind.Door) return p.At + new Vector3(0f, Sets.HatchRise * Mathf.SmoothStep(0f, 1f, Door), 0f);
            if (p.Kind == PieceKind.Crowd) return p.At + new Vector3(Mathf.Sin(Clock * 0.5f + p.Phase) * 0.018f, 0f, 0f);
            return p.At;
        }

        public Vector3 SizeOf(SetPiece p)
        {
            if (p.Kind == PieceKind.Crowd && Scene.Empty) return default;
            if (p.Kind == PieceKind.Star) { float k = Star * (1f + 0.02f * Mathf.Sin(Clock * 1.3f)); return new Vector3(k, k, k); }
            if (p.Kind == PieceKind.Flame) return new Vector3(Flame * (1f + 0.08f * Mathf.Sin(Clock * 3.1f)), Flame * (1f + 0.12f * Mathf.Sin(Clock * 2.3f + 1f)), Flame);
            return new Vector3(1f, 1f, 1f);
        }
    }
}
