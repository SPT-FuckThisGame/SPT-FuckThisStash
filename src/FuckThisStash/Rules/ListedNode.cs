using System;
using System.Collections.Generic;

namespace FuckThisStash.Rules;

/// <summary>A category or item as the rule window lists it, with what a click on it changes.</summary>
internal sealed class ListedNode
{
    internal ListedNode(CategoryNode node, int depth)
    {
        Node = node;
        Depth = depth;
    }

    internal CategoryNode Node { get; }

    internal int Depth { get; }

    /// <summary>
    /// The node itself, or only the matches below it when a search hides the rest. Nobody expects a click to change
    /// what isn't listed.
    /// </summary>
    internal IReadOnlyList<CategoryNode> Targets { get; init; } = Array.Empty<CategoryNode>();

    /// <summary>True when a click doesn't change the whole category.</summary>
    internal bool IsPartial => Targets.Count != 1 || Targets[0] != Node;

    /// <summary>Combined state of the targets.</summary>
    internal CheckState State
    {
        get
        {
            var state = Targets[0].State;
            foreach (var target in Targets)
            {
                if (target.State != state) return CheckState.Mixed;
            }

            return state;
        }
    }
}
