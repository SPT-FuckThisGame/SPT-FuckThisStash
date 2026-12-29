using EFT.InventoryLogic;
using FuckThisStash.Inventory;
using HarmonyLib;

namespace FuckThisStash.Patches;

/// <summary>Keeps the inventory-wide listeners quiet while <see cref="BatchMoveOperation"/> raises its events.</summary>
[HarmonyPatch]
internal static class BatchEventsPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(ItemController), nameof(ItemController.SafeAddItemEventInvoke))]
    [HarmonyPatch(typeof(ItemController), nameof(ItemController.SafeRemoveItemEvent))]
    private static bool HoldListeners() => !BatchMoveOperation.HoldsListeners;
}
