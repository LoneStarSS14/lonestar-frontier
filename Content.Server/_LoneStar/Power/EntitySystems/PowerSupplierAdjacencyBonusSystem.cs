using Content.Server._LoneStar.Power.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Power.Generator;
using Content.Shared.Examine;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Physics;
using System.Linq;

namespace Content.Server._LoneStar.Power.EntitySystems;

public sealed class PowerSupplierAdjacencyBonusSystem : EntitySystem
{
    private static readonly Vector2i[] CardinalOffsets =
    [
        new(1, 0),
        new(-1, 0),
        new(0, 1),
        new(0, -1),
    ];

    [Dependency] private readonly AtmosphereSystem _atmosphere = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly TransformSystem _transform = default!;

    public override void Initialize()
    {
        UpdatesBefore.Add(typeof(PowerNetSystem));
        UpdatesAfter.Add(typeof(GeneratorSystem));

        SubscribeLocalEvent<PowerSupplierAdjacencyBonusComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<PowerSupplierAdjacencyBonusComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<PowerSupplierAdjacencyBonusComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<PowerSupplierAdjacencyBonusComponent, AnchorStateChangedEvent>(OnAnchorStateChanged);
        SubscribeLocalEvent<PowerSupplierAdjacencyBonusComponent, ExaminedEvent>(OnExamined);
    }

    private void OnStartup(Entity<PowerSupplierAdjacencyBonusComponent> entity, ref ComponentStartup args)
    {
        RefreshAround(entity);
    }

    private void OnMapInit(Entity<PowerSupplierAdjacencyBonusComponent> entity, ref MapInitEvent args)
    {
        if (TryComp<PowerSupplierComponent>(entity, out var supplier) && supplier.MaxSupply > 0f)
        {
            entity.Comp.BaseMaxSupply = supplier.MaxSupply;
            entity.Comp.AppliedMaxSupply = supplier.MaxSupply;
            entity.Comp.BaseMaxSupplyInitialized = true;
        }

        RefreshAround(entity);
    }

    private void OnShutdown(Entity<PowerSupplierAdjacencyBonusComponent> entity, ref ComponentShutdown args)
    {
        if (TryComp<PowerSupplierComponent>(entity, out var supplier))
            supplier.MaxSupply = entity.Comp.BaseMaxSupply;

        foreach (var influenced in entity.Comp.InfluencedEntities)
            Refresh(influenced, entity.Owner);
    }

    private void OnAnchorStateChanged(
        Entity<PowerSupplierAdjacencyBonusComponent> entity,
        ref AnchorStateChangedEvent args)
    {
        if (args.Detaching)
        {
            entity.Comp.ReceivingFactor = 1f;
            ApplyFactor(entity);

            foreach (var influenced in entity.Comp.InfluencedEntities)
                Refresh(influenced, entity.Owner);

            entity.Comp.InfluencedEntities.Clear();
            return;
        }

        RefreshAround(entity);
    }

    private void RefreshAround(Entity<PowerSupplierAdjacencyBonusComponent> entity)
    {
        var toRefresh = new HashSet<EntityUid>(entity.Comp.InfluencedEntities);
        toRefresh.Add(entity.Owner);

        if (TryComp<TransformComponent>(entity, out var transform) &&
            transform is { Anchored: true, GridUid: not null } &&
            HasComp<BroadphaseComponent>(transform.GridUid.Value))
        {
            var tile = _transform.GetGridTilePositionOrDefault((entity, transform));
            foreach (var offset in CardinalOffsets)
            {
                var candidates = new HashSet<EntityUid>();
                _lookup.GetLocalEntitiesIntersecting(transform.GridUid.Value, tile + offset, candidates, 0f);
                toRefresh.UnionWith(candidates);
            }
        }

        entity.Comp.InfluencedEntities.Clear();
        foreach (var nearby in toRefresh)
            Refresh(nearby);

        if (TryComp<TransformComponent>(entity, out transform) && transform.Anchored)
        {
            foreach (var nearby in toRefresh)
            {
                if (nearby == entity.Owner ||
                    !TryComp<PowerSupplierAdjacencyBonusComponent>(nearby, out var nearbyBonus) ||
                    !TryComp<TransformComponent>(nearby, out var nearbyTransform) ||
                    !AreCardinallyAdjacent(
                        (entity, Transform(entity)),
                        (nearby, nearbyTransform)) ||
                    !HaveMatchingGroup(entity.Comp, nearbyBonus))
                {
                    continue;
                }

                entity.Comp.InfluencedEntities.Add(nearby);
            }
        }
    }

    private void OnExamined(Entity<PowerSupplierAdjacencyBonusComponent> entity, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("power-supplier-adjacency-bonus-examine-factor",
            ("factor", (entity.Comp.ReceivingFactor * 100f).ToString("0.##"))));

