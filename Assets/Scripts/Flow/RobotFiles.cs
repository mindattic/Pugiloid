using UnityEngine;

namespace ScrapFighter
{
    /// <summary>The game's own hold on the folder of designed opponents, which Robot Studio shares. RobotStore has the rules.</summary>
    public static class RobotFiles
    {
        public static readonly RobotStore Store = new RobotStore(RobotStore.DefaultFolder, line => Debug.LogError("[ScrapFighter] " + line));

        public static System.Collections.Generic.List<RobotFile> All => Store.All;
        /// <summary>Nothing is written or deleted this session; changes last until the game closes.</summary>
        public static bool ReadOnly { get => Store.ReadOnly; set => Store.ReadOnly = value; }
        public static void Refresh() => Store.Refresh();
        public static RobotPlan Load(string path, out string problem) => Store.Load(path, out problem);

        /// <summary>Something to look at in a session that saves nothing and has no robots on disk (-workshop opponents).</summary>
        public static void Samples(int n)
        {
            Refresh();
            if (!ReadOnly || All.Count > 0) return;
            for (int i = 0; i < n; i++)
            {
                RobotPlan p = Designs.Random(k => Random.Range(0, k));
                p.name = Store.FreeName(p.name);
                Store.Save(p);
            }
        }
    }
}
