using System;
using System.Collections.Generic;
using System.Linq;

namespace FuckThisStash.Planning;

/// <summary>
/// Checks a finished plan against the snapshot. Shares no code with the planner, because the server stores whatever
/// it is sent.
/// </summary>
internal static class PlanValidator
{
    /// <returns>The first problem found, or null when the plan is valid.</returns>
    internal static string FindProblem(StashSnapshot stash, IReadOnlyCollection<KeyValuePair<ItemSnapshot, Placement>> moves)
    {
        var final = stash.Items.ToDictionary(item => item, item => item.Position);
        var moved = new HashSet<ItemSnapshot>();
        foreach (var move in moves)
        {
            if (!final.ContainsKey(move.Key)) return $"{Name(move.Key)} is not in the stash";
            if (!moved.Add(move.Key)) return $"{Name(move.Key)} is moved twice";
            if (!move.Key.CanMove) return $"{Name(move.Key)} is pinned or locked";
            if (!move.Value.Container.IsContainer || move.Value.Container.IsFolded) return $"{Name(move.Value.Container)} can't hold items";
            final[move.Key] = move.Value;
        }

        return FindLoop(stash, final) ?? FindLockedAncestor(stash, final, moved) ?? FindCollision(stash, final, moved) ??
               FindNestingProblem(stash, final);
    }

    private static string FindLoop(StashSnapshot stash, Dictionary<ItemSnapshot, Placement> final)
    {
        foreach (var item in stash.Items)
        {
            var steps = 0;
            for (var parent = final[item].Container; IsNested(stash, parent); parent = final[parent].Container)
            {
                if (parent == item || ++steps > stash.Items.Count) return $"{Name(item)} would be inside itself";
            }
        }

        return null;
    }

    private static string FindLockedAncestor(StashSnapshot stash, Dictionary<ItemSnapshot, Placement> final, HashSet<ItemSnapshot> moved)
    {
        foreach (var item in moved)
        {
            foreach (var parent in new[] { item.Position.Container, final[item].Container })
            {
                for (var container = parent; IsNested(stash, container); container = container.Position.Container)
                {
                    if (container.Pin == PinState.Locked) return $"{Name(item)} would be moved into or out of locked {Name(container)}";
                }
            }
        }

        return null;
    }

    /// <summary>Checks bounds, overlaps, filters and item counts of every grid that receives an item.</summary>
    private static string FindCollision(StashSnapshot stash, Dictionary<ItemSnapshot, Placement> final, HashSet<ItemSnapshot> moved)
    {
        var receiving = new HashSet<(ItemSnapshot, int)>(moved.Select(item => (final[item].Container, final[item].Grid)));
        foreach (var group in stash.Items.GroupBy(item => (final[item].Container, final[item].Grid)).Where(group => receiving.Contains(group.Key)))
        {
            var grid = group.Key.Container.Grids[group.Key.Grid];
            var cells = new ItemSnapshot[grid.Width, grid.Height];
            if (group.Count() > grid.MaxItems) return $"{Name(group.Key.Container)} would hold too many items";
            foreach (var item in group)
            {
                if (moved.Contains(item) && !stash.Filters.Accepts(grid.Filter, item.Template))
                {
                    return $"{Name(group.Key.Container)} does not take {Name(item)}";
                }

                var at = final[item];
                var width = at.Rotated ? item.Height : item.Width;
                var height = at.Rotated ? item.Width : item.Height;
                if (at.X < 0 || at.Y < 0 || at.X + width > grid.Width || at.Y + height > grid.Height) return $"{Name(item)} would lie outside {Name(group.Key.Container)}";
                for (var x = at.X; x < at.X + width; x++)
                {
                    for (var y = at.Y; y < at.Y + height; y++)
                    {
                        if (cells[x, y] != null) return $"{Name(item)} would overlap {Name(cells[x, y])}";
                        cells[x, y] = item;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Checks inherited exclusions and nested backpacks wherever a plan puts an item below a new container. Nesting that
    /// already exists is left alone: mods and older game versions leave combinations behind that today's filters refuse.
    /// </summary>
    private static string FindNestingProblem(StashSnapshot stash, Dictionary<ItemSnapshot, Placement> final)
    {
        foreach (var item in stash.Items)
        {
            var previous = new HashSet<ItemSnapshot>();
            for (var container = item.Position.Container; IsNested(stash, container); container = container.Position.Container) previous.Add(container);

            var hasNewOuterContainer = false;
            var backpacks = item.IsBackpack ? 1 : 0;
            for (var at = final[item]; IsNested(stash, at.Container); at = final[at.Container])
            {
                if (at.Container.IsBackpack) backpacks++;
                if (previous.Contains(at.Container)) continue;
                hasNewOuterContainer = true;
                if (stash.Filters.Excludes(at.Container.Grids[at.Grid].Filter, item.Template)) return $"{Name(at.Container)} does not allow {Name(item)} inside it";
            }

            if (hasNewOuterContainer && item.IsBackpack && stash.MaxNestedBackpacks > 0 && backpacks > stash.MaxNestedBackpacks)
            {
                return $"{Name(item)} would be nested too deep";
            }
        }

        return null;
    }

    /// <summary>False for the stash itself and for items that stay outside of it.</summary>
    private static bool IsNested(StashSnapshot stash, ItemSnapshot container) => container != null && container != stash.Root;

    private static string Name(ItemSnapshot item) => $"{item.TemplateId} ({item.Id})";
}
