using Content.Server._CS;
using Content.Server.Emp;
using Content.Server.Ghost;
using Content.Shared._CS.RolePlayIncentiveShared;
using Content.Shared.Damage;
using Content.Shared.Examine;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Robust.Shared.Random; // Frontier
using Robust.Shared.Timing;

namespace Content.Server.Light.EntitySystems;

/// <summary>
///     System for the PoweredLightComponents
/// </summary>
public sealed partial class PoweredLightSystem : SharedPoweredLightSystem
{
    [Dependency] private IRobustRandom _random = default!; // Frontier
    [Dependency] private IGameTiming _gameTiming = default!;
    [Dependency] private RoleplayIncentiveSystem _rpi = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<PoweredLightComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<PoweredLightComponent, GhostBooEvent>(OnGhostBoo);
        SubscribeLocalEvent<PoweredLightComponent, EmpPulseEvent>(OnEmpPulse);
        SubscribeLocalEvent<PoweredLightComponent, ExaminedEvent>(OnExamined);
    }

    private void OnGhostBoo(EntityUid uid, PoweredLightComponent light, GhostBooEvent args)
    {
        if (light.IgnoreGhostsBoo || HasComp<BlinkingPoweredLightComponent>(uid))
            return; // The light is immune or already blinking.

        // check cooldown first to prevent abuse
        var curTime = GameTiming.CurTime;
        if (light.LastGhostBlink != null && curTime <= light.LastGhostBlink + light.GhostBlinkingCooldown)
            return;

        light.LastGhostBlink = curTime;

        var blinkingComp = EnsureComp<BlinkingPoweredLightComponent>(uid);
        blinkingComp.StopBlinkingTime = curTime + light.GhostBlinkingTime;
        Dirty(uid, blinkingComp);

        args.Handled = true;
    }

    private void OnMapInit(EntityUid uid, PoweredLightComponent light, MapInitEvent args)
    {
        // TODO: Use ContainerFill dog
        if (light.HasLampOnSpawn != null)
        {
            var entity = EntityManager.SpawnEntity(light.HasLampOnSpawn, EntityManager.GetComponent<TransformComponent>(uid).Coordinates);
            ContainerSystem.Insert(entity, light.LightBulbContainer);
        }
        // need this to update visualizers
        UpdateLight(uid, light);
    }

    protected override void OnBulbBroken(EntityUid uid, PoweredLightComponent light, bool rewardFixing)
    {
        light.BrokenTime = _gameTiming.CurTime;
        light.GiveFixReward = rewardFixing || light.DebugAlwaysReward;
    }

    protected override void OnBulbInserted(EntityUid uid, EntityUid bulbUid, PoweredLightComponent light, EntityUid? user)
    {
        if (TryComp<LightBulbComponent>(bulbUid, out var bulb) && bulb.State == LightBulbState.Normal)
            RewardFixing(light, user, uid);
    }

    public override bool ReplaceSpawnedPrototype(Entity<PoweredLightComponent> light, string bulb)
    {
        var replaced = base.ReplaceSpawnedPrototype(light, bulb);
        if (replaced)
            ResetBrokenStuff(light.Comp);

        return replaced;
    }

    public override void HandleLightDamaged(EntityUid uid, PoweredLightComponent component, DamageChangedEvent args)
    {
        if (args.DamageIncreased)
            TryDestroyBulb(uid, component, rewardFixing: true);
    }

    private void OnExamined(EntityUid uid, PoweredLightComponent light, ExaminedEvent args)
    {
        if (!light.GiveFixReward || !TryComp<RoleplayIncentiveComponent>(args.Examiner, out var rpiComp))
            return;

        var timeBroken = _gameTiming.CurTime - light.BrokenTime;
        var payData = _rpi.AppraiseBrokenLight(args.Examiner, timeBroken, rpiComp, true);
        if (payData.FinalPay <= 0)
            return;

        if (payData.SpreeBonus > 0)
        {
            args.PushMarkup(Loc.GetString(
                "powered-light-examine-fix-reward-spree",
                ("amount", payData.FinalPay),
                ("time", (int) timeBroken.TotalMinutes),
                ("spreeamount", payData.SpreeBonus),
                ("spreecount", payData.SpreeCount)));
        }
        else
        {
            args.PushMarkup(Loc.GetString(
                "powered-light-examine-fix-reward",
                ("amount", payData.FinalPay),
                ("time", (int) timeBroken.TotalMinutes)));
        }
    }

    private void RewardFixing(PoweredLightComponent light, EntityUid? user, EntityUid lightUid)
    {
        var giveReward = light.GiveFixReward;
        var brokenTime = light.BrokenTime;
        ResetBrokenStuff(light);
        if (user == null || !giveReward)
            return;

        RaiseLocalEvent(user.Value, new FixedLightEvent(_gameTiming.CurTime - brokenTime, user.Value, lightUid));
    }

    private static void ResetBrokenStuff(PoweredLightComponent light)
    {
        light.BrokenTime = TimeSpan.Zero;
        light.GiveFixReward = false;
    }

    private void OnEmpPulse(EntityUid uid, PoweredLightComponent component, ref EmpPulseEvent args)
    {
        // Frontier: break lights probabilistically
        if (_random.Prob(component.LightBreakChance))
        {
            if (TryDestroyBulb(uid, component, rewardFixing: true))
                args.Affected = true;
        }
        // End Frontier: break lights probabilistically
    }
}
