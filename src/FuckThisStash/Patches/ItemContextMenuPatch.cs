using System;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using FuckThisStash.Inventory;
using FuckThisStash.Rules;
using FuckThisStash.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace FuckThisStash.Patches;

/// <summary>Adds "Manage container" to the context menu of containers in the stash, and "Flatten" to that of guns.</summary>
internal sealed class ItemContextMenuPatch : ModulePatch
{
    private const string ManageId = "FuckThisStash.Manage";
    private const string FlattenId = "FuckThisStash.Flatten";

    private static readonly ErrorThrottle Errors = new(nameof(ItemContextMenuPatch));

    internal ItemContextMenuPatch()
        : base(PluginInfo.Guid)
    {
    }

    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(ItemUiContext), nameof(ItemUiContext.GetItemContextInteractions));

    [PatchPostfix]
    private static void Postfix(ItemUiContext __instance, ItemContext itemContext, ContextInteractions<EItemInfoButton> __result)
    {
        try
        {
            if (__result != null) AddEntries(__instance, itemContext, __result);
        }
        catch (Exception exception)
        {
            Errors.Report(exception);
        }
    }

    private static void AddEntries(ItemUiContext context, ItemContext itemContext, ContextInteractions<EItemInfoButton> menu)
    {
        if (itemContext.ViewType != EItemViewType.Inventory || context._itemController is not BackEndInventoryController controller) return;
        if (itemContext.Item is not CompoundItem item || !Containers.IsInside(item, controller.Inventory.Stash)) return;
        var rules = RuleStore.For(controller.Profile.ProfileId);
        if (item is Weapon gun)
        {
            if (GunFlattener.CanFlatten(gun, rules)) menu.AddDynamicInteraction(FlattenId, "Flatten", () => StashActions.FlattenAsync(controller, gun), Icons.Flatten);
            return;
        }

        if (!Containers.HasGrids(item)) return;
        var rule = rules.FindEnabled(item.Id);
        menu.AddDynamicInteraction(ManageId, rule == null ? "Manage container" : "Managed: " + rule.Priority, () => RuleWindow.Open(controller, item), Icons.Gear);
    }
}
