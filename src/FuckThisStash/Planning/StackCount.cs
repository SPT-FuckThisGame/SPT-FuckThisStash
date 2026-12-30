using System.Collections.Generic;
using System.Linq;

namespace FuckThisStash.Planning;

/// <summary>Arithmetic for merging stacks of the same item.</summary>
internal static class StackCount
{
    /// <summary>
    /// How many incoming stacks need a cell of their own. The others fit into those and into the existing partial stacks.
    /// </summary>
    /// <param name="maxSize">Items a full stack holds.</param>
    /// <param name="partial">Sizes of the existing stacks that are not full.</param>
    /// <param name="incoming">Sizes of the stacks to store.</param>
    internal static int CountNew(int maxSize, IReadOnlyCollection<int> partial, IEnumerable<int> incoming)
    {
        var room = partial.Count * maxSize - partial.Sum();
        var overflow = incoming.Sum() - room;
        return overflow <= 0 ? 0 : (overflow + maxSize - 1) / maxSize;
    }
}
