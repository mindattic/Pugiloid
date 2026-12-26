using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The announcers (RSB-T93): twelve of them, one from each ship, who work in pairs. A bout has one booth, which watches the referee
    /// and the punches and talks about what just happened, one speaking and the other answering. What they say is in
    /// tools/ringside/lines.txt, and tools/ringside/speak.py gives each of them their voice.
    /// </summary>
    public sealed class Ringside : MonoBehaviour
    {
        [Serializable] public sealed class Speaker { public string name, voice; public int arc; }
        [Serializable] public sealed class Line { public int who; public string text, clip; }
        [Serializable] public sealed class Call { public string @event; public Line[] lines; }
        [Serializable] public sealed class Booth { public Speaker[] speakers; public Call[] calls; }
        [Serializable] sealed class File { public Booth[] booths; }

        public static Ringside I { get; private set; }
        const string OffKey = "sb.announcersOff";

        public static bool Off
        {
            get => PlayerPrefs.GetInt(OffKey, 0) == 1;
            set { PlayerPrefs.SetInt(OffKey, value ? 1 : 0); if (value && I != null) I.Hush(); }
        }

        /// <summary>What's being said, for the caption; null when nobody is.</summary>
        public Line Saying { get; private set; }
        public Speaker Voice => Saying == null ? null : booth.speakers[Saying.who];

        Booth[] booths = new Booth[0];
        Booth booth;
        AudioSource source, sample;
        const float Loud = 0.95f;
        public float Volume => source.volume;
        readonly Queue<Line> next = new Queue<Line>();
        readonly Dictionary<string, List<int>> decks = new Dictionary<string, List<int>>();
        int rank;               // how much what's being said matters: only something bigger cuts in
        float until, quiet, chatAt;
        PlayerRig heard;
        Match.Ph last;
        int blocks, evades, taken, round;
        float hp;
        bool on, waiting;

        void Awake()
        {
            I = this;
            TextAsset t = Resources.Load<TextAsset>("Ringside/booths");
            if (t == null) Debug.LogError("[ScrapJockey] the announcers' lines are missing");
            else booths = JsonUtility.FromJson<File>(t.text).booths;
            source = gameObject.AddComponent<AudioSource>();
            sample = gameObject.AddComponent<AudioSource>();
            source.volume = sample.volume = Loud * Mixer.Gain(Mixer.Of.Voice);
        }

        /// <summary>A bout is starting: a booth that knows this fighter, or whoever is on tonight.</summary>
        public void Open(string fighter)
        {
            Hush();
            on = booths.Length > 0 && !Trials.On;
            if (!on) return;
            if (heard == null) { heard = PlayerRig.I; heard.Punched += Punch; }
            booth = Array.Find(booths, b => Array.Exists(b.calls, c => c.@event == fighter)) ?? booths[UnityEngine.Random.Range(0, booths.Length)];
            decks.Clear();
            last = Match.Ph.None;
            blocks = evades = taken = 0;
            round = 0;
            if (!Say(fighter, 5)) Say("open", 5);
        }

        public void Hush()
        {
            next.Clear();
            Saying = null;
            rank = 0;
            if (source != null) source.Stop();
        }

        /// <summary>A line for the voices' slider to be heard by (RSB-T97), apart from anything the booth is in the middle of.</summary>
        public void Sample()
        {
            if (sample.isPlaying || booths.Length == 0) return;
            sample.clip = Resources.Load<AudioClip>("Ringside/" + booths[0].calls[0].lines[0].clip);
            if (sample.clip != null) sample.Play();
        }

        void OnDestroy() { if (heard != null) heard.Punched -= Punch; }

        /// <summary>One of the booth's exchanges for this, not one it has used until they've all been used.</summary>
        bool Say(string what, int weight)
        {
            if (!on || Off) return false;
            bool busy = Saying != null || next.Count > 0;
            if (busy && weight <= rank || !busy && weight < 3 && Time.time < quiet) return false;
            if (!decks.TryGetValue(what, out List<int> deck) || deck.Count == 0)
            {
                deck = new List<int>();
                for (int i = 0; i < booth.calls.Length; i++) if (booth.calls[i].@event == what) deck.Add(i);
                for (int i = deck.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (deck[i], deck[j]) = (deck[j], deck[i]); }
                decks[what] = deck;
            }
            if (deck.Count == 0) return false;
            Call c = booth.calls[deck[deck.Count - 1]];
            deck.RemoveAt(deck.Count - 1);
            next.Clear();
            foreach (Line l in c.lines) next.Enqueue(l);
            rank = weight;
            Speak();
            return true;
        }

        void Speak()
        {
            if (next.Count == 0)
            {
                Saying = null;
                rank = 0;
                quiet = Time.time + UnityEngine.Random.Range(1.2f, 2.6f);
                chatAt = Time.time + UnityEngine.Random.Range(5f, 8f);
                return;
            }
            Saying = next.Dequeue();
            AudioClip clip = Resources.Load<AudioClip>("Ringside/" + Saying.clip);
            source.Stop();
            source.clip = clip;
            // One either side of the ring.
            source.panStereo = Saying.who == 0 ? -0.18f : 0.18f;
            if (clip != null) source.Play();
            until = Time.unscaledTime + (clip != null ? clip.length : 1f + Saying.text.Length * 0.055f) + 0.08f;
        }

        void Punch(PunchReport r)
        {
            if (r.Result == PunchResult.Counter) Say("counter", 3);
            else if (r.Result == PunchResult.Opening) Say("big", 2);
            else if (r.Landed && heard.Combo >= 6) Say("combo", 2);
            else if (r.Landed && UnityEngine.Random.value < 0.12f) Say("big", 1);
        }

        void Update()
        {
            source.volume = sample.volume = Loud * Mixer.Gain(Mixer.Of.Voice);
            Match m = Match.I;
            if (!on || m == null) return;
            // Paused, they wait; anywhere but a bout, they've gone.
            bool paused = Juice.I != null && Juice.I.Paused;
            if (paused != waiting) { waiting = paused; if (paused) source.Pause(); else source.UnPause(); }
            if (paused) { until += Time.unscaledDeltaTime; return; }
            Game.Mode at = Game.I.State;
            if (m.Phase == Match.Ph.None || at != Game.Mode.Bout && !m.Driven) { Hush(); on = false; return; }
            if (Saying != null && Time.unscaledTime >= until) Speak();
            PlayerRig p = PlayerRig.I;
            if (m.Phase != last)
            {
                Match.Ph was = last;
                last = m.Phase;
                switch (m.Phase)
                {
                    case Match.Ph.Fight:
                        if (was == Match.Ph.OppDown) Say("theyup", 4);
                        else if (was == Match.Ph.PlayerDown) Say("weup", 4);
                        else if (m.Round != round) { round = m.Round; Say("bell", 3); }
                        break;
                    case Match.Ph.OppDown: Say("theydown", 5); break;
                    case Match.Ph.PlayerDown: Say("wedown", 5); break;
                    case Match.Ph.RoundEnd: if (Game.I.StoryBout) Hush(); else Say("rest", 5); break;     // the corner talks in a story bout
                    case Match.Ph.Result: Say(m.Won ? "win" : "lose", 6); break;
                }
            }
            if (m.Phase == Match.Ph.Fight)
            {
                if (p.TakenHits > taken) Say("taken", hp - p.Hp > 12f ? 3 : 2);
                else if (p.Evades > evades) Say("slip", 1);
                else if (p.Blocks > blocks) Say("guard", 1);
                else if (Saying == null && Time.time > chatAt) Say("chat", 1);
            }
            taken = p.TakenHits;
            evades = p.Evades;
            blocks = p.Blocks;
            hp = p.Hp;
        }

        /// <summary>What's being said, and by whom, along the bottom of the ring.</summary>
        public void Draw()
        {
            if (Saying == null) return;
            const float wide = 540f, y = 106f;
            float x = (Ui.Width - wide) * 0.5f;
            string t = Saying.text;
            int cut = t.Length > 56 ? t.LastIndexOf(' ', Mathf.Min(t.Length - 1, t.Length / 2 + 4)) : -1;
            Ui.Fill(new Rect(x, y, wide, cut > 0 ? 58f : 40f), new Color(0f, 0f, 0f, 0.62f));
            Ui.Text(new Rect(x, y + 1f, wide, 16f), Voice.name.ToUpperInvariant() + ", " + Flotilla.ArcName(Voice.arc), 12, Pal.Mid);
            Ui.Text(new Rect(x, y + 16f, wide, 22f), cut > 0 ? t.Substring(0, cut) : t, 16, Pal.Bright);
            if (cut > 0) Ui.Text(new Rect(x, y + 35f, wide, 22f), t.Substring(cut + 1), 16, Pal.Bright);
        }
    }
}
