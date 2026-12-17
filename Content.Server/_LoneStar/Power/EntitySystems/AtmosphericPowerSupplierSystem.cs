using Content.Server._LoneStar.Power.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Robust.Shared.GameObjects;

namespace Content.Server._LoneStar.Power.EntitySystems;

public sealed class AtmosphericPowerSupplierSystem : EntitySystem
{
    [Dependency] private readonly AtmosphereSystem _atmosphere = default!;

    public override void Initialize()
    {
        UpdatesBefore.Add(typeof(PowerNetSystem));

        SubscribeLocalEvent<AtmosphericPowerSupplierComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<AtmosphericPowerSupplierComponent, AnchorStateChangedEvent>(OnAnchorStateChanged);
    }

    private void OnStartup(Entity<AtmosphericPowerSupplierComponent> entity, ref ComponentStartup args)
    {
        Poll(entity);
    }

    private void OnAnchorStateChanged(
        Entity<AtmosphericPowerSupplierComponent> entity,
        ref AnchorStateChangedEvent args)
    {
        Poll(entity);
    }

    public override void Update(float frameTime)
    {
        var query = EntityQueryEnumerator<AtmosphericPowerSupplierComponent>();
        while (query.MoveNext(out var uid, out var component))
        {
            component.TimeUntilNextPoll -= TimeSpan.FromSeconds(frameTime);
            if (component.TimeUntilNextPoll > TimeSpan.Zero)
                continue;

            Poll((uid, component));
        }
    }

    private void Poll(Entity<AtmosphericPowerSupplierComponent> entity)
    {
        if (entity.Comp == null) return;
        var component = entity.Comp;
        component.TimeUntilNextPoll = component.PollInterval;
        if (!TryComp<PowerSupplierComponent>(entity, out var supplier))
        {
            Log.Error($"{ToPrettyString(entity)} has {nameof(AtmosphericPowerSupplierComponent)} without " +
                      $"{nameof(PowerSupplierComponent)}.");
            return;
        }

        if (!Transform(entity).Anchored) return;

        var atmosphere = _atmosphere.GetContainingMixture(entity.Owner, ignoreExposed: true);
        supplier.Enabled = atmosphere != null &&
                           IsWithinRange(atmosphere.Temperature, component.MinTemperature, component.MaxTemperature) &&
                           IsWithinRange(atmosphere.Pressure, component.MinPressure, component.MaxPressure);
    }

    private static bool IsWithinRange(float value, float minimum, float maximum)
    {
        return minimum <= value && value <= maximum;
    }
}
