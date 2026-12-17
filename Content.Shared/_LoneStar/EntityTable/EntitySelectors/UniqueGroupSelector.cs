using Content.Shared.EntityTable.ValueSelector;
using Content.Shared.Random.Helpers;
using Robust.Shared.Prototypes;

namespace Content.Shared.EntityTable.EntitySelectors;

/// <summary>
/// Gets spawns from a number of weighted child selectors without selecting the same child more than once.
/// </summary>
public sealed partial class UniqueGroupSelector : EntityTableSelector
{
    [DataField(required: true)]
    public NumberSelector Count = new ConstantNumberSelector(1);

    [DataField(required: true)]
    public List<EntityTableSelector> Children = new();

    protected override IEnumerable<EntProtoId> GetSpawnsImplementation(System.Random rand,
        IEntityManager entMan,
        IPrototypeManager proto,
        EntityTableContext ctx)
    {
        var children = new Dictionary<EntityTableSelector, float>(Children.Count);
        foreach (var child in Children)
        {
            if (child.CheckConditions(entMan, proto, ctx))
                children.Add(child, child.Weight);
        }

        var count = Count.Get(rand);
        if (count > children.Count)
            throw new InvalidOperationException($"Cannot select {count} unique entries from a table with only {children.Count} eligible entries.");

        for (var i = 0; i < count; i++)
        {
            var child = SharedRandomExtensions.Pick(children, rand);
            children.Remove(child);

            foreach (var spawn in child.GetSpawns(rand, entMan, proto, ctx))
            {
                yield return spawn;
            }
        }
    }
}
