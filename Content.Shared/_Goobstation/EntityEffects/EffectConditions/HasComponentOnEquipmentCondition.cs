// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Shared.Inventory;
using Robust.Shared.Prototypes;

namespace Content.Shared.EntityEffects.EffectConditions;

public sealed partial class HasComponentOnEquipmentCondition : EntityEffectCondition
{
    [DataField(required: true)]
    public ComponentRegistry Components = default!;

    [DataField]
    public bool Inverted;

    public override bool Condition(EntityEffectBaseArgs args)
    {
        var found = false;

        if (args.EntityManager.TryGetComponent<InventoryComponent>(args.TargetEntity, out _)
            && args.EntityManager.System<InventorySystem>().TryGetContainerSlotEnumerator(
                args.TargetEntity, out var enumerator, SlotFlags.WITHOUT_POCKET))
        {
            while (enumerator.NextItem(out var item))
            {
                foreach (var component in Components.Values)
                {
                    if (!args.EntityManager.HasComponent(item, component.Component.GetType()))
                        continue;

                    found = true;
                    break;
                }

                if (found)
                    break;
            }
        }

        return found ^ Inverted;
    }

    public override string GuidebookExplanation(IPrototypeManager prototype)
    {
        // Same reasoning as before
        return "TODO";
    }
}
