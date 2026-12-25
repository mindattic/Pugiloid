#nullable enable
using MindAttic.Components.Electron.Host;
using ScrapFighter.Studio.Contract;

namespace ScrapFighter.Studio.UiHost;

/// <summary>What the UiHost was started with. A tour builds and swaps but never writes, deletes or starts the game.</summary>
public sealed record StudioOptions(string Folder, string? Game, bool ReadOnly)
{
    public static StudioOptions Parse(string[] args)
    {
        string? Value(string name) => Array.IndexOf(args, name) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : null;
        return new(Value("--robots") ?? RobotStore.DefaultFolder, Value("--game"), Environment.GetEnvironmentVariable("MINDATTIC_TOUR") == "1");
    }
}

/// <summary>Robot Studio behind the window (RSB-T25): the robot on the bench, the saved ones, and the game to fight it in.</summary>
/// <remarks>What a change does, what a name may be and how a file is kept are the game's own (Assets/Scripts/Editing), shared with its workshop.</remarks>
public sealed class StudioHost : IDisposable
{
    const string TourNotice = "A tour doesn't save, delete or start anything.";

    readonly StudioOptions options;
    readonly IElectronState state;
    readonly ILogger<StudioHost> log;
    readonly Lock gate = new();
    readonly RobotStore store;
    readonly EditSession bench;
    FileSystemWatcher? watcher;

    public StudioHost(StudioOptions options, IElectronState state, ILogger<StudioHost> log)
    {
        (this.options, this.state, this.log) = (options, state, log);
        store = new(options.Folder, line => log.LogError("{Problem}", line));
        bench = new(store);
    }

    public void Start()
    {
        state.Set(ScrapFighterStudioStatePaths.StudioCatalog, Catalog.State);
        lock (gate)
        {
            store.Refresh();
            bench.Open(bench.StartOf(Roster.All[0].Name), null);
            PublishRobot();
            PublishLibrary();
        }
        RefreshGame();
        Watch();
    }

    public void Dispose() => watcher?.Dispose();

    // ---- the robot on the bench ----

    /// <summary>Starts from a fighter, or from a random robot when the name is empty.</summary>
    public Said New(string fighter)
    {
        RobotDef? def = fighter.Length == 0 ? null : Workshop.Fighter(fighter);
        if (def is null && fighter.Length > 0) return No($"There is no fighter called {fighter}.");
        lock (gate)
        {
            bench.Open(def is null ? bench.StartOf(Random.Shared.Next) : bench.StartOf(def.Name), null);
            PublishRobot();
            return Yes($"Started {bench.Plan.name}.");
        }
    }

    public Said Rename(string name)
    {
        lock (gate)
        {
            if (bench.Rename(name) is { } problem) return No(problem + ".");
            PublishRobot();
            return Yes($"Renamed to {bench.Plan.name}.");
        }
    }

    public Said SetPart(string slot, string from, bool both) => Edit(b => b.SetPart(slot, both, from));
    public Said ResetPart(string slot, bool both) => Edit(b => b.ResetPart(slot, both));
    public Said SetTrait(string trait, string choice) => Enum.TryParse(trait, out Trait t) ? Edit(b => b.SetTrait(t, choice)) : No("There is no such choice.");
    public Said ResetTraits() => Edit(b => b.ResetTraits());
    public Said Reassemble() => Edit(b => b.ResetParts());
    public Said Strip() => Edit(b => b.Strip());
    public Said Randomise() => Edit(b => b.Mix(true, Random.Shared.Next));
    public Said Undo() => Edit(b => b.Undo() is not null);
    public Said Redo() => Edit(b => b.Redo() is not null);

    Said Edit(Func<EditSession, bool> change)
    {
        lock (gate)
        {
            if (change(bench)) PublishRobot();
            return Yes("");
        }
    }

    /// <summary>What the robot would come to with one thing changed, for the numbers beside a part that's pointed at. Null when it can't be.</summary>
    public ReadoutInfo? Try(string field, string choice, bool both)
    {
        RobotPlan plan;
        lock (gate) plan = bench.Plan;
        if (Slots.All.Contains(field)) plan = Slots.With(plan, field, both, choice);
        else if (Enum.TryParse(field, out Trait t) && Traits.ChoicesFor(t).Contains(choice)) plan = Traits.With(plan, t, choice);
        else return null;
        return Readout.Of(plan) is { } readout ? Catalog.Info(readout) : null;
    }

    // ---- saved robots ----

    public Said Open(string file)
    {
        lock (gate)
        {
            if (store.FindFile(file) is not { } saved) return Gone();
            if (saved.Plan is null) return No(saved.Problem + ".");
            bench.Open(saved.Plan, saved.Name);
            PublishRobot();
            return Yes($"Opened {saved.Name}.");
        }
    }

