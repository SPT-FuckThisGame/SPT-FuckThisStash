using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Comfort.Common;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>Sends any number of moves, across containers, as one of the game's own sort operations.</summary>
internal static class LayoutApplier
{
    /// <summary>
    /// Performs the moves locally through the game's grids and slots and takes them back again, so that the game's own
    /// bounds, overlap, filter and item count checks decide whether the layout is valid.
    /// </summary>
    /// <param name="root">Container that holds every source and target; used for the game's permission check.</param>
    /// <param name="controller">Owner of <paramref name="root"/>.</param>
    /// <param name="moves">
    /// Containers must come before the items placed into them. A gun comes before the parts taken off it, and after the
    /// parts put on it, because its size may only change while it is in no grid. The caller must have ruled out containment cycles
    /// and too many nested backpacks: the game checks neither here, and a cycle would hang its parent walk.
    /// </param>
    /// <returns>The first error the game reported, or null when the moves can be passed to <see cref="ApplyAsync"/>.</returns>
    internal static Error Simulate(CompoundItem root, InventoryController controller, IReadOnlyList<PlannedMove> moves)
    {
        if (!controller.IsAllowedToSort(root)) return new CannotSortItemError(root);

        var removed = new List<ContainerRemoveResult>(moves.Count);
        var added = new List<ContainerAddResult>(moves.Count);
        try
        {
            return Perform(moves, removed, added);
        }
        finally
        {
            TakeBack(removed, added);
        }
    }

    /// <summary>Sends the simulated moves to the server and applies them locally.</summary>
    /// <remarks>
    /// The game does this in that order. When the local part fails, the server gets the old layout back, or the stash
    /// would come up in the new one after a restart.
    /// </remarks>
    /// <returns>A message for the user when the moves were not applied, otherwise null.</returns>
    internal static async Task<string> ApplyAsync(BackEndInventoryController controller, IReadOnlyList<PlannedMove> moves)
    {
        var origins = moves.Select(move => new PlannedMove(move.Item, move.Item.CurrentAddress)).ToArray();
        var operation = new BatchMoveOperation(controller, moves);
        try
        {
            var result = await RunAsync(callback => controller.Execute(operation, callback));
            if (result.Succeed) return null;
            Plugin.Log.LogError("The layout could not be applied: " + result.Error);
            if (!operation.HasFailedLocally) return "The new layout could not be applied. Nothing was moved.";

            var isRestored = await TryRestoreServerAsync(controller, origins);
            if (isRestored && !operation.IsInventoryBroken) return "The new layout could not be applied. Everything is back where it was.";
            return "The new layout could not be applied, and the inventory shown may be wrong. Restart the game before you move anything.";
        }
        finally
        {
            operation.Release();
        }
    }

    private static async Task<bool> TryRestoreServerAsync(BackEndInventoryController controller, IReadOnlyList<PlannedMove> origins)
    {
        try
        {
            var result = await RunAsync(callback => controller._backendSession.SendOperationRightNow(BatchMoveOperation.CreateCommand(origins), callback));
            if (result.Succeed) return true;
            Plugin.Log.LogError("The server refused to restore the old layout: " + result.Error);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError("The old layout could not be sent to the server: " + exception);
        }

        return false;
    }

    /// <summary>Waits for a game callback. The rest of the caller runs after the game's own code around it has finished.</summary>
    private static Task<IResult> RunAsync(Action<Callback> start)
    {
        var completion = new TaskCompletionSource<IResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        start(new Action<IResult>(result => completion.TrySetResult(result)));
        return completion.Task;
    }

    /// <summary>Takes all items out, then puts them in place, in the given order. Stops at the first error.</summary>
    internal static Error Perform(IReadOnlyList<PlannedMove> moves, List<ContainerRemoveResult> removed, List<ContainerAddResult> added)
    {
        foreach (var move in moves)
        {
            var result = move.Item.Parent.Remove(move.Item, simulate: false);
            if (result.Failed) return result.Error;
            removed.Add(result.Value);
        }

        foreach (var move in moves)
        {
            var result = move.To.Add(move.Item, simulate: false);
            if (result.Failed) return result.Error;
            added.Add(result.Value);
        }

        return null;
    }

    /// <summary>Takes back what <see cref="Perform"/> did, last step first.</summary>
    internal static void TakeBack(IReadOnlyList<ContainerRemoveResult> removed, IReadOnlyList<ContainerAddResult> added)
    {
        for (var i = added.Count - 1; i >= 0; i--) added[i].RollBack();
        for (var i = removed.Count - 1; i >= 0; i--) removed[i].RollBack();
    }
}
