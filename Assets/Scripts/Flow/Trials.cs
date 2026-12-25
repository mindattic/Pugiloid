using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// -trial N with -fight NAME (RSB-T69): the bot boxes that fighter N times, off the record, as fast as the machine goes, and the log
    /// says how each bout went and what they come to. Every frame is a sixtieth of a second of the bout however long it took to
    /// work out, so running flat out doesn't change how it goes. -skill 0..1 and -greed 0..1 set the bot. Add -batchmode -nographics to run
    /// it without a window. -tune "VESPER.Hp=120;VESPER.Baits=0.3;AllInWorth=4" boxes them with other numbers: a fighter's own, or one of
    /// the trick numbers in OpponentTricks (RSB-T75). It only counts in a trial.
    /// </summary>
    public static class Trials
    {
        public static int Bouts { get; private set; }
        public static bool On => Bouts > 0;
        static float skill = 0.9f, greed = 0.35f;
        static int done, won;
        static string tune = "";
        static readonly List<float> firstDowns = new List<float>();

        public static void Read(string[] args)
        {
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-trial" && int.TryParse(args[i + 1], out int n)) Bouts = Mathf.Max(0, n);
                if (args[i] == "-skill") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out skill);
                if (args[i] == "-greed") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out greed);
                if (args[i] == "-tune") tune = args[i + 1];
            }
            if (On) Tune();
        }

        static void Tune()
        {
            foreach (string one in tune.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = one.Split('=');
                string[] path = kv[0].Trim().Split('.');
                RobotDef def = path.Length == 2 ? Array.Find(Roster.All, d => d.Name == path[0]) : null;
                var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
                            (def != null ? System.Reflection.BindingFlags.Instance : System.Reflection.BindingFlags.Static);
                System.Reflection.FieldInfo f = path.Length == 2 && def == null ? null : (def != null ? typeof(RobotDef) : typeof(Opponent)).GetField(path[path.Length - 1], flags);
                if (f == null || kv.Length != 2 || !float.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                {
                    Debug.LogError("[ScrapFighter] -tune doesn't know " + one);
                    continue;
                }
                f.SetValue(def, f.FieldType == typeof(int) ? (object)Mathf.RoundToInt(v) : f.FieldType == typeof(bool) ? v > 0f : (object)v);
                Debug.Log("[ScrapFighter] tuned " + one);
            }
        }

        public static void SetBot(Bot b)
        {
            if (!On) return;
            b.Skill = skill;
            b.Greed = greed;
            Application.targetFrameRate = -1;
            Time.captureFramerate = 60;
            AudioListener.volume = 0f;
        }

        /// <summary>A bout is over. True while there are more to box.</summary>
        public static bool Next(bool w)
        {
            Match m = Match.I;
            PlayerRig pl = PlayerRig.I;
            done++;
            if (w) won++;
            if (m.FirstDown > 0f) firstDowns.Add(m.FirstDown);
            Debug.Log("[ScrapFighter] trial " + m.Def.Name + " " + done + "/" + Bouts + (w ? " won " : " lost ") + m.ResultTitle + " at " + S(m.FightSeconds) + "s, first down " + S(m.FirstDown) +
                      "s, downs " + m.OppKnockdowns + "-" + m.PlayerKnockdowns + ", landed " + pl.Landed + "/" + pl.Thrown + ", blocks " + pl.Blocks + ", evades " + pl.Evades + ", hit " + pl.TakenHits +
                      ", tricks " + Opponent.I.Tricks);
            if (done < Bouts) return true;
            firstDowns.Sort();
            float sum = 0f;
            foreach (float f in firstDowns) sum += f;
            Debug.Log("[ScrapFighter] trials " + m.Def.Name + ": won " + won + " of " + done + ", first down in " + firstDowns.Count + ", mean " +
                      (firstDowns.Count > 0 ? S(sum / firstDowns.Count) + "s, median " + S(firstDowns[firstDowns.Count / 2]) + "s" : "none") + " (skill " + S(skill) + ", greed " + S(greed) + ")");
            Application.Quit();
            return false;
        }

        static string S(float v) => v.ToString("0.0#", CultureInfo.InvariantCulture);
    }
}
