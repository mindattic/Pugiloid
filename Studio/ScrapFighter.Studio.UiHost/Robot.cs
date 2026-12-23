#nullable enable
namespace ScrapFighter.Studio.UiHost;

/// <summary>How a robot designed in the game's workshop fights (RSB-T46). The Studio only builds bodies, so it carries this through as it found it.</summary>
public sealed record Fighting(string Moves, string Special, string Quirk, int Toughness, int Speed, int Aggression, int Specials)
{
    public static readonly Fighting AsBase = new("", "", "", 0, 0, 0, 0);

    public static Fighting Of(RobotPlan p) =>
        new(p.moves ?? "", p.special ?? "", p.quirk ?? "", p.toughness, p.speed, p.aggression, p.specials);
}

/// <summary>A robot as the Studio holds it: every slot named, with the fighter its part comes off (empty = bare).</summary>
public sealed record Robot(string Name, string Base, IReadOnlyDictionary<string, string> From)
{
    public Fighting Fights { get; init; } = Fighting.AsBase;

    public static Robot Of(string fighter, string name) =>
        new(name, fighter, Catalog.Slots.ToDictionary(s => s.Id, s => Catalog.Original(fighter, s.Id)));

    /// <summary>Reads a saved plan the way Workshop.Make does: unknown slots are dropped, an unknown donor means the base's own part.</summary>
    public static Robot? Of(RobotPlan plan)
    {
        if (Workshop.Fighter(plan.@base) is not { } home) return null;
        var from = new Dictionary<string, string>(Of(home.Name, "").From);
        foreach (SlotChoice c in plan.parts ?? [])
        {
            if (c?.slot is null || !from.ContainsKey(c.slot)) continue;
            string donor = string.IsNullOrEmpty(c.from) ? "" : (Workshop.Fighter(c.from) ?? home).Name;
            from[c.slot] = donor.Length == 0 ? "" : Catalog.Original(donor, c.slot);
        }
        return new((plan.name ?? "").Trim(), home.Name, from) { Fights = Fighting.Of(plan) };
    }

    /// <summary>Only the slots that differ from the base, as the game expects.</summary>
    public RobotPlan Plan()
    {
        var plan = new RobotPlan
        {
            name = Name, @base = Base, moves = Fights.Moves, special = Fights.Special, quirk = Fights.Quirk,
            toughness = Fights.Toughness, speed = Fights.Speed, aggression = Fights.Aggression, specials = Fights.Specials,
        };
        foreach (SlotDef s in Catalog.Slots)
            if (From[s.Id] != Catalog.Original(Base, s.Id)) plan.parts.Add(new SlotChoice { slot = s.Id, from = From[s.Id] });
        return plan;
    }

    public Robot With(IEnumerable<string> slots, Func<string, string> from)
    {
        var next = new Dictionary<string, string>(From);
        foreach (string slot in slots) next[slot] = from(slot);
        return this with { From = next };
    }

    public bool Same(Robot other) =>
        Name == other.Name && Base == other.Base && Fights == other.Fights && From.All(p => other.From.GetValueOrDefault(p.Key) == p.Value);
}

/// <summary>The robot on the bench and the steps that made it. Not thread-safe: StudioHost holds the lock.</summary>
public sealed class Bench(Robot start)
{
    const int MaxSteps = 200;

    readonly List<(string Label, Robot Before)> undo = [], redo = [];
    Robot saved = start;

    public Robot Robot { get; private set; } = start;

    /// <summary>The file it was opened from or last saved to; null when it has none.</summary>
    public string? File { get; private set; }

    public bool Dirty => !Robot.Same(saved);
    public string? UndoLabel => undo.Count > 0 ? undo[^1].Label : null;
    public string? RedoLabel => redo.Count > 0 ? redo[^1].Label : null;

    public void Open(Robot robot, string? file)
    {
        Robot = saved = robot;
        File = file;
        undo.Clear();
        redo.Clear();
    }

    /// <summary>One undo step; false when it changes nothing.</summary>
    public bool Do(string label, Robot next)
    {
        if (next.Same(Robot)) return false;
        undo.Add((label, Robot));
        if (undo.Count > MaxSteps) undo.RemoveAt(0);
        redo.Clear();
        Robot = next;
        return true;
    }

    public string? Undo() => Step(undo, redo);
    public string? Redo() => Step(redo, undo);

    string? Step(List<(string Label, Robot Before)> from, List<(string Label, Robot Before)> to)
    {
        if (from.Count == 0) return null;
        var (label, before) = from[^1];
        from.RemoveAt(from.Count - 1);
        to.Add((label, Robot));
        Robot = before;
        return label;
    }

    public void Saved(string file)
    {
        saved = Robot;
        File = file;
    }

    /// <summary>Its file was deleted: what is on the bench is now the only copy, so it counts as unsaved.</summary>
    public void Orphaned()
    {
        File = null;
        saved = Robot with { Name = "" };
    }
}
