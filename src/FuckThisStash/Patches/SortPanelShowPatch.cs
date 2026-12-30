using System;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using FuckThisStash.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace FuckThisStash.Patches;

/// <summary>Adds the mod's buttons wherever the game shows a sort button.</summary>
internal sealed class SortPanelShowPatch : ModulePatch
{
    private static readonly ErrorThrottle Errors = new(nameof(SortPanelShowPatch));

    internal SortPanelShowPatch()
        : base(PluginInfo.Guid)
    {
    }

    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GridSortPanel), nameof(GridSortPanel.Show));

    [PatchPostfix]
    private static void Postfix(GridSortPanel __instance, InventoryController controller, CompoundItem item)
    {
        try
        {
            SortButtons.Attach(__instance, controller, item);
        }
        catch (Exception exception)
        {
            Errors.Report(exception);
        }
    }
}
