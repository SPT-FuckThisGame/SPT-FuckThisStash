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
        var groups = items.Where(CanGrow).GroupBy(KeyOf).Where(group => group.Count() > 1).ToArray();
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

    /// <summary>Moves as much as possible of <paramref name="sources"/> into <paramref name="targets"/>, which never lose anything.</summary>
    internal static async Task FillAsync(InventoryController controller, IEnumerable<Item> sources, IEnumerable<Item> targets)
    {
        var open = targets.Where(CanGrow).GroupBy(KeyOf)
            .ToDictionary(group => group.Key, group => new Queue<Item>(group.OrderByDescending(item => item.StackObjectsCount)));
        foreach (var source in sources)
        {
            if (!open.TryGetValue(KeyOf(source), out var stacks)) continue;
            while (stacks.Count > 0)
            {
                var target = stacks.Peek();
                var before = source.StackObjectsCount;
                var room = target.StackMaxSize - target.StackObjectsCount;
                if (!await Transactions.TryRunAsync(controller, ItemManipulator.TransferOrMerge(source, target, controller, simulate: true))) break;
                if (before >= room) stacks.Dequeue();
                if (before <= room) break;
            }
        }
    }

    /// <summary>Whether the stack may be changed and has room for more.</summary>
    internal static bool CanGrow(Item item)
    {
        return item.StackMaxSize > 1 && item.StackObjectsCount < item.StackMaxSize && item.PinLockState == EItemPinLockState.Free;
    }

    /// <summary>Only stacks with the same key are merged.</summary>
    internal static (string Template, bool IsFir) KeyOf(Item item) => (item.StringTemplateId, item.SpawnedInSession);
}
