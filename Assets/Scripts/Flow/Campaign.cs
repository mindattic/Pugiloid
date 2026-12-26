using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// -campaign [DIR] (RSB-T89): the story from its first page to its last, boxed by the bot, starting with no save and leaving none. Between
    /// bouts it keeps its Scrapper as a careful jockey would: repairs, then tuning, then whatever is worth taking on the slate. The log
    /// says how every bout went and what it came to. With DIR it's played at its own pace and pictured every few seconds; -quick
    /// skips the scenes and boxes as fast as the machine goes, for the numbers. -skill 0..1 is how well it reads a punch.
    /// </summary>
    public sealed class Campaign : MonoBehaviour
    {
        public static bool On { get; private set; }
        public static bool Quick { get; private set; }
        static bool Silent;
        static string dir = "";
        static float skill = 0.85f, every = 6f;
        static int bouts, lost, earned, betted;
        static float boxed;

        /// <summary>Read before anything asks (StoryMode wakes first).</summary>
        public static void Read()
        {
            string[] args = Environment.GetCommandLineArgs();
            On = Quick = false;
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length ? args[i + 1] : "";
                if (args[i] == "-campaign") { On = true; dir = next.StartsWith("-") ? "" : next; }
                if (args[i] == "-quick") Quick = true;
                if (args[i] == "-silent") Silent = true;
                if (args[i] == "-skill") float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out skill);
                if (args[i] == "-every") float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out every);
            }
        }

        void Start()
        {
            if (!On) return;
            Application.runInBackground = true;
            if (dir != "") StartCoroutine(Pictures());
        }

        /// <summary>A quick run boxes by the clock's own sixtieths; the scenes need the real one.</summary>
        void Update()
        {
            if (!On) return;
            if (Silent) AudioListener.volume = 0f;
            if (!Quick) return;
            bool ring = Game.I.State == Game.Mode.Bout || Game.I.State == Game.Mode.Gym;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            AudioListener.volume = 0f;
            Time.captureFramerate = ring ? 60 : 0;
        }

        IEnumerator Pictures()
        {
            Directory.CreateDirectory(dir);
            for (int n = 0; ; n++)
            {
                yield return new WaitForSecondsRealtime(every);
                yield return new WaitForEndOfFrame();
                Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
                string name = n.ToString("0000") + "-" + Game.I.State.ToString().ToLowerInvariant() + "-" + (StoryMode.I.Settled + 1);
                File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), t.EncodeToJPG(80));
                Destroy(t);
            }
        }

        public static void SetBot(Bot b) { b.Skill = skill; b.Greed = 0.35f; }

        /// <summary>Before a bout: what a careful jockey does with the scrap and the slate.</summary>
        public static void Prepare()
        {
            int had = Garage.Scrap, mended = Garage.Repair(null);
            string tuned = "";
            // Whatever is lowest first, and power before the rest.
            for (; ; )
            {
                int pick = -1;
                foreach (int s in new[] { Tuning.Power, Tuning.Toughness, Tuning.Stamina, Tuning.Speed, Tuning.Agility, Tuning.Recovery })
                    if (Garage.TuneCost(s) > 0 && Garage.TuneCost(s) <= Garage.Scrap && (pick < 0 || Garage.LevelOf(s) < Garage.LevelOf(pick))) pick = s;
                if (pick < 0) break;
                Garage.Tune(pick);
                tuned += " " + Tuning.NameOf(pick) + " " + Garage.LevelOf(pick);
            }
            Slate.I.Take(0, true);
            Slate.I.Take(1, true);
            Debug.Log("[ScrapJockey] campaign workshop: had " + had + " scrap, repairs " + mended + ", tuned" + (tuned == "" ? " nothing" : tuned) + ", left " + Garage.Scrap);
        }

        public static void Settled(int purse, int bets, int dents)
        {
            Match m = Match.I;
            PlayerRig p = PlayerRig.I;
            bouts++;
            if (!m.Won) lost++;
            earned += purse;
            betted += bets;
            boxed += m.FightSeconds;
            Debug.Log("[ScrapJockey] campaign bout " + (StoryMode.I.Settled + 1) + " " + m.Def.Name + (m.Won ? " WON " : " LOST ") + m.ResultTitle + " round " + m.Round + ", " + N(m.FightSeconds) + "s, downs " +
                      m.OppKnockdowns + "-" + m.PlayerKnockdowns + ", hp " + N(p.Hp) + ", landed " + p.Landed + "/" + p.Thrown + ", hit " + p.TakenHits + ", blocks " + p.Blocks + ", evades " + p.Evades + ", combo " + p.BestCombo +
                      ", purse " + purse + ", bets " + bets + ", dents " + dents + ", scrap " + Garage.Scrap);
        }

        public static void Done()
        {
            Debug.Log("[ScrapJockey] campaign done: " + bouts + " bouts, " + lost + " lost, " + N(boxed) + "s of boxing, purses " + earned + ", bets " + betted + ", parts won " + Garage.Owned + ", in " + N(Time.realtimeSinceStartup) + "s");
            Application.Quit();
        }

        static string N(float v) => v.ToString("0", CultureInfo.InvariantCulture);
    }
}
