using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The Tau Ceti Expedition as it stands in the year the story is set (RSB-T87): the twelve ships with their bridge crews, and the
    /// hundred best Scrap Jockeys. Written by tools/flotilla/generate.py from the same crossing as the Prose universe.
    /// </summary>
    [Serializable]
    public sealed class FlotillaData
    {
        public Ship[] ships = new Ship[0];
        public Jockey[] jockeys = new Jockey[0];

        [Serializable] public sealed class Post { public string post, name; public int age, gen; }
        [Serializable] public sealed class Ship
        {
            public int arc, people, crew;
            public string name, known, quarrel;
            public Post[] bridge = new Post[0];
        }
        [Serializable] public sealed class Jockey
        {
            public int rank, arc, age, gen, won, lost;
            public string name, scrapper, keeps, line;
        }
    }

    public static class Flotilla
    {
        static FlotillaData data;

        public static FlotillaData Data
        {
            get
            {
                if (data != null) return data;
                TextAsset t = Resources.Load<TextAsset>("Flotilla/flotilla");
                if (t == null) Debug.LogError("[ScrapJockey] the flotilla's roll is missing");
                data = t == null ? new FlotillaData() : JsonUtility.FromJson<FlotillaData>(t.text);
                return data;
            }
        }

        static readonly string[] numbers = { "", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE", "TEN", "ELEVEN", "TWELVE" };
        public static string ArcName(int arc) => "ARC " + numbers[Mathf.Clamp(arc, 0, 12)];

        /// <summary>
        /// The hundred with Nine among them: Nine has the place of the best fighter beaten so far, and everyone from there down moves one along.
        /// Before the first win Nine isn't on it. Nine is the entry with no name.
        /// </summary>
        public static List<FlotillaData.Jockey> Board(int settled)
        {
            var list = new List<FlotillaData.Jockey>(Data.jockeys);
            int place = PlaceOf(settled);
            if (place > 0) list.Insert(Mathf.Min(place - 1, list.Count), new FlotillaData.Jockey { arc = 9, scrapper = Garage.Name, name = "", won = settled, keeps = "FOR HIRE", line = "You. Bettany Roake says to stand right, and that the rest is arithmetic." });
            if (list.Count > 100) list.RemoveRange(100, list.Count - 100);
            return list;
        }

        /// <summary>Nine's place on the board; 0 for not on it yet.</summary>
        public static int PlaceOf(int settled)
        {
            int best = 0;
            for (int i = 0; i < settled && i < StoryScript.Season.Length; i++)
                foreach (FlotillaData.Jockey j in Data.jockeys)
                    if (j.scrapper == StoryScript.Season[i].Fighter && (best == 0 || j.rank < best)) best = j.rank;
            return best;
        }
    }
}
