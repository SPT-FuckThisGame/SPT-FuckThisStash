using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>Merges partial stacks of the same item. Found-in-raid stacks only merge with each other.</summary>
internal static class StackMerger
{
    /// <returns>Number of stacks that disappeared.</returns>
    internal static async Task<int> MergeAsync(InventoryController controller, IEnumerable<Item> items)
    {
        var merged = 0;
        var groups = items.Where(item => item.StackMaxSize > 1 && item.StackObjectsCount < item.StackMaxSize && IsFree(item))
            .GroupBy(item => (item.StringTemplateId, item.SpawnedInSession)).Where(group => group.Count() > 1).ToArray();
        foreach (var group in groups)
        {
            // Filling the largest stacks from the smallest empties as many stacks as possible with the fewest operations.
            var stacks = group.OrderByDescending(item => item.StackObjectsCount).ToList();
            var target = 0;
            while (target < stacks.Count - 1)
            {
                var source = stacks[stacks.Count - 1];
                var before = source.StackObjectsCount;
                var room = stacks[target].StackMaxSize - stacks[target].StackObjectsCount;
                if (!await Transactions.TryRunAsync(controller, ItemManipulator.TransferOrMerge(source, stacks[target], controller, simulate: true))) break;
                if (before <= room)
                {
                    stacks.RemoveAt(stacks.Count - 1);
                    merged++;
                }

                if (before >= room) target++;
            }
        }

        return merged;
    }

    private static bool IsFree(Item item) => item.PinLockState == EItemPinLockState.Free;
}
