using UnityEngine;

namespace ScrapFighter
{
    /// <summary>
    /// How much the game says about a gap (RSB-T68). The first three fighters come with the key to press, the next four with the
    /// marks alone, and the last three with nothing but the way the robot stands. A punch into a gap that wasn't spelled out hits
    /// harder. The pause menu can keep everything on, which gives up the extra.
    /// </summary>
    public static class Prompts
    {
        const string Key = "scrapfighter.prompts";
        const int MarksFrom = 3, PoseFrom = 7;
        static bool? always;

        public static bool Always => always ??= PlayerPrefs.GetInt(Key, 0) == 1;
        public static string Item => "GAP MARKERS  " + (Always ? "ALWAYS" : "FADE");

        public static void Toggle()
        {
            always = !Always;
            PlayerPrefs.SetInt(Key, Always ? 1 : 0);
        }

        /// <summary>By the ladder place of whoever's moves it uses, or what the robot asks for itself.</summary>
        public static PromptLevel For(RobotDef d)
        {
            if (Always || d == null) return PromptLevel.Keys;
            if (d.Prompt != null) return d.Prompt.Value;
            int at = Roster.IndexOf(d.Style);
            return at >= PoseFrom ? PromptLevel.Pose : at >= MarksFrom ? PromptLevel.Marks : PromptLevel.Keys;
        }

        /// <summary>What finding the gap yourself adds to the punch, and to the Rush meter.</summary>
        public static float Worth(PromptLevel l) => l == PromptLevel.Pose ? 1.25f : l == PromptLevel.Marks ? 1.12f : 1f;
    }
}
