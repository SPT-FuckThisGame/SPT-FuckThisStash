namespace FuckThisStash.Planning;

/// <summary>Rules of one managed container, resolved to the templates of one snapshot.</summary>
internal sealed class ContainerSettings
{
    /// <summary>Whether the contents may change although the container is locked.</summary>
    internal bool ManageWhenLocked { get; init; }

    /// <summary>
    /// Whether the container collects a set: one of each item it allows. It gets them before all other containers and gives
    /// surplus copies away.
    /// </summary>
    internal bool OneOfEach { get; init; }

    internal ContainerPriority Priority { get; init; } = ContainerPriority.Medium;

    internal FirFilter Fir { get; init; }

    internal NestedContainers Nested { get; init; }

    /// <summary>Allowed items, indexed by <see cref="ItemSnapshot.Template"/>.</summary>
    internal bool[] AllowedTemplates { get; init; }

    /// <summary>Whether the rules let <paramref name="item"/> be added.</summary>
    internal bool Allows(ItemSnapshot item)
    {
        // Some items of a set are containers themselves.
        if (item.IsContainer && Nested != NestedContainers.Allow && !OneOfEach) return false;
        return AllowsContent(item);
    }

    /// <summary>Whether <paramref name="item"/>, which is already inside, breaks the rules.</summary>
    internal bool IsViolatedBy(ItemSnapshot item)
    {
        if (item.IsContainer && Nested == NestedContainers.Keep && !OneOfEach) return false;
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
