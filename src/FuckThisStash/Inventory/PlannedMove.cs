using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>One item and the grid cell or slot it ends up in.</summary>
internal readonly struct PlannedMove
{
    internal PlannedMove(Item item, ItemAddress to)
    {
        Item = item;
        To = to;
    }

    internal Item Item { get; }

    internal ItemAddress To { get; }
}
