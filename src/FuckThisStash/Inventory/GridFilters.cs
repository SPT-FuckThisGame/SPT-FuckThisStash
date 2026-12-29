using EFT;
using EFT.InventoryLogic;

namespace FuckThisStash.Inventory;

/// <summary>
/// The game's grid filters for an item by itself. The game's own check also refuses a container because of what is
/// inside it, so it can't tell whether an item type is accepted.
/// </summary>
internal static class GridFilters
{
    internal static bool Accepts(ItemFilter[] filters, Item item)
    {
        if (filters == null) return true;
        foreach (var filter in filters)
        {
            if (!ItemFilter.CheckItem(item, filter.Filter)) return false;
        }

        return !Excludes(filters, item);
    }

    internal static bool Excludes(ItemFilter[] filters, Item item)
    {
        if (filters == null) return false;
        foreach (var filter in filters)
        {
            if (filter.ExcludedFilter is { Length: > 0 } && ItemFilter.CheckItem(item, filter.ExcludedFilter)) return true;
        }

        return false;
    }

    /// <summary>Whether any grid of the container takes items of this template.</summary>
    internal static bool Accepts(CompoundItem container, ItemTemplate template)
    {
        foreach (var grid in container.Grids)
        {
            if (Accepts(grid.Filters, template)) return true;
        }

        return false;
    }

    private static bool Accepts(ItemFilter[] filters, ItemTemplate template)
    {
        if (filters == null) return true;
        foreach (var filter in filters)
        {
            if (!Matches(filter.Filter, template) || (filter.ExcludedFilter != null && Matches(filter.ExcludedFilter, template))) return false;
        }

        return true;
    }

    private static bool Matches(MongoID[] nodes, ItemTemplate template)
    {
        foreach (var node in nodes)
        {
            for (var current = template; current != null; current = current.Parent)
            {
                if (current._id == node) return true;
            }
        }

        return false;
    }
}
