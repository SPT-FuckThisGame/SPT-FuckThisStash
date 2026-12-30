using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using FuckThisStash.Planning;

namespace FuckThisStash.Inventory;

/// <summary>Reads the game's inventory into plain data for the planner. Main thread only.</summary>
internal sealed class SnapshotBuilder
{
    private readonly Dictionary<string, int> _templates = new();
    private readonly List<Item> _examples = new();
    private readonly Dictionary<(string Template, int Grid), int> _filters = new();
    private readonly List<Grid> _filterGrids = new();
    private readonly List<Item> _items = new();
    private readonly Func<Item, int> _rankOf;
    private readonly Func<Item, double> _valueOf;
    private readonly Func<CompoundItem, IReadOnlyList<Item>, ContainerSettings> _settingsOf;
    private readonly IReadOnlyDictionary<Item, bool> _foldStates;
    private readonly IReadOnlyDictionary<Item, IntVec2> _sizes;

    /// <param name="rankOf">Rank of an item's type in the sort order.</param>
    /// <param name="valueOf">Trader value, or null when the sort order doesn't use it.</param>
    /// <param name="settingsOf">Rules of a container for the given template examples, or null for unmanaged containers.</param>
    /// <param name="foldStates">Containers to describe as folded or open, whatever they are at the moment.</param>
    /// <param name="sizes">Unrotated sizes to use for items that are about to change.</param>
    private SnapshotBuilder(Func<Item, int> rankOf, Func<Item, double> valueOf,
        Func<CompoundItem, IReadOnlyList<Item>, ContainerSettings> settingsOf, IReadOnlyDictionary<Item, bool> foldStates,
        IReadOnlyDictionary<Item, IntVec2> sizes)
    {
        _sizes = sizes;
        _foldStates = foldStates;
        _rankOf = rankOf;
        _valueOf = valueOf;
        _settingsOf = settingsOf;
    }

    /// <summary>Snapshot of <paramref name="root"/> and everything in grids below it.</summary>
    /// <param name="sizes">Unrotated sizes to use for items that are about to change.</param>
    /// <param name="incoming">Items from elsewhere that are to be placed below <paramref name="root"/>.</param>
    internal static GameSnapshot BuildAll(CompoundItem root, Func<Item, int> rankOf, Func<Item, double> valueOf,
        Func<CompoundItem, IReadOnlyList<Item>, ContainerSettings> settingsOf, IReadOnlyDictionary<Item, bool> foldStates = null,
        IReadOnlyList<Item> incoming = null, IReadOnlyDictionary<Item, IntVec2> sizes = null)
    {
        return new SnapshotBuilder(rankOf, valueOf, settingsOf, foldStates ?? new Dictionary<Item, bool>(), sizes ?? new Dictionary<Item, IntVec2>()).Build(root, isRecursive: true, incoming ?? Array.Empty<Item>());
    }

    /// <summary>Snapshot of the direct contents of <paramref name="root"/>, for sorting only that container.</summary>
    internal static GameSnapshot BuildSingle(CompoundItem root, Func<Item, int> rankOf, Func<Item, double> valueOf)
    {
        return new SnapshotBuilder(rankOf, valueOf, (_, _) => null, new Dictionary<Item, bool>(), new Dictionary<Item, IntVec2>()).Build(root, isRecursive: false, Array.Empty<Item>());
    }

    /// <summary>Only what <see cref="ItemOrder"/> compares, for items that are not planned.</summary>
    internal static ItemSnapshot CreateDetached(Item item)
    {
        var size = item.CalculateCellSize();
        return new ItemSnapshot
        {
            Id = item.Id,
            TemplateId = item.StringTemplateId,
            Width = size.X,
            Height = size.Y,
            TypeRank = StashActions.RankOf(item),
            Weight = item.TotalWeight,
            Grids = item is CompoundItem { Grids: { } grids } ? grids.Select(grid => new GridSnapshot(grid.GridWidth, grid.GridHeight, 0, int.MaxValue)).ToArray() : []
        };
    }

