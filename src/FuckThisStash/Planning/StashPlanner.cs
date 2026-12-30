using System;
using System.Collections.Generic;
using System.Linq;

namespace FuckThisStash.Planning;

/// <summary>Plans both actions: sorting one container and organizing the whole stash.</summary>
internal static class StashPlanner
{
    /// <summary>Rounds of leaving items where they are because the stash has no room for them.</summary>
    private const int MaxStuckRounds = 10;

    /// <summary>Times a plan is used as the start of another one while that still improves it.</summary>
    private const int MaxPolishRounds = 4;

    /// <summary>Greedy filling depends on where it starts and what goes first. No combination wins on every stash.</summary>
    private static readonly (StartingPoint Start, IComparer<ItemSnapshot> FillOrder)[] Attempts =
    {
        (StartingPoint.CurrentContents, ItemOrder.BulkyFirst),
        (StartingPoint.NestedContainers, ItemOrder.BulkyFirst),
        (StartingPoint.NestedContainers, ItemOrder.ContainersLast),
        (StartingPoint.Empty, ItemOrder.BulkyFirst),
        (StartingPoint.Empty, ItemOrder.ContainersLast)
    };

    /// <summary>Sorts the direct contents of <paramref name="container"/>.</summary>
    /// <param name="isStash">Whether the container is the stash itself, the only one with free rows.</param>
    /// <returns>The items to move, or null when they don't fit in any order.</returns>
    internal static IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> PlanSort(StashSnapshot stash, ItemSnapshot container, SortSettings settings, bool isStash)
    {
        var isMovable = container.Children.ToLookup(item => item.CanMove);
        var arranged = GridLayout.TryArrange(container, isMovable[true].ToArray(), isMovable[false].ToArray(), stash.Filters, settings, isStash ? settings.FreeRows : 0);
        return arranged?.Where(pair => !pair.Value.Equals(pair.Key.Position)).ToArray();
    }

    /// <summary>Sorts the loose stash and all managed containers by their rules.</summary>
    /// <returns>The best plan found, which never scores below the current layout, or null when even the loose stash can't be sorted.</returns>
    internal static StashPlan PlanOrganize(StashSnapshot stash, SortSettings settings)
    {
        var containers = FindManagedContainers(stash);
        var movable = FindMovableItems(stash, containers);
        var types = new ContainerTypes(stash, containers);
        var before = Score(stash, containers, types, item => item.Position.Container);

        var best = Unassigned(stash, movable, settings);
        var bestScore = before;
        var current = stash.Items.Select(item => item.Position).ToArray();
        foreach (var (start, fillOrder) in Attempts) TryImprove(Assign(stash, containers, types, movable, settings, start, current, fillOrder, MaxStuckRounds));

        // Without this, clicking Organize again would find a slightly better plan and move everything once more.
        for (var round = 0; round < MaxPolishRounds && best != null; round++)
        {
            var isBetter = false;
            foreach (var (start, fillOrder) in Attempts)
            {
                if (start != StartingPoint.Empty) isBetter |= TryImprove(Assign(stash, containers, types, movable, settings, start, best, fillOrder, 1));
            }

            if (!isBetter) break;
        }

        if (best == null) return null;
        SortUnchangedContainers(stash, containers, settings, best);
        return new StashPlan
        {
            Moves = CollectMoves(stash, best),
            Before = before,
            After = bestScore,
            Unresolved = stash.Items.Where(item => IsViolating(containers, item, best[item.Index].Container))
                .Concat(FindSets(stash, containers, item => best[item.Index].Container).SelectMany(FindSurplus)).ToArray()
        };

        bool TryImprove(Placement[] candidate)
        {
            if (candidate == null) return false;
            var score = Score(stash, containers, types, item => candidate[item.Index].Container);
            if (best != null && score.CompareTo(bestScore) <= 0) return false;
            best = candidate;
            bestScore = score;
            return true;
        }
    }

    #region Scope

    /// <summary>Managed containers that can hold items and whose contents aren't locked.</summary>
    internal static HashSet<ItemSnapshot> FindManagedContainers(StashSnapshot stash)
    {
        var result = new HashSet<ItemSnapshot>();
        var locked = new HashSet<ItemSnapshot>();
        foreach (var item in stash.Items)
        {
            if (item.IsContentLocked || locked.Contains(item.Position.Container))
            {
                locked.Add(item);
                continue;
            }

            if (item.Settings != null && item.IsContainer && !item.IsFolded && item.Grids.All(grid => grid.Width <= PackingGrid.MaxWidth))
            {
                result.Add(item);
            }
        }

        return result;
    }

