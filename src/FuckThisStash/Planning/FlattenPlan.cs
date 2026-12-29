using System.Collections.Generic;
using System.Linq;

namespace FuckThisStash.Planning;

/// <summary>Which guns get flattened, and all moves that takes.</summary>
internal sealed class FlattenPlan
{
    internal FlattenPlan(IReadOnlyList<FlattenChoice> choices, IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> moves, int savedCells)
    {
        Choices = choices;
        Moves = moves;
        SavedCells = savedCells;
    }

    internal IReadOnlyList<FlattenChoice> Choices { get; }

    /// <summary>The guns, which keep their place, followed by their parts.</summary>
    internal IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> Moves { get; }

    /// <summary>Cells the guns get smaller by, less those their loose parts take.</summary>
    internal int SavedCells { get; }

    internal int PartCount => Choices.Sum(choice => choice.Option.Parts.Count);
}
