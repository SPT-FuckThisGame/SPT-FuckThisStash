using System.Collections.Generic;
using EFT.InventoryLogic;
using FuckThisStash.Planning;

namespace FuckThisStash.Inventory;

/// <summary>A plan together with the packs that have to be folded or opened for it.</summary>
internal sealed class OrganizeProposal
{
    internal GameSnapshot Snapshot { get; init; }

    internal StashPlan Plan { get; init; }

    /// <summary>Packs that are open now and folded in the plan.</summary>
    internal IReadOnlyList<Item> ToFold { get; init; }

    /// <summary>Packs that are folded now and filled in the plan.</summary>
    internal IReadOnlyList<Item> ToOpen { get; init; }

    /// <summary>How to get there when packs have to be opened, otherwise null.</summary>
    internal OpeningPlan Opening { get; init; }
}
