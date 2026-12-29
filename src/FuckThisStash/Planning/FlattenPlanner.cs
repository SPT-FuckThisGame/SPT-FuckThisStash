using System;
using System.Collections.Generic;
using System.Linq;

namespace FuckThisStash.Planning;

/// <summary>A gun and the option chosen for it.</summary>
internal readonly struct FlattenChoice
{
    internal FlattenChoice(GunPart gun, FlattenOption option)
    {
        Gun = gun;
        Option = option;
    }

    internal GunPart Gun { get; }

    internal FlattenOption Option { get; }
}

/// <summary>Decides which guns are worth taking apart and where their parts go. Nothing else in the stash moves.</summary>
internal static class FlattenPlanner
{
    /// <param name="guns">The guns to look at, each with its options, best first.</param>
    /// <param name="build">
    /// Creates a snapshot in which the chosen guns have their new size and their parts are
    /// <see cref="StashSnapshot.Incoming"/>.
    /// </param>
    /// <returns>Null when no gun would save space.</returns>
    internal static FlattenPlan Plan(IReadOnlyList<(GunPart Gun, IReadOnlyList<FlattenOption> Options)> guns,
        Func<IReadOnlyList<FlattenChoice>, StashSnapshot> build, SortSettings settings)
    {
        // A part in a managed container costs nothing, but room there is limited and depends on all other parts. So
        // start with all guns and drop those that don't pay off, until the rest does.
        var chosen = new int[guns.Count];
        while (true)
        {
            var indices = Enumerable.Range(0, guns.Count).Where(i => chosen[i] < guns[i].Options.Count).ToArray();
            if (indices.Length == 0) return null;
            var choices = indices.Select(i => new FlattenChoice(guns[i].Gun, guns[i].Options[chosen[i]])).ToArray();
            var stash = build(choices);
            var partMoves = UnloadPlanner.Plan(stash, settings);
            var placements = partMoves.ToDictionary(move => move.Key.Id, move => move.Value);
            var items = stash.Items.ToDictionary(item => item.Id);

            var saved = 0;
            var isFinal = true;
            for (var i = 0; i < choices.Length; i++)
            {
                var gain = GainOf(choices[i], items, placements, stash);
                saved += gain;
                if (gain > 0) continue;
                chosen[indices[i]]++;
                isFinal = false;
            }

            if (!isFinal) continue;
            // The game has to take a gun out of its grid before it may change size, so the guns come first.
            var moves = choices.Select(choice => new KeyValuePair<ItemSnapshot, Placement>(items[choice.Gun.Id], items[choice.Gun.Id].Position))
                .Concat(partMoves).ToArray();
            return new FlattenPlan(choices, moves, saved);
        }
    }

    /// <returns>The cells a gun gets smaller by, less those its parts take in the stash. Zero when a part has no place.</returns>
    private static int GainOf(FlattenChoice choice, Dictionary<string, ItemSnapshot> items, Dictionary<string, Placement> placements, StashSnapshot stash)
    {
        var gain = choice.Option.SavedCells;
        foreach (var part in choice.Option.Parts)
        {
            if (!placements.TryGetValue(part.Id, out var placement)) return 0;
            if (placement.Container == stash.Root) gain -= items[part.Id].Cells;
        }

        return gain;
    }
}
