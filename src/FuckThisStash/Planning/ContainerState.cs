using System.Collections.Generic;

namespace FuckThisStash.Planning;

/// <summary>Contents of one managed container while a plan is being built.</summary>
internal sealed class ContainerState
{
    private readonly PackingGrid[] _grids;
    private readonly int[] _counts;

    /// <summary>Per grid, the footprints that did not fit since something was last removed.</summary>
    private readonly HashSet<int>[] _failed;

    internal ContainerState(ItemSnapshot container)
    {
        Container = container;
        _grids = new PackingGrid[container.Grids.Length];
        _counts = new int[_grids.Length];
        _failed = new HashSet<int>[_grids.Length];
        for (var i = 0; i < _grids.Length; i++)
        {
            _grids[i] = new PackingGrid(container.Grids[i].Width, container.Grids[i].Height);
            _failed[i] = new HashSet<int>();
        }
    }

    internal ItemSnapshot Container { get; }

    internal ContainerSettings Settings => Container.Settings;

    /// <summary>Items that must keep their exact cells.</summary>
    internal List<ItemSnapshot> Fixed { get; } = new();

    /// <summary>Items that must stay in this container but may shift.</summary>
    internal HashSet<ItemSnapshot> Anchored { get; } = new();

    /// <summary>Everything inside except <see cref="Fixed"/>.</summary>
    internal List<ItemSnapshot> Items { get; } = new();

    internal int GridCount => _grids.Length;

    internal int FreeCells
    {
        get
        {
            var cells = 0;
            foreach (var grid in _grids) cells += grid.FreeCells;
            return cells;
        }
    }

    internal bool IsFull(int grid, int cells)
    {
        return _grids[grid].FreeCells < cells || _counts[grid] >= Container.Grids[grid].MaxItems;
    }

    internal bool TryFind(ItemSnapshot item, int grid, out Placement placement)
    {
        placement = default;
        if (IsFull(grid, item.Cells) || _failed[grid].Contains(Footprint(item))) return false;
        if (!_grids[grid].TryFind(item.Width, item.Height, rotate: true, bottomUp: false, skippedRows: 0, out var x, out var y, out var rotated))
        {
            _failed[grid].Add(Footprint(item));
            return false;
        }

        placement = new Placement(Container, grid, x, y, rotated);
        return true;
    }

    /// <summary>Whether the cells are free, for putting an item back where it was.</summary>
    internal bool IsFree(ItemSnapshot item, Placement placement)
    {
        return !IsFull(placement.Grid, item.Cells) &&
               _grids[placement.Grid].IsFree(placement.X, placement.Y, Width(item, placement), Height(item, placement));
    }

    internal void Add(ItemSnapshot item, Placement placement)
    {
        _grids[placement.Grid].Occupy(placement.X, placement.Y, Width(item, placement), Height(item, placement));
        _counts[placement.Grid]++;
    }

    internal void Remove(ItemSnapshot item, Placement placement)
    {
        _grids[placement.Grid].Release(placement.X, placement.Y, Width(item, placement), Height(item, placement));
        _counts[placement.Grid]--;
        _failed[placement.Grid].Clear();
    }

    private static int Width(ItemSnapshot item, Placement placement) => placement.Rotated ? item.Height : item.Width;

    private static int Height(ItemSnapshot item, Placement placement) => placement.Rotated ? item.Width : item.Height;

    private static int Footprint(ItemSnapshot item)
    {
        return item.Width < item.Height ? item.Width << 16 | item.Height : item.Height << 16 | item.Width;
    }
}
