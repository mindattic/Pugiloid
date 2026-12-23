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
        return new(Value("--robots") ?? RobotLibrary.DefaultFolder, Value("--game"), Environment.GetEnvironmentVariable("MINDATTIC_TOUR") == "1");
    }
}

/// <summary>Robot Studio behind the window (RSB-T25): the robot on the bench, the saved ones, and the game to fight it in.</summary>
public sealed class StudioHost(StudioOptions options, IElectronState state, ILogger<StudioHost> log) : IDisposable
{
    const string TourNotice = "A tour doesn't save, delete or start anything.";

    readonly Lock gate = new();
    readonly RobotLibrary library = new(options.Folder);
    readonly Bench bench = new(Robot.Of(Roster.All[0].Name, ""));
    FileSystemWatcher? watcher;

    public void Start()
    {
        state.Set(ScrapFighterStudioStatePaths.StudioCatalog, new StudioCatalogState(
            [.. Roster.All.Select(d => new FighterInfo(d.Name, d.Tagline))],
            Catalog.Groups,
            [.. Catalog.Slots.Select(s => new SlotInfo(s.Id, s.Label, s.Group, s.Twin, s.From))]));
        lock (gate)
        {
            StartFrom(Roster.All[0].Name);
            PublishRobot();
            PublishLibrary();
        }
        RefreshGame();
        Watch();
    }

    public void Dispose() => watcher?.Dispose();

    // ---- the robot on the bench ----

    public Said New(string fighter)
    {
        if (Workshop.Fighter(fighter) is not { } def) return No($"There is no fighter called {fighter}.");
        lock (gate)
        {
            StartFrom(def.Name);
            PublishRobot();
        }
        return Yes($"Started from {def.Name}.");
    }

    void StartFrom(string fighter) => bench.Open(Robot.Of(fighter, library.FreeName(fighter, Enumerable.Range(2, 999).Select(n => $" MK{n}"))), null);

    public Said Rename(string name)
    {
        name = RobotLibrary.Tidy(name);
        if (RobotLibrary.NameProblem(name) is { } problem) return No(problem);
        return Edit("the rename", r => r with { Name = name }, $"Renamed to {name}.");
    }

    public Said SetPart(string slot, string from, bool both)
    {
        if (Catalog.Slot(slot) is not { } def) return No("There is no such slot.");
        if (from.Length > 0 && !def.From.Contains(from)) return No($"{from} has no {def.Label.ToLowerInvariant()}.");
        string what = from.Length == 0 ? $"removing the {Named(def, both)}" : $"{from}'s {Named(def, both)}";
        return Edit(what, r => r.With(Both(def, both), _ => from), from.Length == 0 ? $"Took off the {Named(def, both)}." : $"Fitted {what}.");
    }

    public Said ResetPart(string slot, bool both)
    {
        if (Catalog.Slot(slot) is not { } def) return No("There is no such slot.");
        return Edit($"the original {Named(def, both)}", r => r.With(Both(def, both), s => Catalog.Original(r.Base, s)), $"Put back the original {Named(def, both)}.");
    }

    public Said Reassemble() => Edit("the reassembly", r => r.With(AllSlots, s => Catalog.Original(r.Base, s)), "Every original part is back.");

    public Said Strip() => Edit("stripping it", r => r.With(AllSlots, _ => ""), "Took every part off.");

    public Said Randomise() => Edit("the random mix", r =>
    {
        var picks = new Dictionary<string, string>();
        foreach (SlotDef s in Catalog.Slots)
        {
            if (s.Twin is { } twin && picks.TryGetValue(twin, out string? same)) picks[s.Id] = same;
            else
            {
                string donor = Roster.All[Random.Shared.Next(Roster.All.Length)].Name;
                picks[s.Id] = Catalog.Original(donor, s.Id);
            }
        }
        return r.With(AllSlots, s => picks[s]);
    }, "Mixed a new robot.");

    public Said Undo() => Step(b => b.Undo(), "Undid", "Nothing to undo.");
    public Said Redo() => Step(b => b.Redo(), "Redid", "Nothing to redo.");

    Said Step(Func<Bench, string?> step, string did, string nothing)
    {
        lock (gate)
        {
            if (step(bench) is not { } label) return No(nothing);
            PublishRobot();
            return Yes($"{did} {label}.");
        }
    }

    Said Edit(string label, Func<Robot, Robot> change, string done)
    {
        lock (gate)
        {
            if (!bench.Do(label, change(bench.Robot))) return Yes("");
            PublishRobot();
            return Yes(done);
        }
    }

    static readonly string[] AllSlots = [.. Catalog.Slots.Select(s => s.Id)];

    static string[] Both(SlotDef slot, bool both) => both && slot.Twin is { } twin ? [slot.Id, twin] : [slot.Id];

    // "left bicep", or "biceps" for the pair.
    static string Named(SlotDef slot, bool both)
    {
        string label = slot.Label.ToLowerInvariant();
        if (!both || slot.Twin is null) return label;
        string part = label[(label.IndexOf(' ') + 1)..];
        return part == "foot" ? "feet" : part + "s";
    }

