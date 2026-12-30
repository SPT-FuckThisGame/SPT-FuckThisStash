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
            var items = grid.ItemCollection.ItemsList;
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var size = item.CalculateCellSize();
                var footprint = size.X * size.Y;
                occupied += footprint;
                if (!Containers.HasGrids(item) || Containers.IsFolded(item)) continue;
                nestedCells += footprint;
                nested = nested.Plus(Measure((CompoundItem)item, countsNestedAsUsed));
            }
        }

        return Capacity.Combine(cells, occupied, nestedCells, nested, countsNestedAsUsed);
    }
}
