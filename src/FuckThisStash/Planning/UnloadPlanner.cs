using System.Collections.Generic;
using System.Linq;

namespace FuckThisStash.Planning;

/// <summary>
/// Finds places for items that come from outside the stash without moving anything that is already there: managed
/// containers by their rules first, then free cells of the stash.
/// </summary>
internal static class UnloadPlanner
{
    /// <returns>A place for every item in <see cref="StashSnapshot.Incoming"/> that fits.</returns>
    internal static IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> Plan(StashSnapshot stash, SortSettings settings)
    {
        // A managed container that is being unloaded itself has no place yet, so nothing can go into it.
        var containers = StashPlanner.FindManagedContainers(stash);
        containers.ExceptWith(stash.Incoming);
        var assignment = new Assignment(stash, stash.Incoming, containers, new ContainerTypes(stash, containers), new HashSet<ItemSnapshot>(), StartingPoint.Empty,
            new Placement[stash.Items.Count], ItemOrder.BulkyFirst);
        assignment.Run();

        var moves = new List<KeyValuePair<ItemSnapshot, Placement>>();
        foreach (var item in stash.Incoming)
        {
            var placement = assignment.PlacementOf(item);
            if (placement.Container != null) moves.Add(new KeyValuePair<ItemSnapshot, Placement>(item, placement));
        }

        PlaceLoose(stash, assignment.Loose, settings, moves);
        return moves;
    }

    private static void PlaceLoose(StashSnapshot stash, IEnumerable<ItemSnapshot> items, SortSettings settings, List<KeyValuePair<ItemSnapshot, Placement>> moves)
    {
        var root = stash.Root.Grids[0];
        var grid = new PackingGrid(root.Width, root.Height);
        foreach (var item in stash.Root.Children)
        {
            var at = item.Position;
            grid.Occupy(at.X, at.Y, at.Rotated ? item.Height : item.Width, at.Rotated ? item.Width : item.Height);
        }

        foreach (var item in items)
        {
            if (!stash.Filters.Accepts(root.Filter, item.Template)) continue;
            if (!grid.TryFind(item.Width, item.Height, rotate: true, settings.BottomUp, settings.FreeRows, out var x, out var y, out var rotated) &&
                !grid.TryFind(item.Width, item.Height, rotate: true, settings.BottomUp, 0, out x, out y, out rotated)) continue;
            grid.Occupy(x, y, rotated ? item.Height : item.Width, rotated ? item.Width : item.Height);
            moves.Add(new KeyValuePair<ItemSnapshot, Placement>(item, new Placement(stash.Root, 0, x, y, rotated)));
        }
    }
}
