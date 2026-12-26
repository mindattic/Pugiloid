using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    public enum Sfx { Whoosh, Hit, HeavyHit, Block, Armor, Chirp, Bell, Count, Clink, Crash, Rush, Dodge, Ready, Select, Fanfare, Lose, Hurt, Cheer, Back, Danger, Advance }

    /// <summary>
    /// Every sound is synthesized at start-up (RSB-T2) in a piezo-buzzer spirit: square waves, noise and short
    /// envelopes. One original loop per music track comes from a small step sequencer; the crowd is a slow,
    /// swelling filtered-noise loop under everything during a bout.
    /// </summary>
    public sealed class AudioHub : MonoBehaviour
    {
        public static AudioHub I { get; private set; }
        const int Rate = 22050;
        const float TwoPi = Mathf.PI * 2f;
        const string MuteKey = "scrapjockey.mute";

        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        readonly Dictionary<int, AudioClip> music = new Dictionary<int, AudioClip>();
        readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();
        AudioSource[] voices;
        AudioSource musicSource, crowdSource;
        int next;
        float crowdTarget, crowdLevel;
        const float MusicVolume = 0.32f;

        public bool Muted { get; private set; }

        void Awake()
        {
            I = this;
            voices = new AudioSource[14];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.volume = MusicVolume * Mixer.Gain(Mixer.Of.Music);
            crowdSource = gameObject.AddComponent<AudioSource>();
            crowdSource.loop = true;
            crowdSource.volume = 0f;
            BuildEffects();
            crowdSource.clip = BuildCrowd();
            crowdSource.Play();
            Muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            ApplyMaster();
        }

        void Update()
        {
            crowdLevel = Mathf.MoveTowards(crowdLevel, crowdTarget, Time.unscaledDeltaTime * 0.6f);
            crowdSource.volume = crowdLevel * Mixer.Gain(Mixer.Of.Effects);
            musicSource.volume = MusicVolume * Mixer.Gain(Mixer.Of.Music);
        }

        /// <summary>The master slider, or nothing while it's muted (RSB-T97).</summary>
        public void ApplyMaster() => AudioListener.volume = Muted ? 0f : Mixer.Gain(Mixer.Of.Master);

        /// <summary>The sliders and what they come to, for the log.</summary>
        public string Levels => "master " + Mixer.Get(Mixer.Of.Master) + " effects " + Mixer.Get(Mixer.Of.Effects) + " music " + Mixer.Get(Mixer.Of.Music) +
            " voices " + Mixer.Get(Mixer.Of.Voice) + "; playing at " + AudioListener.volume.ToString("0.00") + ", crowd " + crowdSource.volume.ToString("0.000") + " of " +
            crowdLevel.ToString("0.000") + ", music " + musicSource.volume.ToString("0.000") + ", announcers " + Ringside.I.Volume.ToString("0.000") + (Muted ? ", muted" : "");

        public void ToggleMute()
        {
            Muted = !Muted;
            ApplyMaster();
            PlayerPrefs.SetInt(MuteKey, Muted ? 1 : 0);
        }

        /// <summary>0 = silent, 1 = a full house roaring.</summary>
        public void Crowd(float level) => crowdTarget = Mathf.Clamp01(level) * 0.5f * House;
        /// <summary>How many there are to make a noise, 0..1 (RSB-T92).</summary>
        public float House = 1f;

        public void Play(Sfx s, float volume = 1f, float pitch = 1f)
        {
            if (!clips.TryGetValue(s, out AudioClip c)) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(s, out float t) && now - t < 0.025f) return;
            lastPlayed[s] = now;
            AudioSource v = voices[next];
            next = (next + 1) % voices.Length;
            v.clip = c;
            v.volume = volume * Mixer.Gain(Mixer.Of.Effects);
            v.pitch = pitch * Random.Range(0.97f, 1.03f);
            v.Play();
        }

        /// <summary>0..2 bout loops, 3 the title, 4 the champion's bout.</summary>
        public void PlayMusic(int track)
        {
            if (!music.TryGetValue(track, out AudioClip c))
            {
                c = BuildSong(track);
                music[track] = c;
            }
            if (musicSource.clip == c && musicSource.isPlaying) return;
            musicSource.clip = c;
            musicSource.Play();
        }

        public void StopMusic() => musicSource.Stop();

        // ---------------------------------------------------------------- effects

        static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        static AudioClip Clip(string name, float[] data)
        {
            AudioClip c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static float Square(float phase) => (phase % 1f) < 0.5f ? 1f : -1f;
        static float Pulse(float phase, float width) => (phase % 1f) < width ? 1f : -1f;

        void BuildEffects()
        {
            var rng = new System.Random(11);
            float Noise() => (float)rng.NextDouble() * 2f - 1f;
            float[] b; float ph, lp;

            // Whoosh: a short band of noise sweeping down - a fist cutting the air.
            b = Buffer(0.14f); lp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                lp += (Noise() - lp) * Mathf.Lerp(0.45f, 0.08f, t);
                b[i] = lp * Mathf.Sin(t * Mathf.PI) * 0.55f;
            }
            clips[Sfx.Whoosh] = Clip("whoosh", b);

            // Hit: a low thump with a crunchy noise click on top.
            clips[Sfx.Hit] = Clip("hit", Thump(0.16f, 140f, 60f, 0.55f, 0.35f, rng));
            clips[Sfx.HeavyHit] = Clip("heavy", Thump(0.32f, 120f, 38f, 0.75f, 0.5f, rng));
            clips[Sfx.Hurt] = Clip("hurt", Thump(0.28f, 90f, 30f, 0.8f, 0.6f, rng));

            // Block: two detuned square partials ringing like struck plate.
            b = Buffer(0.18f); ph = 0; float ph2 = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                ph += 1180f / Rate; ph2 += 1630f / Rate;
                b[i] = (Square(ph) * 0.5f + Square(ph2) * 0.35f + Noise() * 0.3f * Mathf.Exp(-t * 30f)) * Mathf.Exp(-t * 9f) * 0.22f;
            }
            clips[Sfx.Block] = Clip("block", b);

            // Armor: a higher, longer clang - a punch glancing off plate it can't dent.
            b = Buffer(0.4f); ph = 0; ph2 = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                ph += 2210f / Rate; ph2 += 3070f / Rate;
                b[i] = (Square(ph) * 0.4f + Square(ph2) * 0.3f) * Mathf.Exp(-t * 7f) * 0.18f;
            }
            clips[Sfx.Armor] = Clip("armor", b);

            // Chirp: the high piezo beep a robot's fist gives while it winds up.
            b = Buffer(0.09f); ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                ph += Mathf.Lerp(2400f, 3100f, t) / Rate;
                b[i] = Square(ph) * 0.12f * (1f - t);
            }
            clips[Sfx.Chirp] = Clip("chirp", b);

            // Bell: inharmonic partials with a long ring.
            b = Buffer(1.6f);
            float[] partials = { 1f, 2.76f, 5.4f, 8.93f };
            float[] amps = { 0.5f, 0.3f, 0.18f, 0.1f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float v = 0;
                for (int k = 0; k < partials.Length; k++)
                    v += Mathf.Sin(TwoPi * 620f * partials[k] * t) * amps[k] * Mathf.Exp(-t * (1.6f + k * 1.4f));
                b[i] = v * 0.4f;
            }
            clips[Sfx.Bell] = Clip("bell", b);

            // Count: a flat square beep for each number of a count.
            b = Buffer(0.22f); ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                ph += 880f / Rate;
                b[i] = Pulse(ph, 0.25f) * 0.16f * Mathf.Clamp01((1f - t) * 6f);
            }
            clips[Sfx.Count] = Clip("count", b);

            // Clink: a part snapping into its socket.
            b = Buffer(0.07f); ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                ph += 1900f / Rate;
                b[i] = (Square(ph) * 0.5f + Noise() * 0.5f) * Mathf.Exp(-t * 9f) * 0.2f;
            }
            clips[Sfx.Clink] = Clip("clink", b);

            // Crash: a long rattle of falling scrap.
            b = Buffer(1.1f); lp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                lp += (Noise() - lp) * 0.5f;
                float rattle = Mathf.Sin(t * 70f) > 0.6f ? 1f : 0.35f;
                b[i] = lp * rattle * Mathf.Exp(-t * 3f) * 0.6f;
            }
            clips[Sfx.Crash] = Clip("crash", b);

            // Rush: a stuttering engine rev.
            b = Buffer(0.35f); ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                ph += Mathf.Lerp(180f, 520f, t) / Rate;
                b[i] = Square(ph) * (Mathf.Sin(t * 120f) > 0f ? 1f : 0.3f) * 0.14f;
            }
            clips[Sfx.Rush] = Clip("rush", b);

            // Dodge: a soft quick swish.
            b = Buffer(0.12f); lp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                lp += (Noise() - lp) * 0.12f;
                b[i] = lp * Mathf.Sin(t * Mathf.PI) * 0.7f;
            }
            clips[Sfx.Dodge] = Clip("dodge", b);

            clips[Sfx.Ready] = Clip("ready", Arp(new[] { 0, 7, 12, 19 }, 0.05f, 660f, 0.12f));
            clips[Sfx.Select] = Clip("select", Arp(new[] { 0, 12 }, 0.04f, 880f, 0.1f));
            clips[Sfx.Fanfare] = Clip("fanfare", Arp(new[] { 0, 4, 7, 12, 7, 12, 16, 19, 24, 24, 24 }, 0.1f, 392f, 0.13f));
            clips[Sfx.Lose] = Clip("lose", Arp(new[] { 12, 11, 7, 6, 3, 0, 0 }, 0.16f, 330f, 0.13f));
            clips[Sfx.Back] = Clip("back", Arp(new[] { 12, 0 }, 0.04f, 880f, 0.1f));
            clips[Sfx.Danger] = Clip("danger", Arp(new[] { 7, 0, 7, 0 }, 0.07f, 988f, 0.09f));
            clips[Sfx.Advance] = Clip("advance", Arp(new[] { 0, 5, 9, 12 }, 0.06f, 523f, 0.11f));

            // Cheer: a burst of crowd noise with a rising swell.
            b = Buffer(1.4f); lp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                lp += (Noise() - lp) * 0.3f;
                float env = Mathf.Min(1f, t * 6f) * Mathf.Exp(-t * 2f);
                b[i] = lp * env * (0.7f + 0.3f * Mathf.Sin(t * 40f)) * 0.6f;
            }
            clips[Sfx.Cheer] = Clip("cheer", b);
        }

        static float[] Thump(float seconds, float f0, float f1, float vol, float crunch, System.Random rng)
        {
            float[] b = Buffer(seconds);
            float ph = 0, lp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                ph += Mathf.Lerp(f0, f1, t) / Rate;
                lp += ((float)rng.NextDouble() * 2f - 1f - lp) * 0.6f;
                b[i] = (Square(ph) * 0.6f * Mathf.Exp(-t * 5f) + lp * crunch * Mathf.Exp(-t * 18f)) * vol * 0.5f;
            }
            return b;
        }

        static float[] Arp(int[] semis, float step, float root, float vol)
        {
            float[] b = Buffer(step * semis.Length + 0.12f);
            float ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                int n = Mathf.Min(semis.Length - 1, (int)(t / step));
                float f = root * Mathf.Pow(2f, semis[n] / 12f);
                ph += f / Rate;
                float local = Mathf.Clamp01((t - n * step) / step);
                float env = (1f - local * 0.5f) * Mathf.Clamp01((b.Length / (float)Rate - t) * 10f);
                b[i] = Square(ph) * vol * env;
            }
            return b;
        }

        AudioClip BuildCrowd()
        {
            float[] b = Buffer(6f);
            var rng = new System.Random(3);
            float lp = 0, lp2 = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                lp += ((float)rng.NextDouble() * 2f - 1f - lp) * 0.08f;
                lp2 += (lp - lp2) * 0.3f;
                float swell = 0.75f + 0.25f * Mathf.Sin(t / 6f * TwoPi) * Mathf.Sin(t / 3f * TwoPi + 1f);
                b[i] = lp2 * swell * 2.2f;
            }
            // Crossfade the ends so the loop has no click.
            int fade = Rate / 4;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                b[i] = b[i] * k + b[b.Length - fade + i] * (1f - k);
            }
            float[] trimmed = new float[b.Length - fade];
            System.Array.Copy(b, trimmed, trimmed.Length);
            return Clip("crowd", trimmed);
        }

        // ---------------------------------------------------------------- music

        static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

        /// <summary>
        /// An original loop per track: 8 bars of 16th steps. A pulse bass drives the root, a thin lead picks out the
        /// chord, and a kick and hat keep time. Kept quiet - it sits under the crowd and the hits.
        /// </summary>
        AudioClip BuildSong(int track)
        {
            int[] roots; bool[] minor; float bpm; int leadOct; float leadVol; bool sparse = false;
            switch (track)
            {
                case 0: roots = new[] { 45, 45, 41, 43, 45, 45, 48, 47 }; minor = new[] { true, true, false, false, true, true, false, false }; bpm = 132; leadOct = 24; leadVol = 0.07f; break;
                case 1: roots = new[] { 40, 43, 45, 43, 40, 43, 38, 47 }; minor = new[] { true, false, true, false, true, false, false, false }; bpm = 140; leadOct = 24; leadVol = 0.07f; break;
                case 2: roots = new[] { 42, 42, 38, 40, 42, 45, 44, 40 }; minor = new[] { true, true, false, false, true, false, false, false }; bpm = 146; leadOct = 19; leadVol = 0.07f; break;
                case 4: roots = new[] { 38, 38, 41, 43, 38, 36, 41, 44 }; minor = new[] { true, true, false, false, true, false, false, false }; bpm = 152; leadOct = 24; leadVol = 0.08f; break;
                default: roots = new[] { 45, 41, 43, 40, 45, 41, 43, 44 }; minor = new[] { true, false, false, true, true, false, false, false }; bpm = 104; leadOct = 24; leadVol = 0.06f; sparse = true; break;
            }
            float stepSec = 60f / bpm / 4f;
            int steps = roots.Length * 16;
            int stepLen = Mathf.RoundToInt(stepSec * Rate);
            float[] b = new float[steps * stepLen];
            var rng = new System.Random(200 + track);
            float bassPh = 0, leadPh = 0;
            int[] shape = { 0, 2, 1, 3, 2, 1, 0, 3 };

            for (int s = 0; s < steps; s++)
            {
                int bar = s / 16, st = s % 16;
                int root = roots[bar];
                int third = minor[bar] ? 3 : 4;
                int[] chord = { 0, third, 7, 12 };
                float bassF = Midi(root - 12);
                bool leadOn = sparse ? st % 4 == 0 : (st % 2 == 0 || st == 7 || st == 15);
                float leadF = Midi(root + leadOct - 12 + chord[shape[(st / 2 + bar) % shape.Length]]);
                bool kick = sparse ? st == 0 || st == 10 : st % 4 == 0;
                bool snare = !sparse && (st == 4 || st == 12);
                bool hat = st % 2 == 1;
                bool bassOn = sparse ? st % 4 != 3 : st % 2 == 0 || st == 3 || st == 11;

                for (int i = 0; i < stepLen; i++)
                {
                    int idx = s * stepLen + i;
                    float lt = i / (float)Rate;
                    float u = i / (float)stepLen;
                    float v = 0f;
                    if (bassOn)
                    {
                        bassPh += bassF / Rate;
                        v += Pulse(bassPh, 0.3f) * 0.12f * (1f - u * 0.7f);
                    }
                    if (leadOn)
                    {
                        leadPh += leadF / Rate;
                        v += Pulse(leadPh, 0.125f) * leadVol * Mathf.Exp(-u * 2.5f);
                    }
                    if (kick)
                    {
                        float kf = Mathf.Lerp(140f, 42f, Mathf.Clamp01(lt / 0.07f));
                        v += Mathf.Sin(lt * kf * TwoPi) * 0.42f * Mathf.Exp(-lt * 20f);
                    }
                    if (snare) v += ((float)rng.NextDouble() * 2f - 1f) * 0.16f * Mathf.Exp(-lt * 24f);
                    if (hat) v += ((float)rng.NextDouble() * 2f - 1f) * 0.04f * Mathf.Exp(-lt * 80f);
                    b[idx] = Mathf.Clamp(v, -1f, 1f);
                }
            }
            return Clip("song" + track, b);
        }
    }
}
