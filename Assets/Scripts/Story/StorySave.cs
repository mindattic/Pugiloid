using System;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>Where a story has got to. Each is somewhere it can be left and picked up again.</summary>
    public enum Step { Opening, Before, Reading, After, Lost, Appeal, Season, Ending, Done, Spar }     // saved by number: Spar comes first, but goes last

    [Serializable]
    public sealed class StoryState
    {
        public int schema = 1;
        /// <summary>Which settlement is next or being fought, 0..9; 10 when they're all settled.</summary>
        public int at;
        public int step;
        /// <summary>What was done with the file: "", StoryScript.Opened or StoryScript.Kept.</summary>
        public string file = "";
        /// <summary>How often this matter has been lost, and how often any has.</summary>
        public int losses, appeals;

        public Step Step { get => (Step)step; set => step = (int)value; }
    }

    /// <summary>
    /// The story's own save (RSB-T49), apart from the circuit's record. A save that can't be read starts the story again
    /// rather than stopping the game, and one that makes no sense is put right as far as it can be.
    /// </summary>
    public static class StorySave
    {
        const string Key = "scrapfighter.story";

        /// <summary>Nothing is written this session: the bot is playing, or it's for pictures.</summary>
        public static bool ReadOnly;

        public static StoryState Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (json == "") return null;
            try
            {
                StoryState s = JsonUtility.FromJson<StoryState>(json);
                return s == null ? null : Tidy(s);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ScrapFighter] the story's save can't be read, so it starts again: " + e.Message);
                return null;
            }
        }

        public static StoryState Tidy(StoryState s)
        {
            int all = StoryScript.Season.Length;
            s.at = Mathf.Clamp(s.at, 0, all);
            if (!Enum.IsDefined(typeof(Step), s.step)) s.Step = s.at == 0 ? Step.Opening : Step.Season;
            if (s.file != StoryScript.Opened && s.file != StoryScript.Kept) s.file = "";
            if (s.at > 0 && s.Step == Step.Spar) s.Step = Step.Season;
            s.losses = Mathf.Max(0, s.losses);
            s.appeals = Mathf.Max(0, s.appeals);
            // Past the ninth, the file has been dealt with one way or the other.
            if (s.at >= 9 && s.file == "") s.file = StoryScript.Kept;
            if (s.at >= all && s.Step != Step.Ending && s.Step != Step.Done) s.Step = Step.Ending;
            if (s.at < all && (s.Step == Step.Ending || s.Step == Step.Done)) s.Step = Step.Season;
            return s;
        }

        public static void Write(StoryState s)
        {
            if (ReadOnly || s == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }
    }
}
