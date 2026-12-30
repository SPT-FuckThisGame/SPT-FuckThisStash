using System;
using EFT.InventoryLogic;
using EFT.UI;
using FuckThisStash.Inventory;
using FuckThisStash.Rules;
using FuckThisStash.UI;
using HarmonyLib;

namespace FuckThisStash.Patches;

/// <summary>Adds "Manage container" to the context menu of containers in the stash, and "Flatten" to that of guns.</summary>
[HarmonyPatch(typeof(ItemUiContext), nameof(ItemUiContext.GetItemContextInteractions))]
internal static class ItemContextMenuPatch
{
    private const string ManageId = "FuckThisStash.Manage";
    private const string FlattenId = "FuckThisStash.Flatten";

    private static void Postfix(ItemContext itemContext, ContextInteractions<EItemInfoButton> __result, InventoryController ____itemController)
    {
        try
        {
            if (__result == null || itemContext.ViewType != EItemViewType.Inventory || ____itemController is not BackEndInventoryController controller) return;
            if (itemContext.Item is not CompoundItem item || !Containers.IsInside(item, controller.Inventory.Stash)) return;
            var rules = RuleStore.For(controller.Profile.ProfileId);
            if (item is Weapon gun)
            {
                if (GunFlattener.CanFlatten(gun, rules)) __result.method_2(FlattenId, "Flatten", () => StashActions.FlattenAsync(controller, gun), Icons.Flatten);
                return;
            }

            if (!Containers.HasGrids(item)) return;
            var rule = rules.FindEnabled(item.Id);
            __result.method_2(ManageId, rule == null ? "Manage container" : "Managed: " + rule.Priority, () => RuleWindow.Open(controller, item), Icons.Gear);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError("The context menu entry could not be added: " + exception);
        }
    }
}

/// <summary>Closes the rule window together with the game's own windows.</summary>
[HarmonyPatch(typeof(ItemUiContext), nameof(ItemUiContext.CloseAllWindows))]
internal static class CloseAllWindowsPatch
{
    private static void Postfix() => RuleWindow.CloseIfOpen();
}
