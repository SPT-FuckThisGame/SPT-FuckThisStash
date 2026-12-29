using System;
using System.Collections.Generic;

namespace FuckThisStash.Planning;

/// <summary>Compares items by the configured criteria; ties go by template, so identical items end up side by side.</summary>
internal sealed class ItemOrder : IComparer<ItemSnapshot>
{
    /// <summary>Longest side first, then area: the order that packs tightest.</summary>
    internal static readonly IComparer<ItemSnapshot> Dense = Comparer<ItemSnapshot>.Create(CompareDense);

    /// <summary>Largest area first: the order in which items are given to containers.</summary>
    internal static readonly IComparer<ItemSnapshot> BulkyFirst = Comparer<ItemSnapshot>.Create(CompareBulkyFirst);

    /// <summary>Like <see cref="BulkyFirst"/>, but containers only get the space other items leave.</summary>
    internal static readonly IComparer<ItemSnapshot> ContainersLast = Comparer<ItemSnapshot>.Create(CompareContainersLast);

    private readonly IReadOnlyList<SortCriterion> _criteria;

    internal ItemOrder(IReadOnlyList<SortCriterion> criteria)
    {
        _criteria = criteria;
    }

    public int Compare(ItemSnapshot x, ItemSnapshot y)
    {
        foreach (var criterion in _criteria)
        {
            var result = criterion.Key switch
            {
                // StashManagementHelper ranks items without storage below every container.
                SortKey.ContainerSize => ContainerSize(x).CompareTo(ContainerSize(y)),
                SortKey.ItemSize => x.Cells.CompareTo(y.Cells),
                SortKey.ItemType => x.TypeRank.CompareTo(y.TypeRank),
                SortKey.Weight => x.Weight.CompareTo(y.Weight),
                SortKey.Value => x.Value.CompareTo(y.Value),
                _ => throw new ArgumentOutOfRangeException()
            };
            if (result != 0) return criterion.Descending ? -result : result;
        }

        return CompareIdentity(x, y);
    }

    private static int ContainerSize(ItemSnapshot item) => item.IsContainer ? item.StorageCells : -1;

    private static int CompareDense(ItemSnapshot x, ItemSnapshot y)
    {
        var result = Math.Max(y.Width, y.Height).CompareTo(Math.Max(x.Width, x.Height));
        if (result == 0) result = y.Cells.CompareTo(x.Cells);
        return result != 0 ? result : CompareIdentity(x, y);
    }

    private static int CompareBulkyFirst(ItemSnapshot x, ItemSnapshot y)
    {
        var result = y.Cells.CompareTo(x.Cells);
        if (result == 0) result = Math.Max(y.Width, y.Height).CompareTo(Math.Max(x.Width, x.Height));
        if (result == 0) result = x.TypeRank.CompareTo(y.TypeRank);
        return result != 0 ? result : CompareIdentity(x, y);
    }

    private static int CompareContainersLast(ItemSnapshot x, ItemSnapshot y)
    {
        var result = x.IsContainer.CompareTo(y.IsContainer);
        return result != 0 ? result : CompareBulkyFirst(x, y);
    }

    private static int CompareIdentity(ItemSnapshot x, ItemSnapshot y)
    {
        var result = string.CompareOrdinal(x.TemplateId, y.TemplateId);
        return result != 0 ? result : string.CompareOrdinal(x.Id, y.Id);
    }
}
