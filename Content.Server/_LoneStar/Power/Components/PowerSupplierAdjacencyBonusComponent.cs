namespace Content.Server._LoneStar.Power.Components;

/// <summary>
/// Applies bonuses to matching adjacent power suppliers and emits heat into its anchored tile.
/// </summary>
[RegisterComponent]
public sealed partial class PowerSupplierAdjacencyBonusComponent : Component
{
    [DataField(required: true)]
    public List<string> Groups = [];

    /// <summary>
    /// Additive bonus supplied to each matching adjacent entity. A value of 0.1 adds ten percent.
    /// </summary>
    [DataField]
    public float Factor;

    /// <summary>
    /// Thermal energy emitted into the containing atmosphere each second while influencing entities, in joules.
    /// </summary>
    [DataField]
    public float HeatPerSecond;

    [ViewVariables]
    public float ReceivingFactor = 1f;

    [ViewVariables]
    public bool ActiveHeating;

    [ViewVariables]
    public float BaseMaxSupply;

    [ViewVariables]
    public float AppliedMaxSupply;

    [ViewVariables]
    public bool BaseMaxSupplyInitialized;

    /// <summary>
    /// Entities affected by this component that must be recalculated when it moves or shuts down.
    /// </summary>
    [ViewVariables]
    public HashSet<EntityUid> InfluencedEntities = [];
}
