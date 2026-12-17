using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Robust.Shared.Prototypes;

namespace Content.Shared.EntityEffects.Effects.Solution;

/// <summary>
/// Sets the temperature of the target solution to a fixed value.
/// </summary>
public sealed partial class SetSolutionTemperature : EntityEffect
{
    [DataField(required: true)]
    public float Temperature;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-set-solution-temperature-effect",
            ("chance", Probability),
            ("temperature", Temperature));

    public override void Effect(EntityEffectBaseArgs args)
    {
        if (!args.EntityManager.TryGetComponent<SolutionComponent>(args.TargetEntity, out var solution))
            return;

        var solutionContainer = args.EntityManager.System<SharedSolutionContainerSystem>();
        solutionContainer.SetTemperature((args.TargetEntity, solution), Temperature);
    }
}

/// <summary>
/// Adjusts the temperature of the target solution by a given amount.
/// </summary>
public sealed partial class AdjustSolutionTemperature : EntityEffect
{
    [DataField(required: true)]
    public float Delta;

    [DataField]
    public float MinTemp;

    [DataField]
    public float MaxTemp = float.PositiveInfinity;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("entity-effect-guidebook-adjust-solution-temperature-effect",
            ("chance", Probability),
            ("deltasign", MathF.Sign(Delta)),
            ("mintemp", MinTemp),
            ("maxtemp", MaxTemp));

    public override void Effect(EntityEffectBaseArgs args)
    {
        if (!args.EntityManager.TryGetComponent<SolutionComponent>(args.TargetEntity, out var solution))
            return;

        var scale = args is EntityEffectReagentArgs reagentArgs ? reagentArgs.Scale.Float() : 1f;
        var temperature = Math.Clamp(solution.Solution.Temperature + scale * Delta, MinTemp, MaxTemp);

        var solutionContainer = args.EntityManager.System<SharedSolutionContainerSystem>();
        solutionContainer.SetTemperature((args.TargetEntity, solution), temperature);
    }
}

/// <summary>
/// Adjusts the thermal energy of the target solution by a given amount.
/// </summary>
public sealed partial class AdjustSolutionThermalEnergy : EntityEffect
{
    [DataField(required: true)]
    public float Delta;

    [DataField]
    public float MinTemp;

    [DataField]
    public float MaxTemp = float.PositiveInfinity;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("entity-effect-guidebook-adjust-solution-temperature-effect",
            ("chance", Probability),
            ("deltasign", MathF.Sign(Delta)),
            ("mintemp", MinTemp),
            ("maxtemp", MaxTemp));

    public override void Effect(EntityEffectBaseArgs args)
    {
        if (!args.EntityManager.TryGetComponent<SolutionComponent>(args.TargetEntity, out var solution))
            return;

        var scale = args is EntityEffectReagentArgs reagentArgs ? reagentArgs.Scale.Float() : 1f;
        var delta = scale * Delta;

        if (delta == 0 ||
            delta > 0 && solution.Solution.Temperature >= MaxTemp ||
            delta < 0 && solution.Solution.Temperature <= MinTemp)
        {
            return;
        }

        var solutionContainer = args.EntityManager.System<SharedSolutionContainerSystem>();
        solutionContainer.AddThermalEnergyClamped((args.TargetEntity, solution), delta, MinTemp, MaxTemp);
    }
}
