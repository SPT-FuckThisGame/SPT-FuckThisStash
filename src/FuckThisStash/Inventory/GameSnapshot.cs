using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using FuckThisStash.Planning;

namespace FuckThisStash.Inventory;

/// <summary>A <see cref="StashSnapshot"/> together with the game objects it was taken from.</summary>
internal sealed class GameSnapshot
{
    private readonly Item[] _items;

    internal GameSnapshot(CompoundItem root, StashSnapshot stash, Item[] items)
    {
        Root = root;
        Stash = stash;
        _items = items;
    }

    internal CompoundItem Root { get; }

    internal StashSnapshot Stash { get; }

    internal Item ItemOf(ItemSnapshot item) => item == Stash.Root ? Root : _items[item.Index];

    internal ItemSnapshot SnapshotOf(Item item) => Stash.Items[Array.IndexOf(_items, item)];

    /// <summary>Whether every item still lies where it did, and nothing was added.</summary>
    internal bool IsCurrent()
    {
        foreach (var item in Stash.Items)
        {
            // Incoming items are planned and moved without a pause in between, so they can't have changed.
            if (item.Position.Container == null) continue;
            var container = (CompoundItem)ItemOf(item.Position.Container);
            var location = container.Grids[item.Position.Grid].GetItemLocation(_items[item.Index]);
            if (location == null || location.x != item.Position.X || location.y != item.Position.Y ||
                location.r == ItemRotation.Vertical != item.Position.Rotated) return false;
        }

        return HasSameCounts(Stash.Root);
    }

    internal List<PlannedMove> ToGameMoves(IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> moves)
    {
        var result = new List<PlannedMove>(moves.Count);
        foreach (var move in moves)
        {
            var at = move.Value;
            var grid = ((CompoundItem)ItemOf(at.Container)).Grids[at.Grid];
            result.Add(new PlannedMove(ItemOf(move.Key),
                grid.CreateItemAddress(new LocationInGrid(at.X, at.Y, at.Rotated ? ItemRotation.Vertical : ItemRotation.Horizontal))));
        }

        return result;
    }

    private bool HasSameCounts(ItemSnapshot container)
    {
        var count = 0;
        foreach (var grid in ((CompoundItem)ItemOf(container)).Grids) count += grid.ItemCollection.Count;
        if (count != container.Children.Count) return false;
        foreach (var child in container.Children)
        {
            if (child.IsContainer && child.Children.Count > 0 && !HasSameCounts(child)) return false;
        }

        return true;
    }
}
