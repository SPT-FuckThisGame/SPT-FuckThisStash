using System.Collections.Generic;

namespace FuckThisStash.Planning;

/// <summary>What each managed container takes, and which of them are meant for special items.</summary>
internal sealed class ContainerTypes
{
    private readonly Dictionary<ItemSnapshot, (bool[] Allowed, int AllowedCount, int NativeCount)> _types = new();
    private readonly int _broadest;

    internal ContainerTypes(StashSnapshot stash, IReadOnlyCollection<ItemSnapshot> containers)
    {
        foreach (var container in containers)
        {
            var allowed = new bool[stash.Filters.Templates];
            var allowedCount = 0;
            var nativeCount = 0;
            for (var template = 0; template < allowed.Length; template++)
            {
                var isAccepted = false;
                foreach (var grid in container.Grids) isAccepted |= stash.Filters.Accepts(grid.Filter, template);
                if (!isAccepted) continue;
                nativeCount++;
                if (!container.Settings.AllowedTemplates[template]) continue;
                allowed[template] = true;
                allowedCount++;
            }

            _types.Add(container, (allowed, allowedCount, nativeCount));
            if (nativeCount > _broadest) _broadest = nativeCount;
        }
    }

    /// <summary>Whether the rules and at least one grid of the container take the template.</summary>
    internal bool Allows(ItemSnapshot container, int template) => _types[container].Allowed[template];

    /// <summary>Number of templates that the rules and at least one grid take.</summary>
    internal int AllowedCount(ItemSnapshot container) => _types[container].AllowedCount;

    /// <summary>
    /// How much a container is meant for special items: 2 when its grids take less than half as many templates as the least
    /// picky ones, such as an ammo case; 1 when only its rules limit it like that, or to items by their found-in-raid mark.
    /// </summary>
    internal int SpecialtyOf(ItemSnapshot container)
    {
        var (_, allowedCount, nativeCount) = _types[container];
        if (nativeCount * 2 < _broadest) return 2;
        return allowedCount * 2 < _broadest || container.Settings.Fir != FirFilter.Any ? 1 : 0;
    }
}
