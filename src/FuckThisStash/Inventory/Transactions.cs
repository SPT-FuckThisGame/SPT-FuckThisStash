using System.Threading.Tasks;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>Runs single inventory operations through the game.</summary>
internal static class Transactions
{
    /// <summary>Sends a simulated operation and waits until it is applied locally.</summary>
    internal static async Task<bool> TryRunAsync(InventoryController controller, OperationResult operation)
    {
        if (operation.Failed)
        {
            Plugin.LogDebug("Operation refused: " + operation.Error);
            return false;
        }

        var result = await controller.TryRunNetworkTransaction(operation);
        if (result.Succeed) return true;
        Plugin.LogDebug("Operation failed: " + result.Error);
        return false;
    }
}
