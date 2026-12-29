using System.Collections.Generic;

namespace FuckThisStash.Rules;

/// <summary>A handbook category or item in the rule window. The root has no id and stands for everything.</summary>
internal sealed class CategoryNode
{
    internal CategoryNode(string id, string name, bool isItem)
    {
        Id = id;
        Name = name;
        IsItem = isItem;
    }

    internal string Id { get; }

    internal string Name { get; }

    internal bool IsItem { get; }

    /// <summary>What the search looks at: the full and the short name.</summary>
    internal string SearchText { get; init; }

    internal CategoryNode Parent { get; private set; }

    internal List<CategoryNode> Children { get; } = new();

    /// <summary>Set by <see cref="RuleEditor"/>.</summary>
    internal CheckState State { get; set; }

    /// <summary>How many of these the player has in the stash.</summary>
    internal int OwnedCount { get; set; }

    internal void Add(CategoryNode child)
    {
        child.Parent = this;
        Children.Add(child);
    }
}
