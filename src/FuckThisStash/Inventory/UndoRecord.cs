using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>Applies moves in the game and tells whether that worked.</summary>
internal delegate Task<bool> SendMoves(IReadOnlyList<PlannedMove> moves);

/// <summary>What one run did, so that it can be taken back in reverse order.</summary>
internal sealed class UndoRecord
{
    private readonly List<Func<SendMoves, Task<bool>>> _steps = new();

    /// <summary>Where the run left every item it moved.</summary>
    private readonly Dictionary<Item, ItemAddress> _final = new();

    /// <summary>The grid cells every moved item had before the run.</summary>
    private readonly Dictionary<Item, (GridItemAddress Address, IntRect Cells)> _original = new();

    private readonly List<Item> _opened = new();

    /// <summary>Gear that <see cref="RunAsync"/> could not put back on.</summary>
    internal int LeftBehind { get; private set; }

    internal bool IsEmpty => _steps.Count == 0;

    /// <summary>Remembers the current positions of the items in <paramref name="moves"/>. Has to be called before they move.</summary>
    /// <returns>An action to call once the moves are applied.</returns>
    internal Action PrepareLayout(InventoryController controller, IReadOnlyList<PlannedMove> moves)
    {
        var origins = moves.Select(move => new PlannedMove(move.Item, move.Item.CurrentAddress)).ToArray();
        var worn = origins.Where(origin => IsWorn(origin.To)).ToArray();
        // Parts go back on their gun before the gun returns to its cells, and a container has to be in place before its contents.
        var previous = origins.Where(origin => !IsWorn(origin.To)).OrderBy(origin => origin.To is SlotItemAddress ? -1 : Depth(origin.To)).ToArray();
        var cells = origins.Where(origin => origin.To is GridItemAddress).Select(origin => (origin.Item, Address: (GridItemAddress)origin.To))
            .Select(origin => (origin.Item, origin.Address, Cells: CellsOf(origin.Item, origin.Address.LocationInGrid))).ToArray();
        return () =>
        {
            foreach (var (item, address, rect) in cells)
            {
                if (!_original.ContainsKey(item)) _original.Add(item, (address, rect));
            }

            _steps.Add(async send =>
            {
                await WearAsync(controller, worn);
                return previous.Length == 0 || await send(previous);
            });
            foreach (var move in moves) _final[move.Item] = move.To;
        };
    }

    internal void AddOpened(InventoryController controller, IReadOnlyCollection<Item> packs)
    {
        _opened.AddRange(packs);
        _steps.Add(async _ => await ItemFolder.FoldAsync(controller, packs) == packs.Count);
    }

    /// <summary>Whether everything still lies where the run put it.</summary>
    internal bool IsCurrent()
    {
        return _final.All(pair => pair.Value.Equals(pair.Key.CurrentAddress)) && _opened.All(pack => !Containers.IsFolded(pack));
    }

    /// <summary>Whether something that the run didn't move now lies where one of its items has to return to.</summary>
    internal bool IsBlocked()
    {
        foreach (var target in _original.Values.GroupBy(original => original.Address.Grid))
        {
            foreach (var pair in target.Key.ItemCollection)
            {
                if (_final.ContainsKey(pair.Key)) continue;
                var occupied = CellsOf(pair.Key, pair.Value);
                if (target.Any(original => Overlap(original.Cells, occupied))) return true;
            }
        }

        return false;
    }

    /// <summary>Takes the run back, last step first.</summary>
    internal async Task<bool> RunAsync(SendMoves send)
    {
        for (var i = _steps.Count - 1; i >= 0; i--)
        {
            if (!await _steps[i](send)) return false;
        }

        return true;
    }

    /// <summary>
    /// Puts gear back on, one item at a time: the batch request can only place items in grids. What the game refuses,
    /// such as an incomplete weapon, stays in the stash and doesn't keep the rest from returning.
    /// </summary>
    private async Task WearAsync(InventoryController controller, IReadOnlyList<PlannedMove> gear)
    {
        foreach (var origin in gear)
        {
            if (!await Transactions.TryRunAsync(controller, ItemManipulator.Move(origin.Item, origin.To, controller, simulate: true))) LeftBehind++;
        }
    }

    private static bool IsWorn(ItemAddress address) => address is SlotItemAddress && address.Container.ParentItem is InventoryEquipment;

    private static int Depth(ItemAddress address)
    {
        var depth = 0;
        foreach (var _ in address.Container.ParentItem.GetAllParentItems()) depth++;
        return depth;
    }

    private static IntRect CellsOf(Item item, LocationInGrid location)
    {
        var size = item.CalculateRotatedSize(location.r);
        return new IntRect(location.x, location.y, size.X, size.Y);
    }

    private static bool Overlap(IntRect a, IntRect b)
    {
        return a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
    }
}
