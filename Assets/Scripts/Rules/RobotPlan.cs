using System;
using System.Collections.Generic;

namespace ScrapFighter
{
    /// <summary>One slot of a reassembled robot: which fighter its part comes off. An empty From leaves the slot bare.</summary>
    [Serializable]
    public sealed class SlotChoice
    {
        public string slot;
        public string from;
    }

    /// <summary>
    /// A robot put together in Robot Studio (RSB-T23), as saved to disk. It fights like its base fighter; slots that aren't
    /// listed keep the base's own part. Plain public fields, so Unity's JsonUtility and .NET read the same file. Everything
    /// after the parts is optional (RSB-T46): a file without it fights just as its base does. Designs cleans and applies it.
    /// </summary>
    [Serializable]
    public sealed class RobotPlan
    {
        public string schema = "scrapfighter.robot/1";
        public string name;
        public string @base;
        public List<SlotChoice> parts = new List<SlotChoice>();
        /// <summary>The fighters its moves, its special and its quirk come from; empty means the base.</summary>
        public string moves = "", special = "", quirk = "";
        /// <summary>Its temper, each from -2 to 2 with 0 as the base has it; specials is how often it throws its own.</summary>
        public int toughness, speed, aggression, specials;
    }
}
