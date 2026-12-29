namespace FuckThisStash.Planning;

/// <summary>Rules of one managed container, resolved to the templates of one snapshot.</summary>
internal sealed class ContainerSettings
{
    internal ContainerPriority Priority { get; init; } = ContainerPriority.Medium;

    internal FirFilter Fir { get; init; }

    internal NestedContainers Nested { get; init; }

    /// <summary>Allowed items, indexed by <see cref="ItemSnapshot.Template"/>.</summary>
    internal bool[] AllowedTemplates { get; init; }

    /// <summary>Whether the rules let <paramref name="item"/> be added.</summary>
    internal bool Allows(ItemSnapshot item)
    {
        if (item.IsContainer && Nested != NestedContainers.Allow) return false;
        return AllowsContent(item);
    }

    /// <summary>Whether <paramref name="item"/>, which is already inside, breaks the rules.</summary>
    internal bool IsViolatedBy(ItemSnapshot item)
    {
        if (item.IsContainer && Nested == NestedContainers.Keep) return false;
        return !Allows(item);
    }

    private bool AllowsContent(ItemSnapshot item)
    {
        if (!AllowedTemplates[item.Template]) return false;
        return Fir switch
        {
            FirFilter.OnlyFir => item.IsFir,
            FirFilter.OnlyNonFir => !item.IsFir,
            _ => true
        };
    }
}
