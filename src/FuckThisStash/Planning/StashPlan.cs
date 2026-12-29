using System.Collections.Generic;

namespace FuckThisStash.Planning;

/// <summary>Result of planning: what has to move, and how good the stash is before and after.</summary>
internal sealed class StashPlan
{
    /// <summary>Items whose position changes; a container always comes before the items placed into it.</summary>
    internal IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> Moves { get; init; }

    internal PlanScore Before { get; init; }

    internal PlanScore After { get; init; }

    /// <summary>Items that still break a rule of the container they are in, because nothing else has room for them.</summary>
    internal IReadOnlyList<ItemSnapshot> Unresolved { get; init; }
}
