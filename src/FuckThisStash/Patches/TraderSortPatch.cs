using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using FuckThisStash.Inventory;
using HarmonyLib;

namespace FuckThisStash.Patches;

/// <summary>Orders trader goods like the stash when the user asked for it.</summary>
[HarmonyPatch(typeof(ItemSorter), nameof(ItemSorter.Sort), typeof(IEnumerable<Item>))]
internal static class TraderSortPatch
{
    private static void Postfix(ref List<Item> __result)
    {
        if (Settings.SortTraders.Value && TraderSorter.IsTraderStock(__result)) __result = TraderSorter.Sort(__result);
    }
}
