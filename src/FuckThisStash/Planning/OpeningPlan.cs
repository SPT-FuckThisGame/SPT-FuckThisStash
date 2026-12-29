using System.Collections.Generic;
using System.Linq;

namespace FuckThisStash.Planning;

/// <summary>
/// Splits a plan that fills folded packs. A pack can only open where it has room, and only take items once it is open:
/// the first part clears the room and parks the pack's future contents loose in the stash, the second one puts them in.
/// </summary>
internal sealed class OpeningPlan
{
    private OpeningPlan(IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> first, IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> second)
    {
        First = first;
        Second = second;
    }

    internal IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> First { get; }

    internal IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> Second { get; }

    /// <param name="stash">Snapshot that describes <paramref name="opening"/> as open already.</param>
    /// <returns>Null when the stash has no room to park the contents.</returns>
    internal static OpeningPlan TryCreate(StashSnapshot stash, StashPlan plan, ISet<ItemSnapshot> opening)
    {
        var second = plan.Moves.Where(move => opening.Contains(move.Value.Container)).ToArray();
        var parked = new HashSet<ItemSnapshot>(second.Select(move => move.Key));
        var targets = plan.Moves.ToDictionary(move => move.Key, move => move.Value);

        var root = stash.Root.Grids[0];
        var grid = new PackingGrid(root.Width, root.Height);
        foreach (var item in stash.Items)
        {
            var at = targets.TryGetValue(item, out var target) ? target : item.Position;
            if (at.Container == stash.Root) grid.Occupy(at.X, at.Y, at.Rotated ? item.Height : item.Width, at.Rotated ? item.Width : item.Height);
        }

        foreach (var item in parked.OrderBy(item => item, ItemOrder.Dense))
        {
            if (!grid.TryFind(item.Width, item.Height, rotate: true, bottomUp: false, 0, out var x, out var y, out var rotated)) return null;
            grid.Occupy(x, y, rotated ? item.Height : item.Width, rotated ? item.Width : item.Height);
            targets[item] = new Placement(stash.Root, 0, x, y, rotated);
        }

        // Parked items are now loose, so they can come first; the order of all others still puts containers before contents.
        var first = second.Select(move => move.Key).Concat(plan.Moves.Select(move => move.Key).Where(item => !parked.Contains(item)))
            .Select(item => new KeyValuePair<ItemSnapshot, Placement>(item, targets[item])).Where(move => !move.Value.Equals(move.Key.Position)).ToArray();
        return new OpeningPlan(first, second);
    }
}
