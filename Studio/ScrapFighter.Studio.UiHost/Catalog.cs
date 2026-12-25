#nullable enable
using ScrapFighter.Studio.Contract;

namespace ScrapFighter.Studio.UiHost;

/// <summary>The game's slots, fighters and ways of fighting, as the window is told them once. What they are is decided in Assets/Scripts/Editing.</summary>
public static class Catalog
{
    public static readonly StudioCatalogState State = new(
        [.. Roster.All.Select(d => new FighterInfo(d.Name, d.Tagline, PartStats.CharacterLine(d.Name), Readout.Grade(Designs.Difficulty(d))))],
        [.. Slots.Groups.Select(g => g.Name)],
        [.. Slots.Groups.SelectMany(g => Slots.All.Where(s => g.Stems.Contains(PartStats.StemOf(s))).Select(s =>
            new SlotInfo(s, Workshop.LabelOf(s), g.Name, PartStats.JobOf(PartStats.StemOf(s)), Slots.TwinOf(s), [.. Slots.MakersOf(s)])))],
        [.. Traits.All.Select(t => new TraitInfo(t.ToString(), Traits.LabelOf(t), Traits.JobOf(t), Traits.IsTemper(t),
            [.. Traits.ChoicesFor(t).Select(c => new TraitChoice(c, Traits.NameOf(t, c), Traits.LineOf(t, c), Traits.AnswerTo(t, c)))]))],
        RobotStats.Names, RobotStore.MaxName);

    public static ReadoutInfo Info(Readout r) => new(
        [.. Enumerable.Range(0, RobotStats.Names.Length).Select(i => Shown(r.Stats[i] * 100f))],
        Shown(r.Difficulty), Readout.Grade(r.Difficulty), r.About);

    static double Shown(float v) => Math.Round(v, 1);
}
