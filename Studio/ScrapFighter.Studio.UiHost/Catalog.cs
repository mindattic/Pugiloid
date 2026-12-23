#nullable enable
namespace ScrapFighter.Studio.UiHost;

/// <summary>One place a part can go, and which fighters have a part for it.</summary>
public sealed record SlotDef(string Id, string Label, string Group, string? Twin, string[] From);

/// <summary>The slots and fighters, read off the game's own Anchor list and Roster.</summary>
public static class Catalog
{
    /// <summary>Head to foot, in the order the Studio lists them.</summary>
    static readonly (string Group, string[] Anchors)[] Layout =
    [
        ("Head and neck", ["Head", Workshop.Plate, "Neck"]),
        ("Torso", ["Torso", "Waist", "Pelvis"]),
        ("Arms", ["Shoulder", "Bicep", "Tricep", "Fore", "Fist"]),
        ("Legs", ["Thigh", "Knee", "Shin", "Ankle", "Foot"]),
    ];

    public static readonly string[] Groups = [.. Layout.Select(g => g.Group), .. Unlisted().Length > 0 ? ["Other"] : Array.Empty<string>()];

    public static readonly SlotDef[] Slots =
    [
        .. Layout.SelectMany(g => g.Anchors.SelectMany(Sides).Select(slot => Define(slot, g.Group))),
        .. Unlisted().Select(slot => Define(slot, "Other")),
    ];

    static readonly Dictionary<string, SlotDef> ById = Slots.ToDictionary(s => s.Id);

    public static SlotDef? Slot(string id) => ById.GetValueOrDefault(id);

    /// <summary>What the fighter has in a slot: its own name, or empty when it has nothing there.</summary>
    public static string Original(string fighter, string slot) =>
        ById[slot].From.Contains(fighter) ? fighter : "";

    // The robot's own left is 1; it is listed first, as people say it.
    static IEnumerable<string> Sides(string part) => Exists(part) ? [part] : [part + "1", part + "0"];

    static bool Exists(string slot) => slot == Workshop.Plate || Enum.TryParse<Anchor>(slot, out _);

    static string? Twin(string slot)
    {
        char last = slot[^1];
        return last is '0' or '1' ? slot[..^1] + (last == '0' ? '1' : '0') : null;
    }

    static SlotDef Define(string slot, string group) => new(
        slot, Workshop.LabelOf(slot), group, Twin(slot),
        [.. Roster.All.Where(d => d.Parts.Any(p => Workshop.SlotOf(p) == slot)).Select(d => d.Name)]);

    // An anchor the game gains later still shows, under its own heading.
    static string[] Unlisted()
    {
        var listed = Layout.SelectMany(g => g.Anchors.SelectMany(Sides)).ToHashSet();
        return [.. Enum.GetNames<Anchor>().Where(a => !listed.Contains(a))];
    }
}
