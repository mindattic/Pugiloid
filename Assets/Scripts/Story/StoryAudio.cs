using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The story's sounds (RSB-T49), made at start-up like the rest of the game's: a soft tick for each speaker as their
    /// words appear, the hum of each place, a few short stings and one slow tune. All quiet, so the words come first.
    /// </summary>
    public sealed class StoryAudio : MonoBehaviour
    {
        public static StoryAudio I { get; private set; }
        const int Rate = 22050;
        const float TwoPi = Mathf.PI * 2f;

        readonly Dictionary<Sting, AudioClip> stings = new Dictionary<Sting, AudioClip>();
        readonly Dictionary<Place, AudioClip> rooms = new Dictionary<Place, AudioClip>();
        AudioClip tick, theme;
        AudioSource[] voices, room;
        AudioSource tune, sting;
        int nextVoice, roomNow;
        float roomWant, tuneWant, tuneLevel;
        readonly float[] roomLevel = new float[2];     // before the sliders (RSB-T97)

        void Awake()
        {
            I = this;
            voices = new AudioSource[4];
            for (int i = 0; i < voices.Length; i++) voices[i] = Source(false);
            room = new[] { Source(true), Source(true) };
            tune = Source(true);
            sting = Source(false);
        }

        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.volume = 0f;
            return s;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < 2; i++)
            {
                roomLevel[i] = Mathf.MoveTowards(roomLevel[i], i == roomNow ? roomWant : 0f, dt * 0.3f);
                room[i].volume = roomLevel[i] * Mixer.Gain(Mixer.Of.Effects);
                if (roomLevel[i] <= 0f && room[i].isPlaying && (i != roomNow || roomWant <= 0f)) room[i].Stop();
            }
            tuneLevel = Mathf.MoveTowards(tuneLevel, tuneWant, dt * 0.12f);
            tune.volume = tuneLevel * Mixer.Gain(Mixer.Of.Music);
            if (tuneLevel <= 0f && tuneWant <= 0f && tune.isPlaying) tune.Stop();
        }

        /// <summary>The sound of a place, crossed over from the last one.</summary>
        public void Room(Place p)
        {
            if (!rooms.TryGetValue(p, out AudioClip c)) rooms[p] = c = Hum(p);
            roomWant = 0.34f;
            if (room[roomNow].clip == c && room[roomNow].isPlaying) return;
            roomNow = 1 - roomNow;
            room[roomNow].clip = c;
            room[roomNow].Play();
        }

        public void Tune(bool on)
        {
            tuneWant = on ? 0.2f : 0f;
            if (!on || tune.isPlaying) return;
            if (theme == null) theme = Theme();
            tune.clip = theme;
            tune.Play();
        }

        public void Quiet()
        {
            roomWant = 0f;
            Tune(false);
        }

        // Low for the old and heavy, high for the young; no two who share a scene are the same.
        static float Pitch(Who w)
        {
            switch (w)
            {
                case Who.Clerk: return 0.92f;
                case Who.Bettany: return 0.8f;
                case Who.Ossian: return 0.66f;
                case Who.Wren: return 1.5f;
                case Who.WrenGrown: return 1.18f;
                case Who.Dov: return 1.06f;
                case Who.Thole: return 0.72f;
                case Who.Dray: return 0.46f;
                case Who.Vantongeren: return 1.26f;
                case Who.Mostyn: return 0.74f;
                case Who.Lisk: return 1.12f;
                case Who.Jory: return 0.9f;
                case Who.Bram: return 0.98f;
                case Who.Vey: return 0.42f;
                case Who.Sunniva: return 1.02f;
                case Who.Abara: return 0.58f;
                case Who.Sharie: return 1.32f;
                default: return 0.86f;
            }
        }

        public void Tick(Who who, int letter)
        {
            if (tick == null) tick = Clip("story tick", Blip());
            AudioSource v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.clip = tick;
            // The letter nudges the pitch, so a line has a tune to it that's the same every time.
            v.pitch = Pitch(who) * (1f + ((letter * 7) % 5 - 2) * 0.022f);
            v.volume = 0.16f * Mixer.Gain(Mixer.Of.Voice);
            v.Play();
        }

        public void Play(Sting s)
        {
            if (s == Sting.Bell) { AudioHub.I.Play(Sfx.Bell, 0.9f, 0.9f); return; }
            if (!stings.TryGetValue(s, out AudioClip c)) stings[s] = c = Clip("story " + s, Make(s));
            sting.clip = c;
            sting.volume = 0.5f * Mixer.Gain(Mixer.Of.Effects);
            sting.pitch = 1f;
            sting.Play();
        }

        // ---------------------------------------------------------------- making them

        static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        static AudioClip Clip(string name, float[] data)
        {
            AudioClip c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static float Tri(float phase)
        {
            float p = Mathf.Repeat(phase, 1f);
            return p < 0.5f ? p * 4f - 1f : 3f - p * 4f;
        }

        static float[] Blip()
        {
            float[] b = Buffer(0.045f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length, s = i / (float)Rate;
                b[i] = (Tri(s * 330f) * 0.7f + Mathf.Sin(s * 660f * TwoPi) * 0.2f) * Mathf.Min(1f, t * 9f) * (1f - t) * (1f - t);
            }
            return b;
        }

        /// <summary>A note that swells and dies away, added in from a time on.</summary>
        static void Note(float[] b, float at, float length, float hz, float loud, float attack = 0.02f, bool wrap = false)
        {
            int from = Mathf.RoundToInt(at * Rate), n = Mathf.RoundToInt(length * Rate);
            for (int i = 0; i < n; i++)
            {
                int k = from + i;
                if (k >= b.Length) { if (!wrap) break; k %= b.Length; }
                float s = i / (float)Rate, t = i / (float)n;
                float env = Mathf.Min(1f, s / attack) * (1f - t) * (1f - t);
                b[k] += (Tri(s * hz) * 0.6f + Mathf.Sin(s * hz * 2.003f * TwoPi) * 0.18f + Mathf.Sin(s * hz * 0.5f * TwoPi) * 0.25f) * env * loud;
            }
        }

        static float[] Make(Sting s)
        {
            float[] b;
            var rng = new System.Random(5 + (int)s);
            float lp = 0f;
            switch (s)
            {
                case Sting.Settle:      // down a step, then home
                    b = Buffer(3.2f);
                    Note(b, 0f, 1.6f, 110f, 0.4f);
                    Note(b, 0f, 1.6f, 164.8f, 0.25f);
                    Note(b, 0.55f, 2.6f, 98f, 0.45f);
                    Note(b, 0.55f, 2.6f, 146.8f, 0.3f);
                    Note(b, 0.55f, 2.6f, 246.9f, 0.18f);
                    return b;
                case Sting.Rise:
                    b = Buffer(5f);
                    float[] up = { 98f, 146.8f, 196f, 246.9f, 293.7f, 392f };
                    for (int i = 0; i < up.Length; i++) Note(b, i * 0.28f, 5f - i * 0.28f, up[i], 0.24f, 0.25f);
                    return b;
                case Sting.Signal:      // a carrier coming up out of noise
                    b = Buffer(2.4f);
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)b.Length, sec = i / (float)Rate;
                        lp += ((float)rng.NextDouble() * 2f - 1f - lp) * 0.22f;
                        float on = Mathf.SmoothStep(0f, 1f, Mathf.Sin(sec * 2.6f * TwoPi) * 2f);
                        b[i] = (lp * 0.35f * (1f - t) + Mathf.Sin(sec * 740f * TwoPi) * 0.16f * on * Mathf.Min(1f, t * 3f)) * Mathf.Min(1f, (1f - t) * 5f);
                    }
                    return b;
                case Sting.Door:
                    b = Buffer(1.3f);
                    for (int i = 0; i < b.Length; i++)
                    {
                        float t = i / (float)b.Length, sec = i / (float)Rate;
                        lp += ((float)rng.NextDouble() * 2f - 1f - lp) * 0.1f;
                        b[i] = lp * 0.7f * Mathf.Exp(-sec * 5f) + Mathf.Sin(sec * (88f - 30f * t) * TwoPi) * 0.6f * Mathf.Exp(-sec * 7f)
                             + Mathf.Sin(sec * 430f * TwoPi) * 0.06f * Mathf.Exp(-sec * 4f);
                    }
                    return b;
                default:
                    b = Buffer(3f);
                    Note(b, 0f, 3f, 55f, 0.6f, 0.15f);
                    Note(b, 0.1f, 2.8f, 58.3f, 0.3f, 0.4f);
                    return b;
            }
        }

        /// <summary>A few seconds of a place, joined end to start so it loops without a seam.</summary>
        static AudioClip Hum(Place p)
        {
            const float Length = 6f, Join = 1f;
            float hz = p == Place.Shop ? 60f : p == Place.Gallery ? 48f : p == Place.Window ? 36f : p == Place.Hatch ? 42f : 54f;
            float air = p == Place.Window ? 0.028f : p == Place.Hatch ? 0.12f : p == Place.Shop ? 0.06f : 0.045f;
            float hiss = p == Place.Hatch ? 0.55f : p == Place.Window ? 0.5f : 0.6f;
            var rng = new System.Random(31 + (int)p);
            float[] raw = Buffer(Length + Join);
            float lp = 0f, slow = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float s = i / (float)Rate;
                lp += ((float)rng.NextDouble() * 2f - 1f - lp) * air;
                slow += (lp - slow) * 0.02f;
                raw[i] = (lp - slow) * hiss + Mathf.Sin(s * hz * TwoPi) * 0.16f + Mathf.Sin(s * hz * 2f * TwoPi) * 0.05f * (0.7f + 0.3f * Mathf.Sin(s * TwoPi / 3f));
                // The workshop has a clock on the wall, and the Well still drips.
                if (p == Place.Shop) raw[i] += Tap(s, 1f, 0f, 1900f, 90f) * 0.05f;
                if (p == Place.Well || p == Place.Corner) raw[i] += (Tap(s, 3f, 0.8f, 940f, 26f) + Tap(s, 6f, 2.35f, 1250f, 26f)) * 0.07f;
            }
            int n = Mathf.RoundToInt(Length * Rate), j = raw.Length - n;
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float k = i < j ? i / (float)j : 1f;
                b[i] = i < j ? raw[i] * k + raw[n + i] * (1f - k) : raw[i];
            }
            return Clip("story room " + p, b);
        }

        static float Tap(float s, float every, float at, float hz, float fade)
        {
            float t = Mathf.Repeat(s - at, every);
            return t < 0.3f ? Mathf.Sin(t * hz * TwoPi) * Mathf.Exp(-t * fade) : 0f;
        }

        /// <summary>Sixteen slow bars: three notes and a rest, over a bass that only moves every other bar.</summary>
        static AudioClip Theme()
        {
            const float Bar = 2.4f;
            float[] bass = { 55f, 55f, 43.7f, 43.7f, 65.4f, 65.4f, 49f, 49f };
            float[,] line =
            {
                { 220f, 261.6f, 329.6f }, { 293.7f, 0f, 261.6f }, { 220f, 261.6f, 349.2f }, { 329.6f, 0f, 0f },
                { 196f, 261.6f, 329.6f }, { 392f, 0f, 329.6f }, { 293.7f, 246.9f, 0f }, { 196f, 0f, 0f },
                { 220f, 261.6f, 329.6f }, { 440f, 0f, 392f }, { 349.2f, 329.6f, 261.6f }, { 293.7f, 0f, 0f },
                { 261.6f, 329.6f, 392f }, { 329.6f, 0f, 293.7f }, { 246.9f, 0f, 196f }, { 220f, 0f, 0f }
            };
            float[] b = Buffer(Bar * 16f);
            for (int i = 0; i < 16; i++)
            {
                Note(b, i * Bar, Bar * 2f, bass[i % 8], 0.3f, 0.5f, true);
                for (int k = 0; k < 3; k++) if (line[i, k] > 0f) Note(b, i * Bar + k * Bar * 0.25f, 2.6f, line[i, k], 0.2f, 0.03f, true);
            }
            return Clip("story theme", b);
        }
    }
}
