namespace Content.Server._NF.Salvage;

/// <summary>
///     This component is attached to grids when a salvage mob is
///     spawned on them.
///     This attachment is done by SalvageMobRestrictionsSystem.
///     Mobs still on the linked grid are destroyed when this component is removed. // LoneStar
///     Mobs that have left it are released from grid cleanup. // LoneStar
/// </summary>
[RegisterComponent]
public sealed partial class SalvageMobRestrictionsGridComponent : Component
{
    [ViewVariables(VVAccess.ReadOnly)]
    [DataField("mobsToKill")]
    public List<EntityUid> MobsToKill = new();
}
