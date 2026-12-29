using System;
using System.Threading.Tasks;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using FuckThisStash.Inventory;
using FuckThisStash.UI;
using HarmonyLib;
using UnityEngine.EventSystems;

namespace FuckThisStash.Patches;

/// <summary>Asks for confirmation like the game does, but then runs the mod's sort.</summary>
/// <remarks>
/// <see cref="GridSortPanel.Sort"/> would be the obvious target, but UIFixes replaces it to merge stacks first. Both
/// replacements would run, so this one starts earlier.
/// </remarks>
[HarmonyPatch(typeof(GridSortPanel), nameof(GridSortPanel.ButtonClickHandler))]
internal static class SortPatch
{
    private static bool Prefix(GridSortPanel __instance, InventoryController ____controller, CompoundItem ____item, bool __runOriginal)
    {
        // Raids and other controllers don't use the backend request the mod builds on.
        if (!__runOriginal || ____controller is not BackEndInventoryController) return __runOriginal;
        EventSystem.current.SetSelectedGameObject(null);
        if (StashActions.IsRunning) return false;
        ItemUiContext.Instance.ShowMessageWindow("UI/Inventory/SortAcceptConfirmation".Localized(), () => _ = SortAsync(__instance, ____controller, ____item), () => { });
        return false;
    }

    private static async Task SortAsync(GridSortPanel panel, InventoryController controller, CompoundItem container)
    {
        panel.ChangeProgress(inProgress: true);
        try
        {
            await StashActions.SortAsync(controller, container);
        }
        finally
        {
            panel.ChangeProgress(inProgress: false);
        }
    }
}

/// <summary>Adds the mod's buttons wherever the game shows a sort button.</summary>
[HarmonyPatch(typeof(GridSortPanel), nameof(GridSortPanel.Show))]
internal static class SortPanelShowPatch
{
    private static void Postfix(GridSortPanel __instance, InventoryController controller, CompoundItem item)
    {
        try
        {
            SortButtons.Attach(__instance, controller, item);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError("The Organize button could not be added: " + exception);
        }
    }
}
