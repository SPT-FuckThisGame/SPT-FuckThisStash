using EFT.InventoryLogic;
using FuckThisStash.Tiles;

namespace FuckThisStash.Inventory;

/// <summary>Counts the cells of containers.</summary>
internal static class CapacityReader
{
    /// <summary>Counts the container and everything nested in it. Folded containers take cells but offer none.</summary>
    internal static Capacity Measure(CompoundItem container, bool countsNestedAsUsed)
    {
        var cells = 0;
        var occupied = 0;
        var nestedCells = 0;
        var nested = default(Capacity);
        foreach (var grid in container.Grids)
        {
            cells += grid.GridWidth * grid.GridHeight;
            foreach (var pair in grid.ItemCollection)
            {
                var size = pair.Key.CalculateCellSize();
                var footprint = size.X * size.Y;
                occupied += footprint;
                if (!Containers.HasGrids(pair.Key) || Containers.IsFolded(pair.Key)) continue;
                nestedCells += footprint;
                nested = nested.Plus(Measure((CompoundItem)pair.Key, countsNestedAsUsed));
            }
        }

        return Capacity.Combine(cells, occupied, nestedCells, nested, countsNestedAsUsed);
    }
}
