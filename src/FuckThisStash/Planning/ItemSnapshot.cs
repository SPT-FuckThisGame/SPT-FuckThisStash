using System;
using System.Collections.Generic;

namespace FuckThisStash.Planning;

/// <summary>Everything the planner needs to know about one item that lies in a grid, or about the stash itself.</summary>
internal sealed class ItemSnapshot
{
    internal string Id { get; init; }

    /// <summary>Position in <see cref="StashSnapshot.Items"/>.</summary>
    internal int Index { get; set; }

    /// <summary>Column in the snapshot's <see cref="FilterTable"/>.</summary>
    internal int Template { get; init; }

    internal string TemplateId { get; init; }

    /// <summary>Unrotated width in cells, in the current fold state.</summary>
    internal int Width { get; init; }

    /// <summary>Unrotated height in cells, in the current fold state.</summary>
    internal int Height { get; init; }

    internal bool IsFir { get; init; }

    /// <summary>Rank of the item's type in the configured type order.</summary>
    internal int TypeRank { get; init; }

    internal float Weight { get; init; }

    internal double Value { get; init; }

    internal bool IsBackpack { get; init; }

    /// <summary>A folded container cannot hold anything until it is unfolded.</summary>
    internal bool IsFolded { get; init; }

    internal PinState Pin { get; init; }

    /// <summary>The game refuses to move a container while something inside it is locked.</summary>
    internal bool HasLockedContent { get; init; }

    internal GridSnapshot[] Grids { get; init; } = Array.Empty<GridSnapshot>();

    /// <summary>Rules of this container, or null when it is unmanaged.</summary>
    internal ContainerSettings Settings { get; init; }

    /// <summary>Where the item is now. The container is null for the stash and for incoming items.</summary>
    internal Placement Position { get; set; }

    internal List<ItemSnapshot> Children { get; } = new();

    internal int Cells => Width * Height;

    internal bool IsBulky => Cells > 1;

    internal bool IsContainer => Grids.Length > 0;

    internal bool CanMove => Pin == PinState.Free && !HasLockedContent;

    /// <summary>Whether everything inside has to stay as it is, at any depth.</summary>
    internal bool IsContentLocked => Pin == PinState.Locked && Settings is not { ManageWhenLocked: true };

    internal int StorageCells
    {
        get
        {
            var cells = 0;
            foreach (var grid in Grids) cells += grid.Cells;
            return cells;
        }
    }
}
