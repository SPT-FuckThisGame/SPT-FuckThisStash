using System;

namespace FuckThisStash.Planning;

/// <summary>Quality of a layout. Members are compared in order; a later one only decides when all earlier ones are equal.</summary>
internal readonly struct PlanScore : IComparable<PlanScore>
{
    internal PlanScore(int violatingCells, int looseCells, int looseBulkyItems, int priorityCells, int splitTemplates)
    {
        ViolatingCells = violatingCells;
        LooseCells = looseCells;
        LooseBulkyItems = looseBulkyItems;
        PriorityCells = priorityCells;
        SplitTemplates = splitTemplates;
    }

    /// <summary>Cells of items that break a rule of the container they are in. Fewer is better.</summary>
    internal int ViolatingCells { get; }

    /// <summary>Cells taken up in the stash itself. Fewer is better.</summary>
    internal int LooseCells { get; }

    /// <summary>Items larger than one cell lying loose in the stash. Fewer is better.</summary>
    internal int LooseBulkyItems { get; }

    /// <summary>Stored cells weighted by container priority. More is better.</summary>
    internal int PriorityCells { get; }

    /// <summary>Distinct pairs of item type and place. Fewer is better.</summary>
    internal int SplitTemplates { get; }

    /// <summary>Positive when this layout is better than <paramref name="other"/>.</summary>
    public int CompareTo(PlanScore other)
    {
        var result = other.ViolatingCells.CompareTo(ViolatingCells);
        if (result == 0) result = other.LooseCells.CompareTo(LooseCells);
        if (result == 0) result = other.LooseBulkyItems.CompareTo(LooseBulkyItems);
        if (result == 0) result = PriorityCells.CompareTo(other.PriorityCells);
        if (result == 0) result = other.SplitTemplates.CompareTo(SplitTemplates);
        return result;
    }

    public override string ToString()
    {
        return $"violating {ViolatingCells}, loose {LooseCells}, bulky {LooseBulkyItems}, priority {PriorityCells}, split {SplitTemplates}";
    }
}
