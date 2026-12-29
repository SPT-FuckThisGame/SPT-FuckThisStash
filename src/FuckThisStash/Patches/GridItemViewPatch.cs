using System;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using FuckThisStash.UI;
using HarmonyLib;

namespace FuckThisStash.Patches;

/// <summary>Updates the cogwheel and the free space counter whenever an item tile gets an item.</summary>
[HarmonyPatch(typeof(GridItemView), nameof(GridItemView.NewGridItemView))]
internal static class GridItemViewPatch
{
    private static bool _hasFailed;

    private static void Postfix(GridItemView __instance, Item item, ItemController itemController, IItemOwner itemOwner)
    {
        if (_hasFailed) return;
        try
        {
            ManagedMarker.Bind(__instance, item, itemController);
            CapacityCounter.Bind(__instance, item, itemController, itemOwner);
        }
        catch (Exception exception)
        {
            // This runs for every tile. One error is enough, and the tile itself must still be shown.
            _hasFailed = true;
            Plugin.Log.LogError("Cogwheels and free space counters are no longer updated until the next start: " + exception);
        }
    }
}
