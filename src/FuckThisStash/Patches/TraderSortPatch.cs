using System;
using System.Reflection;
using EFT.InventoryLogic;
using FuckThisStash.Inventory;
using HarmonyLib;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;

namespace FuckThisStash.Patches;

/// <summary>Orders trader goods like the stash when the user asked for it.</summary>
internal sealed class TraderSortPatch : ModulePatch
{
    private static readonly ErrorThrottle Errors = new(nameof(TraderSortPatch));

    internal TraderSortPatch()
        : base(PluginInfo.Guid)
    {
    }

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(ItemSorter), nameof(ItemSorter.Sort), [typeof(Il2CppSystem.Collections.Generic.IEnumerable<Item>)]);
    }

    [PatchPostfix]
    private static void Postfix(ref Il2CppSystem.Collections.Generic.List<Item> __result)
    {
        if (!Settings.SortTraders.Value) return;
        try
        {
            var items = __result.ToManagedList();
            if (TraderSorter.IsTraderStock(items)) __result = TraderSorter.Sort(items).ToIl2CppList();
        }
        catch (Exception exception)
        {
            Errors.Report(exception);
        }
    }
}