    private static List<ItemSnapshot> FindMovableItems(StashSnapshot stash, HashSet<ItemSnapshot> containers)
    {
        var result = new List<ItemSnapshot>();
        foreach (var item in stash.Items)
        {
            if (!item.CanMove) continue;
            if (item.Position.Container == stash.Root || containers.Contains(item.Position.Container)) result.Add(item);
        }

        return result;
    }

    #endregion

    #region Candidates

    /// <summary>The current distribution with only the loose stash laid out again.</summary>
    private static Placement[] Unassigned(StashSnapshot stash, List<ItemSnapshot> movable, SortSettings settings)
    {
        var result = stash.Items.Select(item => item.Position).ToArray();
        var loose = movable.Where(item => item.Position.Container == stash.Root).ToArray();
        return TryLayOutStash(stash, loose, settings, result) ? result : null;
    }

    private static Placement[] Assign(StashSnapshot stash, HashSet<ItemSnapshot> containers, ContainerTypes types, List<ItemSnapshot> movable,
        SortSettings settings, StartingPoint start, Placement[] contents, IComparer<ItemSnapshot> fillOrder, int rounds)
    {
        var stuck = new HashSet<ItemSnapshot>();
        for (var round = 0; round < rounds; round++)
        {
            var assignment = new Assignment(stash, movable, containers, types, stuck, start, contents, fillOrder);
            assignment.Run();

            var result = stash.Items.Select(item => item.Position).ToArray();
            if (TryLayOutStash(stash, assignment.Loose, settings, result))
            {
                foreach (var state in assignment.Containers) LayOutContainer(stash, assignment, state, settings, result);
                return result;
            }

            if (!LeaveOverflowBehind(stash, assignment.Loose, stuck, round)) return null;
        }

        return null;
    }

    /// <summary>
    /// Picks stored items that must stay in their container because the stash can't take them all: first those the
    /// rules allow there anyway, then the largest, so that few items end up in the wrong place.
    /// </summary>
    private static bool LeaveOverflowBehind(StashSnapshot stash, IReadOnlyCollection<ItemSnapshot> loose, HashSet<ItemSnapshot> stuck, int round)
    {
        var capacity = stash.Root.Grids[0].Cells - stash.Root.Children.Where(item => !item.CanMove).Sum(item => item.Cells);
        // A completely full grid rarely works out, so every round asks for a little more room.
        var overflow = loose.Sum(item => item.Cells) - capacity + capacity * round / 50;
        var candidates = loose.Where(item => item.Position.Container != stash.Root)
            .OrderBy(item => item.Position.Container.Settings.IsViolatedBy(item)).ThenBy(item => item, ItemOrder.BulkyFirst);
        var added = false;
        foreach (var item in candidates.ToArray())
        {
            if (added && overflow <= 0) break;
            stuck.Add(item);
            overflow -= item.Cells;
            added = true;
        }

        return added;
    }

    private static bool TryLayOutStash(StashSnapshot stash, IReadOnlyCollection<ItemSnapshot> loose, SortSettings settings, Placement[] result)
    {
        var fixedItems = stash.Root.Children.Where(item => !item.CanMove).ToArray();
        var arranged = GridLayout.TryArrange(stash.Root, loose, fixedItems, stash.Filters, settings, settings.FreeRows);
        if (arranged == null) return false;
        foreach (var pair in arranged) result[pair.Key.Index] = pair.Value;
        return true;
    }

    /// <summary>Sorts a container whose contents changed. <see cref="SortUnchangedContainers"/> does the others once the plan is chosen.</summary>
    private static void LayOutContainer(StashSnapshot stash, Assignment assignment, ContainerState state, SortSettings settings, Placement[] result)
    {
        if (state.Items.Count + state.Fixed.Count == state.Container.Children.Count &&
            state.Items.All(item => item.Position.Container == state.Container)) return;

        var arranged = GridLayout.TryArrange(state.Container, state.Items, state.Fixed, stash.Filters, settings, freeRows: 0);
        foreach (var item in state.Items)
        {
            result[item.Index] = arranged != null ? arranged[item] : assignment.PlacementOf(item);
        }
    }

