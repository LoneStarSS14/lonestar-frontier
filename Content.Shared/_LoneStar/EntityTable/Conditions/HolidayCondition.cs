using Robust.Shared.GameObjects;
using Content.Shared.EntityTable.EntitySelectors;
using Robust.Shared.Prototypes;

namespace Content.Shared.EntityTable.Conditions;

public sealed partial class HolidayCondition : EntityTableCondition
{
    [DataField(required: true)]
    public string Holiday = default!;

    protected override bool EvaluateImplementation(
        EntityTableSelector root,
        IEntityManager entMan,
        IPrototypeManager proto,
        EntityTableContext ctx)
    {
        var ev = new HolidayConditionCheckEvent(Holiday);
        entMan.EventBus.RaiseEvent(EventSource.Local, ref ev);
        return ev.IsActive;
    }
}

[ByRefEvent]
public record struct HolidayConditionCheckEvent(string Holiday, bool IsActive = false);