    private GameSnapshot Build(CompoundItem root, bool isRecursive, IReadOnlyList<Item> incoming)
    {
        // The rules need the complete list of templates, so all items are listed before any snapshot is created.
        CollectTemplates(root, isRecursive);
        foreach (var item in incoming) AddTemplate(item);
        var rootSnapshot = new ItemSnapshot { Id = root.Id, TemplateId = root.StringTemplateId, Grids = SnapshotGrids(root) };
        AddChildren(root, rootSnapshot, isRecursive);
        var incomingSnapshots = incoming.Select(item => CreateSnapshot(item, default)).ToArray();
        _items.AddRange(incoming);

        var filters = new FilterTable(_filterGrids.Count, _examples.Count);
        for (var filter = 0; filter < _filterGrids.Count; filter++)
        {
            var gridFilters = _filterGrids[filter].Filters;
            for (var template = 0; template < _examples.Count; template++)
            {
                filters.Set(filter, template, GridFilters.Accepts(gridFilters, _examples[template]), GridFilters.Excludes(gridFilters, _examples[template]));
            }
        }

        var maxBackpacks = Singleton<GlobalConfiguration>.Instance?.ItemsSettings?.MaxBackpackInserting ?? 0;
        var stash = new StashSnapshot(rootSnapshot, filters, (int)maxBackpacks, incomingSnapshots);

        // StashSnapshot lists a container's children right after it, which is the order AddChildren visits them in, and incoming items last.
        return new GameSnapshot(root, stash, _items.ToArray());
    }

    private void CollectTemplates(CompoundItem container, bool isRecursive)
    {
        foreach (var grid in container.Grids)
        {
            foreach (var item in grid.ItemCollection.Keys)
            {
                AddTemplate(item);
                if (isRecursive && item is CompoundItem nested) CollectTemplates(nested, true);
            }
        }
    }

    private void AddTemplate(Item item)
    {
        if (_templates.ContainsKey(item.StringTemplateId)) return;
        _templates.Add(item.StringTemplateId, _examples.Count);
        _examples.Add(item);
    }

    private void AddChildren(CompoundItem container, ItemSnapshot parent, bool isRecursive)
    {
        for (var index = 0; index < container.Grids.Length; index++)
        {
            foreach (var pair in container.Grids[index].ItemCollection)
            {
                var snapshot = CreateSnapshot(pair.Key, new Placement(parent, index, pair.Value.x, pair.Value.y, pair.Value.r == ItemRotation.Vertical));
                parent.Children.Add(snapshot);
                _items.Add(pair.Key);
                if (isRecursive && snapshot.IsContainer) AddChildren((CompoundItem)pair.Key, snapshot, true);
            }
        }
    }

    private ItemSnapshot CreateSnapshot(Item item, Placement position)
    {
        var size = item.CalculateCellSize();
        var container = item is CompoundItem { Grids: { Length: > 0 } } compound ? compound : null;
        var isClosed = container != null && Containers.IsClosed(container);
        if (_foldStates.TryGetValue(item, out var folded))
        {
            size = Containers.SizeWhen(container, folded);
            isClosed = folded;
        }

        if (_sizes.TryGetValue(item, out var newSize)) size = newSize;
        return new ItemSnapshot
        {
            Id = item.Id,
            Template = _templates[item.StringTemplateId],
            TemplateId = item.StringTemplateId,
            Width = size.X,
            Height = size.Y,
            IsFir = item.SpawnedInSession,
            TypeRank = _rankOf(item),
            Weight = item.TotalWeight,
            Value = _valueOf?.Invoke(item) ?? 0,
            IsBackpack = item is Backpack,
            IsFolded = isClosed,
            Pin = (PinState)(int)item.PinLockState,
            HasLockedContent = container != null && ItemManipulator.HasLockedContent(item, out _),
            Grids = container != null ? SnapshotGrids(container) : Array.Empty<GridSnapshot>(),
            Settings = container != null ? _settingsOf(container, _examples) : null,
            Position = position
        };
    }

    private GridSnapshot[] SnapshotGrids(CompoundItem container)
    {
        var result = new GridSnapshot[container.Grids.Length];
        for (var index = 0; index < result.Length; index++)
        {
            var grid = container.Grids[index];
            if (!_filters.TryGetValue((container.StringTemplateId, index), out var filter))
            {
                filter = _filterGrids.Count;
                _filters.Add((container.StringTemplateId, index), filter);
                _filterGrids.Add(grid);
            }

            result[index] = new GridSnapshot(grid.GridWidth, grid.GridHeight, filter, Il2CppSystem.NullableExtensions.ToNullable(grid.MaxItemsCount) ?? int.MaxValue);
        }

        return result;
    }
}
