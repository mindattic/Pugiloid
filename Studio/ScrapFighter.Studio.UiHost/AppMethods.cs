#nullable enable
using ScrapFighter.Studio.Contract;

namespace ScrapFighter.Studio.UiHost;

/// <summary>The contract's methods (contract.ts in the Electron app) over <see cref="StudioHost"/>.</summary>
public sealed class AppMethods(StudioHost studio) : IScrapFighterStudioMethods
{
    public Task<StudioFighterMeshesResult> StudioFighterMeshesAsync(StudioFighterMeshesParams p, CancellationToken cancel) =>
        Task.Run(() => new StudioFighterMeshesResult([.. (Workshop.Fighter(p.Fighter)?.Parts ?? []).Select(Wire.Mesh)]), cancel);

    public Task<StudioPreviewResult> StudioPreviewAsync(StudioPreviewParams p, CancellationToken cancel) =>
        Task.Run(() => new StudioPreviewResult(studio.Preview(p.Fighter, p.File)), cancel);

    public Task<Said> StudioRobotNewAsync(StudioRobotNewParams p, CancellationToken cancel) => Task.FromResult(studio.New(p.Base));
    public Task<Said> StudioRobotOpenAsync(StudioRobotOpenParams p, CancellationToken cancel) => Task.FromResult(studio.Open(p.File));
    public Task<Said> StudioRobotRenameAsync(StudioRobotRenameParams p, CancellationToken cancel) => Task.FromResult(studio.Rename(p.Name));
    public Task<StudioRobotSaveResult> StudioRobotSaveAsync(StudioRobotSaveParams p, CancellationToken cancel) => Task.FromResult(studio.Save(p.Overwrite));
    public Task<Said> StudioRobotDuplicateAsync(StudioRobotDuplicateParams p, CancellationToken cancel) => Task.FromResult(studio.Duplicate(p.File));
    public Task<Said> StudioRobotDeleteAsync(StudioRobotDeleteParams p, CancellationToken cancel) => Task.FromResult(studio.Delete(p.File));
    public Task<Said> StudioRobotFightAsync(Nothing p, CancellationToken cancel) => Task.Run(studio.Fight, cancel);
    public Task<Said> StudioPartSetAsync(StudioPartSetParams p, CancellationToken cancel) => Task.FromResult(studio.SetPart(p.Slot, p.From, p.BothSides));
    public Task<Said> StudioPartResetAsync(StudioPartResetParams p, CancellationToken cancel) => Task.FromResult(studio.ResetPart(p.Slot, p.BothSides));
    public Task<Said> StudioTraitSetAsync(StudioTraitSetParams p, CancellationToken cancel) => Task.FromResult(studio.SetTrait(p.Trait, p.Choice));
    public Task<Said> StudioTraitResetAsync(Nothing p, CancellationToken cancel) => Task.FromResult(studio.ResetTraits());
    public Task<StudioTryResult> StudioTryAsync(StudioTryParams p, CancellationToken cancel) => Task.FromResult(new StudioTryResult(studio.Try(p.Field, p.Choice, p.BothSides)));
    public Task<Said> StudioRobotReassembleAsync(Nothing p, CancellationToken cancel) => Task.FromResult(studio.Reassemble());
    public Task<Said> StudioRobotStripAsync(Nothing p, CancellationToken cancel) => Task.FromResult(studio.Strip());
    public Task<Said> StudioRobotRandomiseAsync(Nothing p, CancellationToken cancel) => Task.FromResult(studio.Randomise());
    public Task<Said> StudioHistoryUndoAsync(Nothing p, CancellationToken cancel) => Task.FromResult(studio.Undo());
    public Task<Said> StudioHistoryRedoAsync(Nothing p, CancellationToken cancel) => Task.FromResult(studio.Redo());
}
