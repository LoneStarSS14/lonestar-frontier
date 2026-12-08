// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Body.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.EntityEffects;
using Content.Shared.EntityEffects.EffectConditions;

namespace Content.Server.EntityEffects.EffectConditions;

public sealed class UniqueBloodstreamChemThresholdSystem : EntitySystem
{
    [Dependency] private readonly SharedSolutionContainerSystem _solution = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<CheckEntityEffectConditionEvent<UniqueBloodstreamChemThreshold>>(OnCheckCondition);
    }

    private void OnCheckCondition(ref CheckEntityEffectConditionEvent<UniqueBloodstreamChemThreshold> args)
    {
        var entity = args.Args.TargetEntity;
        if (!TryComp<BloodstreamComponent>(entity, out var bloodstream)
            || !_solution.ResolveSolution(entity, bloodstream.ChemicalSolutionName,
                ref bloodstream.ChemicalSolution, out var solution))
        {
            args.Result = false;
            return;
        }

        args.Result = solution.Contents.Count >= args.Condition.Min
                      && solution.Contents.Count <= args.Condition.Max;
    }
}