    /// <summary>Sorts the managed containers that neither lose nor get an item. Where the order doesn't fit, everything stays in place.</summary>
    private static void SortUnchangedContainers(StashSnapshot stash, HashSet<ItemSnapshot> containers, SortSettings settings, Placement[] result)
    {
        var unchanged = new HashSet<ItemSnapshot>(containers);
        foreach (var item in stash.Items)
        {
            var target = result[item.Index].Container;
            if (target == item.Position.Container) continue;
            unchanged.Remove(item.Position.Container);
            unchanged.Remove(target);
        }

        foreach (var container in unchanged)
        {
            var isMovable = container.Children.ToLookup(item => item.CanMove);
            var arranged = GridLayout.TryArrange(container, isMovable[true].ToArray(), isMovable[false].ToArray(), stash.Filters, settings, freeRows: 0);
            if (arranged == null) continue;
            foreach (var pair in arranged) result[pair.Key.Index] = pair.Value;
        }
    }

    #endregion

    #region Result

    private static PlanScore Score(StashSnapshot stash, HashSet<ItemSnapshot> containers, ContainerTypes types, Func<ItemSnapshot, ItemSnapshot> containerOf)
    {
        int violating = 0, loose = 0, bulky = 0, priority = 0, special = 0, nested = 0;
        var storageWeight = 0L;
        var usedCells = new Dictionary<ItemSnapshot, long>();
        var places = new HashSet<(int Template, ItemSnapshot Container)>();
        foreach (var item in stash.Items)
        {
            var container = containerOf(item);
            if (container == stash.Root)
            {
                loose += item.Cells;
                if (item.IsBulky) bulky++;
            }
            else if (containers.Contains(container))
            {
                priority += item.Cells * (int)container.Settings.Priority;
                special += item.Cells * types.SpecialtyOf(container);
                storageWeight += (long)item.Cells * container.StorageCells;
                usedCells.TryGetValue(container, out var used);
                usedCells[container] = used + item.Cells;
                if (containerOf(container) != stash.Root) nested += item.Cells;
                if (IsViolating(containers, item, container)) violating += item.Cells;
            }
            else
            {
                continue;
            }

            places.Add((item.Template, container));
        }

        var setItems = 0;
        foreach (var copies in FindSets(stash, containers, containerOf))
        {
            setItems++;
            violating += FindSurplus(copies).Sum(item => item.Cells);
        }

        return new PlanScore(violating, setItems, loose, bulky, priority, special, nested, storageWeight, usedCells.Values.Sum(used => used * used), places.Count);
    }

    /// <summary>The copies of every item in the containers that hold one of each, without those that break another rule.</summary>
    private static IEnumerable<IGrouping<(ItemSnapshot Container, int Template), ItemSnapshot>> FindSets(StashSnapshot stash, HashSet<ItemSnapshot> containers,
        Func<ItemSnapshot, ItemSnapshot> containerOf)
    {
        return stash.Items.Where(item => containers.Contains(containerOf(item)) && containerOf(item).Settings.OneOfEach && !containerOf(item).Settings.IsViolatedBy(item))
            .GroupBy(item => (containerOf(item), item.Template));
    }

    /// <summary>The copies that should be elsewhere. Pinned and locked ones stay, so they are the ones to keep.</summary>
    private static IEnumerable<ItemSnapshot> FindSurplus(IEnumerable<ItemSnapshot> copies)
    {
        return copies.OrderBy(item => item.CanMove).Skip(1).Where(item => item.CanMove);
    }

    private static bool IsViolating(HashSet<ItemSnapshot> containers, ItemSnapshot item, ItemSnapshot container)
    {
        // Pinned and locked items stay by the user's own choice, so they don't count against a plan.
        return item.CanMove && containers.Contains(container) && container.Settings.IsViolatedBy(item);
    }

    private static List<KeyValuePair<ItemSnapshot, Placement>> CollectMoves(StashSnapshot stash, Placement[] result)
    {
        var moves = new List<(int Depth, KeyValuePair<ItemSnapshot, Placement> Move)>();
        foreach (var item in stash.Items)
        {
            var placement = result[item.Index];
            if (placement.Equals(item.Position)) continue;
            var depth = 0;
            for (var parent = placement.Container; parent != stash.Root; parent = result[parent.Index].Container) depth++;
            moves.Add((depth, new KeyValuePair<ItemSnapshot, Placement>(item, placement)));
        }

        return moves.OrderBy(move => move.Depth).Select(move => move.Move).ToList();
    }

    #endregion
}
