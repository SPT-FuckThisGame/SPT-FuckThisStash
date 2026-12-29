using System;
using System.Collections.Generic;

namespace FuckThisStash.Planning;

/// <summary>The stash and everything lying in grids below it, detached from the game's objects.</summary>
internal sealed class StashSnapshot
{
    /// <param name="incoming">Items without a position that are to be placed in the stash. They must not hold anything.</param>
    internal StashSnapshot(ItemSnapshot root, FilterTable filters, int maxNestedBackpacks, IReadOnlyList<ItemSnapshot> incoming = null)
    {
        Root = root;
        Filters = filters;
        MaxNestedBackpacks = maxNestedBackpacks;
        root.Index = -1;
        Collect(root);
        Incoming = incoming ?? Array.Empty<ItemSnapshot>();
        foreach (var item in Incoming)
        {
            item.Index = Items.Count;
            Items.Add(item);
        }
    }

    internal ItemSnapshot Root { get; }

    /// <summary>Items that are not in the stash yet. Their position has no container.</summary>
    internal IReadOnlyList<ItemSnapshot> Incoming { get; }

    /// <summary>All items below <see cref="Root"/>, a container always before its contents, then <see cref="Incoming"/>.</summary>
    internal List<ItemSnapshot> Items { get; } = new();

    internal FilterTable Filters { get; }

    /// <summary>The game's limit of backpacks in one nesting chain; zero or less means no limit.</summary>
    internal int MaxNestedBackpacks { get; }

    private void Collect(ItemSnapshot container)
    {
        foreach (var child in container.Children)
        {
            child.Index = Items.Count;
            Items.Add(child);
            Collect(child);
        }
    }
}
