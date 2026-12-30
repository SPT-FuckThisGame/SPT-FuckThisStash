using System;
using System.Collections.Generic;
using System.Linq;

namespace FuckThisStash.Planning;

/// <summary>Lays out the contents of one container in a visible order.</summary>
internal static class GridLayout
{
    /// <summary>
    /// Places <paramref name="items"/> by the sort settings. If they don't fit that way, the free rows are given up,
    /// then the order is replaced by the densest one.
    /// </summary>
    /// <param name="fixedItems">Items that keep their cells.</param>
    /// <param name="freeRows">Rows at the top to keep free: <see cref="SortSettings.FreeRows"/> for the stash, 0 for containers.</param>
    /// <returns>A position for every item, or null when they don't fit in any order.</returns>
    internal static Dictionary<ItemSnapshot, Placement> TryArrange(ItemSnapshot container,
        IReadOnlyCollection<ItemSnapshot> items, IReadOnlyCollection<ItemSnapshot> fixedItems, FilterTable filters, SortSettings settings, int freeRows)
    {
        var ordered = items.ToArray();
        Array.Sort(ordered, new ItemOrder(settings.Criteria));
        freeRows = Math.Min(Math.Max(freeRows, 0), container.Grids[0].Height / 2);
        var result = TryPlace(container, ordered, fixedItems, filters, settings.Rotate, settings.BottomUp, freeRows);
        if (result == null && freeRows > 0)
        {
            result = TryPlace(container, ordered, fixedItems, filters, settings.Rotate, settings.BottomUp, 0);
        }

        return result ?? TryArrangeDense(container, ordered, fixedItems, filters, settings.BottomUp);
    }

    /// <summary>Places the items as tightly as possible, regardless of the sort settings.</summary>
    internal static Dictionary<ItemSnapshot, Placement> TryArrangeDense(ItemSnapshot container,
        IReadOnlyCollection<ItemSnapshot> items, IReadOnlyCollection<ItemSnapshot> fixedItems, FilterTable filters, bool bottomUp = false)
    {
        var ordered = items.ToArray();
        Array.Sort(ordered, ItemOrder.Dense);
        return TryPlace(container, ordered, fixedItems, filters, rotate: true, bottomUp, 0);
    }

    private static Dictionary<ItemSnapshot, Placement> TryPlace(ItemSnapshot container, ItemSnapshot[] ordered,
        IReadOnlyCollection<ItemSnapshot> fixedItems, FilterTable filters, bool rotate, bool bottomUp, int freeRows)
    {
        var grids = new PackingGrid[container.Grids.Length];
        var counts = new int[grids.Length];
        for (var i = 0; i < grids.Length; i++) grids[i] = new PackingGrid(container.Grids[i].Width, container.Grids[i].Height);
        foreach (var item in fixedItems)
        {
            var at = item.Position;
            grids[at.Grid].Occupy(at.X, at.Y, at.Rotated ? item.Height : item.Width, at.Rotated ? item.Width : item.Height);
            counts[at.Grid]++;
        }

        var result = new Dictionary<ItemSnapshot, Placement>(ordered.Length);
        foreach (var item in ordered)
        {
            var placed = false;
            for (var i = 0; i < grids.Length && !placed; i++)
            {
                var grid = container.Grids[i];
                if (counts[i] >= grid.MaxItems || !filters.Accepts(grid.Filter, item.Template)) continue;
                if (!grids[i].TryFind(item.Width, item.Height, rotate, bottomUp, i == 0 ? freeRows : 0, out var x, out var y, out var rotated)) continue;
                grids[i].Occupy(x, y, rotated ? item.Height : item.Width, rotated ? item.Width : item.Height);
                counts[i]++;
                result.Add(item, new Placement(container, i, x, y, rotated));
                placed = true;
            }

            if (!placed) return null;
        }

        return result;
    }
}