    public StudioRobotSaveResult Save(bool overwrite)
    {
        if (options.ReadOnly) return new(StudioRobotSaveResultOutcome.Failed, TourNotice);
        lock (gate)
        {
            EditSession.Outcome outcome = bench.Save(overwrite, out string problem);
            PublishRobot();
            PublishLibrary();
            return outcome switch
            {
                EditSession.Outcome.Saved => new(StudioRobotSaveResultOutcome.Saved, $"Saved {bench.Plan.name}." + (problem is null ? "" : $" {problem}.")),
                EditSession.Outcome.Exists => new(StudioRobotSaveResultOutcome.Exists, problem + "."),
                _ => new(StudioRobotSaveResultOutcome.Failed, problem + "."),
            };
        }
    }

    public Said Duplicate(string file)
    {
        if (options.ReadOnly) return No(TourNotice);
        lock (gate)
        {
            if (store.FindFile(file) is not { } saved) return Gone();
            if (saved.Plan is null) return No(saved.Problem + ".");
            if (store.Copy(saved, out string name) is { } problem) return No(problem + ".");
            PublishLibrary();
            return Yes($"Copied {saved.Name} to {name}.");
        }
    }

    public Said Delete(string file)
    {
        if (options.ReadOnly) return No(TourNotice);
        lock (gate)
        {
            if (store.FindFile(file) is not { } saved) return Gone();
            if (store.Delete(saved) is { } problem) return No(problem + ".");
            if (bench.File == saved.Name) bench.Orphan();
            PublishRobot();
            PublishLibrary();
            return Yes($"Deleted {saved.Name}.");
        }
    }

    public Said Fight()
    {
        if (options.ReadOnly) return No(TourNotice);
        GameBuild game = RefreshGame();
        if (!game.Ready) return No(game.Message);
        string path;
        lock (gate)
        {
            if (bench.File is null || bench.Dirty) return No("Save the robot first.");
            if (store.Find(bench.File) is not { } saved || !File.Exists(saved.Path)) return Gone();
            path = Path.GetFullPath(saved.Path);
        }
        return Try(() => GameExe.Start(game.Exe!, path), out string why) ? Yes($"{bench.File} is on its way to the ring.") : No($"The game wouldn't start: {why}");
    }

    /// <summary>The parts of a fighter or a saved robot, to draw its picture.</summary>
    public PlacedPart[] Preview(string? fighter, string? file)
    {
        RobotPlan? plan;
        lock (gate) plan = fighter is not null ? new RobotPlan { @base = fighter } : file is not null ? store.FindFile(file)?.Plan : null;
        return Designs.Clean(plan) is { } clean ? Wire.Parts(clean) : [];
    }

    // ---- publishing ----

    void PublishRobot()
    {
        RobotPlan p = bench.Plan;
        state.Set(ScrapFighterStudioStatePaths.StudioRobot, new StudioRobotState(
            p.name, p.@base, bench.File, bench.Dirty,
            [.. Slots.All.Select(s => new SlotState(s, Slots.On(p, s), Slots.Own(p.@base, s)))],
            [.. Traits.All.Select(t => new TraitState(t.ToString(), Traits.On(p, t), Traits.Own(p, t)))],
            Catalog.Info(Readout.Of(p)), Wire.Parts(p), bench.UndoLabel, bench.RedoLabel));
    }

    void PublishLibrary() => state.Set(ScrapFighterStudioStatePaths.StudioLibrary, new StudioLibraryState(store.Folder,
        [.. store.All.Select(f => new SavedRobot(f.File, f.Name, f.Plan?.@base ?? "", f.Plan?.parts.Count ?? 0,
            Readout.Of(f.Plan) is { } it ? $"{Readout.Grade(it.Difficulty)}, {it.About}" : "", f.Saved.ToString("O"), f.Problem is null ? null : f.Problem + "."))],
        store.FolderProblem is null ? null : store.FolderProblem + "."));

    GameBuild RefreshGame()
    {
        GameBuild game = GameExe.Find(options.Game);
        state.Set(ScrapFighterStudioStatePaths.StudioGame, new StudioGameState(game.Exe, game.Message, game.Ready));
        return game;
    }

    // A robot dropped into the folder, or deleted there, shows without a restart.
    void Watch()
    {
        try
        {
            if (!options.ReadOnly) Directory.CreateDirectory(store.Folder);
            if (!Directory.Exists(store.Folder)) return;
            watcher = new FileSystemWatcher(store.Folder, "*.json") { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite };
            FileSystemEventHandler changed = (_, _) => Reread();
            watcher.Created += changed;
            watcher.Changed += changed;
            watcher.Deleted += changed;
            watcher.Renamed += (_, _) => Reread();
            watcher.EnableRaisingEvents = true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            log.LogWarning(e, "The robots folder isn't watched");
        }
    }

    void Reread()
    {
        lock (gate)
        {
            store.Refresh();
            PublishLibrary();
        }
    }

    bool Try(Action action, out string why)
    {
        try
        {
            action();
            why = "";
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or System.ComponentModel.Win32Exception)
        {
            log.LogError(e, "Robot Studio");
            why = e.Message;
            return false;
        }
    }

    static Said Yes(string message) => new(true, message);
    static Said No(string message) => new(false, message);
    static Said Gone() => No("That robot's file is gone.");
}
