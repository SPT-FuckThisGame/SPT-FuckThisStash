using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>Questions about containers that several features ask.</summary>
internal static class Containers
{
    internal static bool HasGrids(Item item) => item is CompoundItem { Grids: { Length: > 0 } };

    internal static bool IsFolded(Item item) => item.GetItemComponent<FoldableComponent>() is { Folded: true };

    /// <summary>Folded or key-locked containers hold nothing and accept nothing.</summary>
    internal static bool IsClosed(CompoundItem container)
    {
        return IsFolded(container) || container.GetItemComponent<LockableComponent>() is { Locked: true };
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
