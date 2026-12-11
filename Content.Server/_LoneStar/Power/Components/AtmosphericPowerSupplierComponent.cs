namespace Content.Server._LoneStar.Power.Components;

/// <summary>
/// Disables a power supplier unless the atmosphere of its anchored tile is within the configured ranges.
/// </summary>
[RegisterComponent]
public sealed partial class AtmosphericPowerSupplierComponent : Component
{
    [DataField]
    public float MinTemperature = 0;

    [DataField]
    public float MaxTemperature = 500;

    [DataField]
    public float MinPressure = 0;

    [DataField]
    public float MaxPressure = 4500;

    [DataField]
    public TimeSpan PollInterval = TimeSpan.FromSeconds(15); // This doesnt have to be frequent, a long period is generally better to prevent flickering.

    [ViewVariables]
    public TimeSpan TimeUntilNextPoll = TimeSpan.Zero;
}
