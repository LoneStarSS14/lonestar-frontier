// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.EntityEffects;
using Content.Shared.FixedPoint;
using Content.Shared.Localizations;
using Robust.Shared.Prototypes;

namespace Content.Shared.EntityEffects.EffectConditions;

/// <summary>
/// Checks for at least the specified amount of damage from the configured damage types or groups.
/// </summary>
/// <remarks>
/// DamageSpecifier splits damage groups across types, so this greedily reconstructs group thresholds.
/// Any damage in a specified group contributes to that group's total.
/// </remarks>
public sealed partial class TypedDamageThresholdCondition : EntityEffectCondition
{
    [DataField(required: true)]
    public DamageSpecifier Damage = default!;

    [DataField]
    public bool Inverted;

    public override bool Condition(EntityEffectBaseArgs args)
    {
        if (!args.EntityManager.TryGetComponent(args.TargetEntity, out DamageableComponent? damageable))
            return Inverted;

        var result = MeetsThreshold(IoCManager.Resolve<IPrototypeManager>(), damageable.Damage);
        return result ^ Inverted;
    }

    public override string GuidebookExplanation(IPrototypeManager prototype)
    {
        var damages = new List<string>();
        AddDamageDescriptions(prototype, damages);

        return Loc.GetString("reagent-effect-condition-guidebook-typed-damage-threshold",
            ("inverse", Inverted),
            ("changes", ContentLocalizationManager.FormatListToOr(damages)));
    }

    private bool MeetsThreshold(IPrototypeManager prototype, DamageSpecifier actual)
    {
        var comparison = new DamageSpecifier(Damage);

        foreach (var group in prototype.EnumeratePrototypes<DamageGroupPrototype>())
        {
            var groupDamage = RemoveGroupThreshold(comparison, group);
            if (groupDamage <= FixedPoint2.Zero)
                continue;

            if (actual.TryGetDamageInGroup(group, out var total) && total >= groupDamage)
                return true;
        }

        foreach (var (damageType, threshold) in comparison.DamageDict)
        {
            if (actual.DamageDict.TryGetValue(damageType, out var value) && value >= threshold)
                return true;
        }

        return false;
    }

    private void AddDamageDescriptions(IPrototypeManager prototype, List<string> damages)
    {
        var comparison = new DamageSpecifier(Damage);

        foreach (var group in prototype.EnumeratePrototypes<DamageGroupPrototype>())
        {
            var groupDamage = RemoveGroupThreshold(comparison, group);
            if (groupDamage <= FixedPoint2.Zero)
                continue;

            damages.Add(Loc.GetString("health-change-display",
                ("kind", group.LocalizedName),
                ("amount", MathF.Abs(groupDamage.Float())),
                ("deltasign", 1)));
        }

        foreach (var (kind, amount) in comparison.DamageDict)
        {
            damages.Add(Loc.GetString("health-change-display",
                ("kind", prototype.Index<DamageTypePrototype>(kind).LocalizedName),
                ("amount", MathF.Abs(amount.Float())),
                ("deltasign", 1)));
        }
    }

    private static FixedPoint2 RemoveGroupThreshold(DamageSpecifier comparison, DamageGroupPrototype group)
    {
        var lowestDamage = FixedPoint2.MaxValue;

        foreach (var damageType in group.DamageTypes)
        {
            if (!comparison.DamageDict.TryGetValue(damageType, out var value))
                return FixedPoint2.Zero;

            lowestDamage = value < lowestDamage ? value : lowestDamage;
        }

        if (lowestDamage <= FixedPoint2.Zero)
            return FixedPoint2.Zero;

        var groupDamage = lowestDamage * group.DamageTypes.Count;
        if (MathF.Abs(groupDamage.Float() - MathF.Round(groupDamage.Float())) < 0.02f)
            groupDamage = MathF.Round(groupDamage.Float());

        foreach (var damageType in group.DamageTypes)
        {
            comparison.DamageDict[damageType] -= lowestDamage;

            if (MathF.Abs(comparison.DamageDict[damageType].Float()
                          - MathF.Round(comparison.DamageDict[damageType].Float())) < 0.02f)
                comparison.DamageDict[damageType] = MathF.Round(comparison.DamageDict[damageType].Float());
        }

        comparison.ClampMin(FixedPoint2.Zero);
        comparison.TrimZeros();
        return groupDamage;
    }
}
