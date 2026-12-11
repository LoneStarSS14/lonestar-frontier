using Content.Server.Radio.EntitySystems;
using Content.Server.Pinpointer;
using Content.Shared.Mobs.Components;
using Content.Shared.Trigger;
using Content.Shared.Trigger.Components.Effects;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Server.GameObjects; // Frontier
using Content.Server.Station.Systems; // Frontier
using Content.Shared.Humanoid; // Frontier
using Content.Shared.Implants.Components;
using Content.Shared.Mobs;

namespace Content.Server.Trigger.Systems;

public sealed class RattleOnTriggerSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototypeManager = default!;
    [Dependency] private readonly RadioSystem _radio = default!;
    [Dependency] private readonly NavMapSystem _navMap = default!;
    [Dependency] private readonly TransformSystem _transform = default!; // Frontier
    [Dependency] private readonly StationSystem _station = default!; // Frontier

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RattleOnTriggerComponent, TriggerEvent>(OnTrigger);
        SubscribeLocalEvent<RattleComponent, TriggerEvent>(OnLegacyRattleTrigger);
    }

    private void OnTrigger(Entity<RattleOnTriggerComponent> ent, ref TriggerEvent args)
    {
        // LoneStar: Legacy tracking implants use the original retry messages.
        if (HasComp<RattleComponent>(ent))
            return;

        if (args.Key != null && !ent.Comp.KeysIn.Contains(args.Key))
            return;

        var target = ent.Comp.TargetUser ? args.User : ent.Owner;

        if (target == null)
            return;

        if (!TryComp<MobStateComponent>(target.Value, out var mobstate))
            return;

        args.Handled = true;

        if (!ent.Comp.Messages.TryGetValue(mobstate.CurrentState, out var messageId))
            return;

        // Frontier: more specific species, grid and coordinate messages

        // // Gets the location of the user
        // var posText = FormattedMessage.RemoveMarkupOrThrow(_navMap.GetNearestBeaconString(target.Value));
        // var message = Loc.GetString(messageId, ("user", target.Value), ("position", posText));

        // Gets location of the implant
        var pos = _transform.GetMapCoordinates(target.Value);
        var x = (int)pos.X;
        var y = (int)pos.Y;
        var posText = $"({x}, {y})";

        // Frontier: Gets station location of the implant
        var station = _station.GetOwningStation(ent);
        var stationText = station is null ? "" : $"{Name(station.Value)} ";

        // Frontier: Gets species of the implant user
        var speciesText = $"";
        if (TryComp<HumanoidAppearanceComponent>(target.Value, out var species))
            speciesText = $" ({species!.Species})";

        var message = Loc.GetString(messageId, ("user", target.Value), ("specie", speciesText), ("grid", stationText!), ("position", posText));
        // End Frontier

        // Sends a message to the radio channel specified by the implant
        _radio.SendRadioMessage(ent.Owner, message, _prototypeManager.Index(ent.Comp.RadioChannel), ent.Owner);
    }

    // LoneStar start
    private void OnLegacyRattleTrigger(Entity<RattleComponent> ent, ref TriggerEvent args)
    {
        if (!TryComp<SubdermalImplantComponent>(ent, out var implanted) ||
            implanted.ImplantedEntity is not { } target ||
            !TryComp<MobStateComponent>(target, out var mobstate) ||
            mobstate.CurrentState == MobState.Alive)
            return;

        var pos = _transform.GetMapCoordinates(ent.Owner);
        var posText = $"({(int) pos.X}, {(int) pos.Y})";
        var station = _station.GetOwningStation(ent.Owner);
        var stationText = station is null ? "" : $"{Name(station.Value)} ";
        var speciesText = TryComp<HumanoidAppearanceComponent>(target, out var species)
            ? $" ({species.Species})"
            : "";

        var localeKey = args.IsRetry
            ? mobstate.CurrentState == MobState.Critical ? ent.Comp.CritRetryMessage : ent.Comp.DeathRetryMessage
            : mobstate.CurrentState == MobState.Critical ? ent.Comp.CritMessage : ent.Comp.DeathMessage;
        var message = Loc.GetString(
            localeKey,
            ("user", target),
            ("specie", speciesText),
            ("grid", stationText),
            ("position", posText));

        _radio.SendRadioMessage(
            ent.Owner,
            message,
            _prototypeManager.Index(ent.Comp.RadioChannel),
            ent.Owner);
        args.Handled = true;
    }
    // LoneStar end
}