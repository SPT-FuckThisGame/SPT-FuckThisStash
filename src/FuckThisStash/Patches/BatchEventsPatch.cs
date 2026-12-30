using System.Reflection;
using EFT.InventoryLogic;
using FuckThisStash.Inventory;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace FuckThisStash.Patches;

/// <summary>Keeps the inventory-wide listeners quiet while <see cref="BatchMoveOperation"/> raises its events.</summary>
internal sealed class BatchEventsPatch : ModulePatch
{
    private readonly string _method;

    /// <param name="method">Name of the method of <see cref="ItemController"/> that calls the listeners.</param>
    internal BatchEventsPatch(string method)
        : base(PluginInfo.Guid)
    {
        _method = method;
    }

    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(ItemController), _method);

    [PatchPrefix]
    private static bool HoldListeners() => !BatchMoveOperation.HoldsListeners;
}
