using System.Collections.Generic;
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
    /// <remarks>The caller goes on after the game's own code around the callback has finished, see <see cref="Transactions"/>.</remarks>
    internal static Task<IResult> ApplyAsync(InventoryController controller, IReadOnlyList<PlannedMove> moves)
    {
        var completion = new TaskCompletionSource<IResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        controller.Execute(new BatchMoveOperation(controller, moves), result => completion.SetResult(result));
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

    internal static void TakeBack(IReadOnlyList<ContainerRemoveResult> removed, IReadOnlyList<ContainerAddResult> added)
    {
        added.RollBack();
        removed.RollBack();
    }
}
