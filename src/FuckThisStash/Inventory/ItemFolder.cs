using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>Folds and unfolds weapons and, with the Foldables mod, empty packs.</summary>
internal static class ItemFolder
{
    internal static async Task<int> FoldAsync(InventoryController controller, IEnumerable<Item> items)
    {
        var folded = 0;
        foreach (var item in items.ToArray())
        {
            if (!CanFold(item, out var foldable)) continue;
            if (await Transactions.TryRunAsync(controller, ItemManipulator.Fold(foldable, folded: true, simulate: true))) folded++;
        }

        return folded;
    }

    /// <returns>The packs that are open now.</returns>
    internal static async Task<List<Item>> OpenAsync(InventoryController controller, IEnumerable<Item> packs)
    {
        var opened = new List<Item>();
        foreach (var pack in packs)
        {
            var foldable = pack.GetItemComponent<FoldableComponent>();
            if (await Transactions.TryRunAsync(controller, ItemManipulator.Fold(foldable, folded: false, simulate: true))) opened.Add(pack);
        }

        return opened;
    }

    private static bool CanFold(Item item, out FoldableComponent foldable)
    {
        foldable = null;
        if (item.PinLockState != EItemPinLockState.Free || !ItemManipulator.CanFold(item, out foldable) || foldable.Folded) return false;
        return item is not CompoundItem container || Containers.IsEmpty(container);
    }
}
