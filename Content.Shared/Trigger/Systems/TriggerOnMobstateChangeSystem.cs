using System.Threading;
using Content.Shared.FloofStation;
using Content.Shared.Implants;
using Content.Shared.Interaction.Events;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Content.Shared.Trigger.Components;
using Content.Shared.Trigger.Components.Triggers;
using Content.Shared.Verbs;
using Robust.Shared.Timing;

namespace Content.Shared.Trigger.Systems;

public sealed partial class TriggerOnMobstateChangeSystem : EntitySystem
{
    [Dependency] private readonly TriggerSystem _trigger = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TriggerOnMobstateChangeComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<TriggerOnMobstateChangeComponent, SuicideEvent>(OnSuicide);

        SubscribeLocalEvent<TriggerOnMobstateChangeComponent, ImplantRelayEvent<MobStateChangedEvent>>(OnMobStateRelay);
        SubscribeLocalEvent<TriggerOnMobstateChangeComponent, ImplantRelayEvent<SuicideEvent>>(OnSuicideRelay);
        SubscribeLocalEvent<TriggerOnMobstateChangeComponent, ImplantRelayEvent<ReTriggerRattleImplantEvent>>(OnFtlArriveRelay);
        SubscribeLocalEvent<TriggerOnMobstateChangeComponent, ImplantRelayEvent<GetVerbsEvent<Verb>>>(OnVerbRelay);
    }

    private void OnMobStateChanged(
        EntityUid uid,
        TriggerOnMobstateChangeComponent component,
        MobStateChangedEvent args)
    {
        component.RattleCancelToken.Cancel();
        component.RattleCancelToken = new CancellationTokenSource();
        TryRunTrigger(uid, component, args.Target, args.NewMobState, args.Origin); // LoneStar
    }

    /// <summary>
    /// Checks if the user has any implants that prevent suicide to avoid some cheesy strategies
    /// Prevents suicide by handling the event without killing the user
    /// </summary>
    private void OnSuicide(EntityUid uid, TriggerOnMobstateChangeComponent component, SuicideEvent args)
    {
        if (args.Handled)
            return;

        if (!component.PreventSuicide)
            return;

        _popup.PopupEntity(Loc.GetString("suicide-prevented"), args.Victim, args.Victim);
        args.Handled = true;
    }

    private void OnSuicideRelay(EntityUid uid,
        TriggerOnMobstateChangeComponent component,
        ImplantRelayEvent<SuicideEvent> args)
    {
        OnSuicide(
            uid,
            component,
            args.Event);
    }

    private void OnMobStateRelay(EntityUid uid,
        TriggerOnMobstateChangeComponent component,
        ImplantRelayEvent<MobStateChangedEvent> args) =>
        OnMobStateChanged(uid, component, args.Event);

    // LoneStar start
    private void TryRunTrigger(
        EntityUid uid,
        TriggerOnMobstateChangeComponent component,
        EntityUid changedStateMobUid,
        MobState state,
        EntityUid? stateChangerUid = null,
        bool retry = false)
    {
        if (!component.Enabled || !component.MobState.Contains(state))
            return;

        if (component.PreventVore && HasComp<VoredComponent>(changedStateMobUid))
            return;

        var user = component.TargetMobstateEntity ? changedStateMobUid : stateChangerUid;

        if (HasComp<TimerTriggerComponent>(uid))
            _trigger.ActivateTimerTrigger(uid, user);
        else
            _trigger.Trigger(uid, user, component.KeyOut, retry);

        if (!TryComp<MindContainerComponent>(changedStateMobUid, out var mindContainer))
            return;

        var mind = CompOrNull<MindComponent>(mindContainer.Mind);
        if (mind?.UserId == null)
            return;

        component.RattleCancelToken.Cancel();
        component.RattleCancelToken = new CancellationTokenSource();
        Robust.Shared.Timing.Timer.Spawn(component.RattleRefireDelay,
            () => CheckAndTryRefire(uid, component, changedStateMobUid),
            component.RattleCancelToken.Token);
    }

    private void CheckAndTryRefire(
        EntityUid uid,
        TriggerOnMobstateChangeComponent component,
        EntityUid changedStateMobUid)
    {
        if (!Exists(uid) || !Exists(changedStateMobUid) ||
            Deleted(uid) || Deleted(changedStateMobUid) ||
            !TryComp<MobStateComponent>(changedStateMobUid, out var mobState))
            return;

        TryRunTrigger(uid, component, changedStateMobUid, mobState.CurrentState, retry: true);
    }

    private void OnFtlArriveRelay(EntityUid uid,
        TriggerOnMobstateChangeComponent component,
        ImplantRelayEvent<ReTriggerRattleImplantEvent> args)
    {
        TryRunTrigger(
            uid,
            component,
            args.Event.Implanted,
            args.Event.CurrentState,
            null);
    }

    private void OnVerbRelay(EntityUid uid,
        TriggerOnMobstateChangeComponent component,
        ImplantRelayEvent<GetVerbsEvent<Verb>> args)
    {
        OnGetVerbs(uid, component, args.Event);
    }

    private void OnGetVerbs(
        EntityUid uid,
        TriggerOnMobstateChangeComponent component,
        GetVerbsEvent<Verb> args)
    {
        if (args.User != args.Target || !component.PreventSuicide)
            return;

        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("trigger-on-mobstate-verb-text", ("state", component.Enabled ? "ON" : "OFF")),
            Act = () =>
            {
                component.Enabled = !component.Enabled;
                _popup.PopupEntity(
                    Loc.GetString("trigger-on-mobstate-verb-popup", ("state", component.Enabled ? "ENABLED" : "DISABLED")),
                    args.User,
                    args.User);
            },
            Disabled = false,
            Message = "Toggle whether or not this thing tells everyone you are dead both inside and outside."
        });
    }
    // LoneStar end
}
