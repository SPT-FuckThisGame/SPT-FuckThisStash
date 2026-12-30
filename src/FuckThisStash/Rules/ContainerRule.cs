using System.Collections.Generic;
using FuckThisStash.Planning;

namespace FuckThisStash.Rules;

/// <summary>What the user configured for one container. The member names are persisted.</summary>
internal sealed class ContainerRule
{
    public bool Enabled { get; set; }

    /// <summary>Treats the container like a pinned one while it is locked. Otherwise a locked container is left alone with everything in it.</summary>
    public bool ManageWhenLocked { get; set; }

    public ContainerPriority Priority { get; set; } = ContainerPriority.Medium;

    public FirFilter Fir { get; set; }

    public NestedContainers Containers { get; set; }

    /// <summary>Applies to items for which neither an item nor a category entry exists.</summary>
    public bool AllowByDefault { get; set; } = true;

    /// <summary>Handbook categories that differ from what surrounds them.</summary>
    public Dictionary<string, bool> Categories { get; set; } = new();

    /// <summary>Item templates that differ from their category.</summary>
    public Dictionary<string, bool> Items { get; set; } = new();

    /// <summary>Decides by the most specific entry: the item itself, then its categories from the innermost outwards.</summary>
    /// <param name="categoryPath">Categories of the item, innermost first.</param>
    internal bool Allows(string templateId, IReadOnlyList<string> categoryPath)
    {
        return Items.TryGetValue(templateId, out var allowed) ? allowed : AllowsCategory(categoryPath, 0);
    }

    /// <param name="start">Index of the first category to look at.</param>
    internal bool AllowsCategory(IReadOnlyList<string> categoryPath, int start)
    {
        for (var i = start; i < categoryPath.Count; i++)
        {
            if (Categories.TryGetValue(categoryPath[i], out var allowed)) return allowed;
        }

        return AllowByDefault;
    }

    /// <summary>Copies everything, so that the copy can be edited independently.</summary>
    internal ContainerRule Clone()
    {
        return new ContainerRule
        {
            Enabled = Enabled, ManageWhenLocked = ManageWhenLocked, Priority = Priority, Fir = Fir, Containers = Containers, AllowByDefault = AllowByDefault,
            Categories = new Dictionary<string, bool>(Categories), Items = new Dictionary<string, bool>(Items)
        };
    }
}
