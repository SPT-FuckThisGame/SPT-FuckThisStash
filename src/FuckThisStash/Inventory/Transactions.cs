using System.Threading.Tasks;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>Runs single inventory operations through the game.</summary>
internal static class Transactions
{
    /// <summary>Sends a simulated operation and waits until it is applied locally.</summary>
    /// <remarks>
    /// The game adds an operation to the next request only after its callback returned. A caller that went on inside the
    /// callback would get its next operation in first, and the server would see the operations in reverse order.
    /// </remarks>
    internal static async Task<bool> TryRunAsync(InventoryController controller, OperationResult operation)
    {
        if (operation.Failed)
        {
            Plugin.LogDebug("Operation refused: " + operation.Error);
            return false;
        }

        var transaction = controller.TryRunNetworkTransaction(operation);
        var isDelayed = !transaction.IsCompleted;
        var result = await transaction;
        if (isDelayed) await Task.Yield();
        if (result.Succeed) return true;
        Plugin.LogDebug("Operation failed: " + result.Error);
        return false;
    }
}