    // ---- saved robots ----

    public Said Open(string file)
    {
        lock (gate)
        {
            if (library.Find(file) is not { } saved) return Gone();
            if (saved.Robot is null) return No(saved.Problem!);
            bench.Open(saved.Robot, saved.File);
            PublishRobot();
            return Yes($"Opened {saved.Name}.");
        }
    }

    public StudioRobotSaveResult Save(bool overwrite)
    {
        if (options.ReadOnly) return new(StudioRobotSaveResultOutcome.Failed, TourNotice);
        lock (gate)
        {
            Robot robot = bench.Robot;
            if (RobotLibrary.NameProblem(robot.Name) is { } problem) return new(StudioRobotSaveResultOutcome.Failed, problem);
            bool own = string.Equals(bench.File, robot.Name, StringComparison.OrdinalIgnoreCase);
            if (!own && !overwrite && library.Exists(robot.Name))
                return new(StudioRobotSaveResultOutcome.Exists, $"There is already a robot called {robot.Name}.");
            string? old = own ? null : bench.File;
            if (!Try(() => library.Save(robot), out string why)) return new(StudioRobotSaveResultOutcome.Failed, $"{robot.Name} couldn't be saved: {why}");
            bench.Saved(robot.Name);
            // It was renamed: the file under its old name goes, now that the new one is safely written.
            if (old is not null && library.Find(old) is { } before) Try(() => library.Delete(before), out _);
            PublishRobot();
            PublishLibrary();
            return new(StudioRobotSaveResultOutcome.Saved, $"Saved {robot.Name}.");
        }
    }

    public Said Duplicate(string file)
    {
        if (options.ReadOnly) return No(TourNotice);
        lock (gate)
        {
            if (library.Find(file) is not { } saved) return Gone();
            if (saved.Robot is null) return No(saved.Problem!);
            string name = library.FreeName(RobotLibrary.Tidy(saved.Name), [" COPY", .. Enumerable.Range(2, 999).Select(n => $" COPY {n}")]);
            if (!Try(() => library.Save(saved.Robot with { Name = name }), out string why)) return No($"{saved.Name} couldn't be copied: {why}");
            PublishLibrary();
            return Yes($"Copied {saved.Name} to {name}.");
        }
    }

    public Said Delete(string file)
    {
        if (options.ReadOnly) return No(TourNotice);
        lock (gate)
        {
            if (library.Find(file) is not { } saved) return Gone();
            if (!Try(() => library.Delete(saved), out string why)) return No($"{saved.Name} couldn't be deleted: {why}");
            if (string.Equals(bench.File, saved.File, StringComparison.OrdinalIgnoreCase)) bench.Orphaned();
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
            path = Path.GetFullPath(library.PathOf(bench.File));
            if (!File.Exists(path)) return Gone();
        }
        return Try(() => GameExe.Start(game.Exe!, path), out string why) ? Yes($"{bench.File} is on its way to the ring.") : No($"The game wouldn't start: {why}");
    }

    /// <summary>The parts of a fighter or a saved robot, to draw its picture.</summary>
    public PlacedPart[] Preview(string? fighter, string? file)
    {
        if (fighter is not null) return Workshop.Fighter(fighter) is { } def ? Wire.Parts(Robot.Of(def.Name, "")) : [];
        return file is not null && library.Find(file)?.Robot is { } robot ? Wire.Parts(robot) : [];
    }

    // ---- publishing ----

    void PublishRobot()
    {
        Robot r = bench.Robot;
        state.Set(ScrapFighterStudioStatePaths.StudioRobot, new StudioRobotState(
            r.Name, r.Base, bench.File, bench.Dirty,
            [.. Catalog.Slots.Select(s => new SlotState(s.Id, r.From[s.Id], Catalog.Original(r.Base, s.Id)))],
            Wire.Parts(r), bench.UndoLabel, bench.RedoLabel));
    }

    void PublishLibrary()
    {
        string? problem = null;
        List<SavedFile> files = [];
        if (!Try(() => files = library.List(), out string why)) problem = $"{library.Folder} can't be read: {why}";
        state.Set(ScrapFighterStudioStatePaths.StudioLibrary, new StudioLibraryState(library.Folder,
            [.. files.Select(f => new SavedRobot(f.File, f.Name, f.Robot?.Base ?? "", f.Robot?.Plan().parts.Count ?? 0, f.SavedUtc.ToString("O"), f.Problem))],
            problem));
    }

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
            if (!options.ReadOnly) Directory.CreateDirectory(library.Folder);
            if (!Directory.Exists(library.Folder)) return;
            watcher = new FileSystemWatcher(library.Folder, "*.json") { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite };
            FileSystemEventHandler changed = (_, _) => { lock (gate) PublishLibrary(); };
            watcher.Created += changed;
            watcher.Changed += changed;
            watcher.Deleted += changed;
            watcher.Renamed += (_, _) => { lock (gate) PublishLibrary(); };
            watcher.EnableRaisingEvents = true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            log.LogWarning(e, "The robots folder isn't watched");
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
