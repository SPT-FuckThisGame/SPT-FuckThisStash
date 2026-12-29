using System.Collections.Generic;

namespace FuckThisStash.Planning;

/// <summary>How items are ordered and placed. The defaults are StashManagementHelper's order with item type switched on.</summary>
internal sealed class SortSettings
{
    internal IReadOnlyList<SortCriterion> Criteria { get; init; } = new[]
    {
        new SortCriterion(SortKey.ContainerSize, descending: true),
        new SortCriterion(SortKey.ItemSize, descending: true),
        new SortCriterion(SortKey.ItemType, descending: false)
    };

    internal bool Rotate { get; init; } = true;

    internal bool BottomUp { get; init; }

    /// <summary>Stash rows at the top that stay free as long as everything fits below them.</summary>
    internal int FreeRows { get; init; }
}
