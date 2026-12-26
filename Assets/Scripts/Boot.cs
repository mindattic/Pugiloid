using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// Builds the whole game at start-up (RSB-T2): the scene is empty, so there's no hand-made scene or prefab state to
    /// drift. Input, audio, juice and effects come first so everything after them can use them in Awake.
    /// </summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Object.FindAnyObjectByType<Game>() != null) return;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var root = new GameObject("ScrapJockey");
            if (PressKeys.On) root.AddComponent<PressKeys>();
            root.AddComponent<GameInput>();
            root.AddComponent<AudioHub>();
            root.AddComponent<Juice>();
            root.AddComponent<Effects>();
            new GameObject("Arena").AddComponent<Arena>().transform.SetParent(root.transform, false);
            new GameObject("Opponent").AddComponent<Opponent>().transform.SetParent(root.transform, false);
            new GameObject("Pilot").AddComponent<PlayerRig>().transform.SetParent(root.transform, false);
            root.AddComponent<PixelView>();
            root.AddComponent<Match>();
            root.AddComponent<Gym>();
            root.AddComponent<WorkshopScreen>();
            root.AddComponent<StoryAudio>();
            root.AddComponent<StoryStage>();
            root.AddComponent<StoryMode>();
            root.AddComponent<Slate>();
            root.AddComponent<Ringside>();
            root.AddComponent<Campaign>();
            root.AddComponent<OnlineMode>();
            root.AddComponent<Game>();
            root.AddComponent<Hud>();
        }
    }
}
