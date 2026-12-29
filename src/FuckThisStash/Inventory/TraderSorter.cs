using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using FuckThisStash.Planning;

namespace FuckThisStash.Inventory;

/// <summary>Orders the goods of traders by the configured criteria.</summary>
internal static class TraderSorter
{
    internal static bool IsTraderStock(List<Item> items) => items.Count > 0 && items[0].Owner?.OwnerType == EOwnerType.Trader;

    internal static List<Item> Sort(List<Item> items)
    {
        SortOrderFile.Refresh();
        var settings = Settings.GetSortSettings();
        // Traders don't buy their own goods, so there is no value to compare.
        var order = new ItemOrder(settings.Criteria.Where(criterion => criterion.Key != SortKey.Value).ToArray());
        return items.Select(item => (Item: item, Snapshot: SnapshotBuilder.CreateDetached(item))).OrderBy(pair => pair.Snapshot, order).Select(pair => pair.Item).ToList();
    }
}
