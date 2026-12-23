using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// Which fighters have been beaten and how fast (RSB-T38), saved by name so the ladder can grow or change order without
    /// anyone losing a win. Saves from the six-fighter ladder, which only knew how far up it you were, are read once.
    /// </summary>
    public static class Career
    {
        const string BeatenKey = "scrapfighter.beaten", OldReachedKey = "scrapfighter.reached", OldBestKey = "scrapfighter.best.";
        static readonly string[] OldOrder = { "RIVET", "FURNACE", "STILETTO", "CYCLONE", "BULWARK", "SOVEREIGN" };
        static HashSet<string> beaten;

        static HashSet<string> Names
        {
            get
            {
                if (beaten == null) Load();
                return beaten;
            }
        }

        static void Load()
        {
            beaten = new HashSet<string>(PlayerPrefs.GetString(BeatenKey, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            if (PlayerPrefs.HasKey(BeatenKey)) return;
            int reached = Mathf.Min(PlayerPrefs.GetInt(OldReachedKey, 0), OldOrder.Length);
            for (int i = 0; i < reached; i++) beaten.Add(OldOrder[i]);
            for (int i = 0; i < OldOrder.Length; i++)
            {
                float t = PlayerPrefs.GetFloat(OldBestKey + i, 0f);
                if (t <= 0f) continue;
                PlayerPrefs.SetFloat(OldBestKey + OldOrder[i], t);
                beaten.Add(OldOrder[i]);
            }
            Save();
        }

        static void Save()
        {
            PlayerPrefs.SetString(BeatenKey, string.Join(",", beaten));
            PlayerPrefs.Save();
        }

        public static bool Beat(int i) => i >= 0 && i < Roster.All.Length && Names.Contains(Roster.All[i].Name);

        public static bool Any => Names.Count > 0;

        /// <summary>By a fighter's place on the six-fighter ladder.</summary>
        public static bool BeatOnOldLadder(int i) => i >= 0 && i < OldOrder.Length && Names.Contains(OldOrder[i]);

        /// <summary>The first fighter from here up who hasn't been beaten; past the end of the ladder when they all have.</summary>
        public static int NextFrom(int i)
        {
            while (i < Roster.All.Length && Beat(i)) i++;
            return i;
        }

        public static string BestKey(int i) => OldBestKey + Roster.All[i].Name;

        /// <param name="save">False for the bot's bouts: they count until the game closes, and nothing is written.</param>
        public static void Won(int i, float seconds, bool save)
        {
            Names.Add(Roster.All[i].Name);
            if (!save) return;
            float best = PlayerPrefs.GetFloat(BestKey(i), 0f);
            if (best <= 0f || seconds < best) PlayerPrefs.SetFloat(BestKey(i), seconds);
            Save();
        }
    }
}
