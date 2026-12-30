using System;
using System.Reflection;
using System.Threading.Tasks;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using FuckThisStash.Inventory;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine.EventSystems;

namespace FuckThisStash.Patches;

/// <summary>Asks for confirmation like the game does, but then runs the mod's sort.</summary>
/// <remarks>
/// <see cref="GridSortPanel.Sort"/> would be the obvious target, but UIFixes replaces it to merge stacks first. Both
/// replacements would run, so this one starts earlier.
/// </remarks>
internal sealed class SortPatch : ModulePatch
{
    internal SortPatch()
        : base(PluginInfo.Guid)
    {
    }

    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GridSortPanel), nameof(GridSortPanel.ButtonClickHandler));

    [PatchPrefix]
    private static bool Prefix(GridSortPanel __instance, bool __runOriginal)
    {
        try
        {
            // Raids and other controllers don't use the backend request the mod builds on.
            if (!__runOriginal || __instance._controller is not BackEndInventoryController controller) return __runOriginal;
            var container = __instance._item;
            EventSystem.current.SetSelectedGameObject(null);
            if (StashActions.IsRunning) return false;
            ItemUiContext.Instance.ShowMessageWindow("UI/Inventory/SortAcceptConfirmation".Localized(), () => _ = SortAsync(__instance, controller, container), () => { });
            return false;
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError("The game's own sort is used, because the mod's could not be started: " + exception);
            return true;
        }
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
