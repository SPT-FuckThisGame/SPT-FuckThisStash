using EFT.InventoryLogic;
using FuckThisStash.Rules;

namespace FuckThisStash.Inventory;

/// <summary>Questions about containers that several features ask.</summary>
internal static class Containers
{
    /// <summary>The streamer item case has the same id on SPT 4.1 and 5.0.</summary>
    private const string StreamerCaseTemplate = "66bc98a01a47be227a5e956e";

    internal static bool HasGrids(Item item) => item is CompoundItem { Grids: { Length: > 0 } };

    internal static bool IsFolded(Item item) => item.GetItemComponent<FoldableComponent>() is { Folded: true };

    /// <summary>The streamer case is made for the quest Collector, which asks for one of each item in it. All must be found in raid.</summary>
    internal static bool HoldsOneOfEach(Item container) => container.StringTemplateId == StreamerCaseTemplate;

    /// <summary>Folded or key-locked containers hold nothing and accept nothing.</summary>
    internal static bool IsClosed(CompoundItem container)
    {
        return IsFolded(container) || container.GetItemComponent<LockableComponent>() is { Locked: true };
    }

    /// <summary>Whether the item is locked and everything inside it has to stay as it is, too.</summary>
    internal static bool IsContentLocked(Item item, RuleStore rules)
    {
        return item.PinLockState == EItemPinLockState.Locked && rules.FindEnabled(item.Id) is not { ManageWhenLocked: true };
    }

    /// <summary>Unrotated size of a foldable container in the given state.</summary>
    internal static IntVec2 SizeWhen(CompoundItem container, bool folded)
    {
        return container.CalculateExtraSize(container.GetItemComponent<FoldableComponent>(), folded).Apply(container.Width, container.Height);
    }

    internal static bool IsEmpty(CompoundItem container)
    {
        foreach (var grid in container.Grids)
        {
            if (grid.ItemCollection.Count > 0) return false;
        }

        return true;
    }

    /// <summary>Whether a character wears or carries the item, at any depth.</summary>
    /// <remarks>Called regularly for item tiles, so it doesn't use the game's enumerator, which allocates.</remarks>
    internal static bool IsOnCharacter(Item item)
    {
        for (var address = item.CurrentAddress; address != null && address is not OwnerItself;)
        {
            var parent = address.Container.ParentItem;
            if (parent is InventoryEquipment) return true;
            address = parent.CurrentAddress;
        }

        return false;
    }

    /// <summary>Whether <paramref name="item"/> lies anywhere below <paramref name="root"/>.</summary>
    internal static bool IsInside(Item item, CompoundItem root)
    {
        foreach (var parent in item.GetAllParentItems())
        {
            if (parent == root) return true;
        }

        return false;
    }
}