        args.PushMarkup(Loc.GetString(entity.Comp.ActiveHeating
            ? "power-supplier-adjacency-bonus-examine-heating"
            : "power-supplier-adjacency-bonus-examine-not-heating",
            ("heat", entity.Comp.HeatPerSecond.ToString("0.##"))));
    }

    public override void Update(float frameTime)
    {
        var query = EntityQueryEnumerator<PowerSupplierAdjacencyBonusComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var bonus, out var transform))
        {
            ReconcileMaxSupply((uid, bonus));
            EmitHeat((uid, bonus), transform, frameTime);
        }
    }

    private void ReconcileMaxSupply(Entity<PowerSupplierAdjacencyBonusComponent> entity)
    {
        if (!TryComp<PowerSupplierComponent>(entity, out var supplier))
            return;

        if (!entity.Comp.BaseMaxSupplyInitialized)
        {
            if (supplier.MaxSupply <= 0f)
                return;

            entity.Comp.BaseMaxSupply = supplier.MaxSupply;
            entity.Comp.AppliedMaxSupply = supplier.MaxSupply;
            entity.Comp.BaseMaxSupplyInitialized = true;
        }

        if (!MathHelper.CloseTo(supplier.MaxSupply, entity.Comp.AppliedMaxSupply))
            entity.Comp.BaseMaxSupply = supplier.MaxSupply;

        ApplyFactor(entity);
    }

    private void Refresh(EntityUid uid, EntityUid? ignored = null)
    {
        if (!TryComp<PowerSupplierAdjacencyBonusComponent>(uid, out var bonus) ||
            !TryComp<TransformComponent>(uid, out var transform))
        {
            return;
        }

        bonus.ReceivingFactor = 1f;
        if (transform.GridUid is not { } grid ||
            !transform.Anchored ||
            !HasComp<BroadphaseComponent>(grid))
        {
            ApplyFactor((uid, bonus));
            return;
        }

        var tile = _transform.GetGridTilePositionOrDefault((uid, transform));
        foreach (var offset in CardinalOffsets)
        {
            var entities = new HashSet<EntityUid>();
            _lookup.GetLocalEntitiesIntersecting(grid, tile + offset, entities, 0f);

            foreach (var other in entities)
            {
                if (other == uid ||
                    other == ignored ||
                    !TryComp<PowerSupplierAdjacencyBonusComponent>(other, out var otherBonus) ||
                    !TryComp<TransformComponent>(other, out var otherTransform) ||
                    !AreCardinallyAdjacent((uid, transform), (other, otherTransform)) ||
                    !HaveMatchingGroup(bonus, otherBonus))
                {
                    continue;
                }

                bonus.ReceivingFactor += otherBonus.Factor;
            }
        }

        ApplyFactor((uid, bonus));
    }

    private bool AreCardinallyAdjacent(
        Entity<TransformComponent> first,
        Entity<TransformComponent> second)
    {
        if (!first.Comp.Anchored ||
            !second.Comp.Anchored ||
            first.Comp.GridUid == null ||
            first.Comp.GridUid != second.Comp.GridUid)
        {
            return false;
        }

        var firstTile = _transform.GetGridTilePositionOrDefault((first.Owner, (TransformComponent?)first.Comp));
        var secondTile = _transform.GetGridTilePositionOrDefault((second.Owner, (TransformComponent?)second.Comp));
        var delta = firstTile - secondTile;
        return Math.Abs(delta.X) + Math.Abs(delta.Y) == 1;
    }

    private static bool HaveMatchingGroup(
        PowerSupplierAdjacencyBonusComponent first,
        PowerSupplierAdjacencyBonusComponent second)
    {
        return first.Groups.Any(group => second.Groups.Contains(group));
    }

    private void ApplyFactor(Entity<PowerSupplierAdjacencyBonusComponent> entity)
    {
        if (!entity.Comp.BaseMaxSupplyInitialized ||
            !TryComp<PowerSupplierComponent>(entity, out var supplier))
            return;

        supplier.MaxSupply = MathF.Max(0f, entity.Comp.BaseMaxSupply) * MathF.Max(0f, entity.Comp.ReceivingFactor);
        entity.Comp.AppliedMaxSupply = supplier.MaxSupply;
    }

    private void EmitHeat(
        Entity<PowerSupplierAdjacencyBonusComponent> entity,
        TransformComponent transform,
        float frameTime)
    {
        var enabled = !TryComp<PowerSupplierComponent>(entity, out var supplier) || supplier.Enabled;
        entity.Comp.ActiveHeating = enabled && transform.Anchored && entity.Comp.HeatPerSecond != 0f;
        if (!entity.Comp.ActiveHeating)
            return;

        if (_atmosphere.GetContainingMixture((entity, transform), ignoreExposed: true, excite: true) is { } mixture)
            _atmosphere.AddHeat(mixture, entity.Comp.HeatPerSecond * frameTime);
        else
            entity.Comp.ActiveHeating = false;
    }
}
