using System;

namespace FuckThisStash.Planning;

/// <summary>Quality of a layout. Members are compared in order; a later one only decides when all earlier ones are equal.</summary>
internal readonly struct PlanScore : IComparable<PlanScore>
{
    internal PlanScore(int violatingCells, int setItems, int looseCells, int looseBulkyItems, int priorityCells, int specialCells, int nestedCells, long storageWeight, long concentration, int splitTemplates)
    {
        ViolatingCells = violatingCells;
        SetItems = setItems;
        LooseCells = looseCells;
        LooseBulkyItems = looseBulkyItems;
        PriorityCells = priorityCells;
        SpecialCells = specialCells;
        NestedCells = nestedCells;
        StorageWeight = storageWeight;
        Concentration = concentration;
        SplitTemplates = splitTemplates;
    }

    /// <summary>Cells of items that break a rule of the container they are in, and of surplus copies in a set. Fewer is better.</summary>
    internal int ViolatingCells { get; }

    /// <summary>Different items in containers that hold one of each. More is better.</summary>
    internal int SetItems { get; }

    /// <summary>Cells taken up in the stash itself. Fewer is better.</summary>
    internal int LooseCells { get; }

    /// <summary>Items larger than one cell lying loose in the stash. Fewer is better.</summary>
    internal int LooseBulkyItems { get; }

    /// <summary>Stored cells weighted by container priority. More is better.</summary>
    internal int PriorityCells { get; }

    /// <summary>Stored cells weighted by how special their container is, which leaves general storage for everything else. More is better.</summary>
    internal int SpecialCells { get; }

    /// <summary>Cells stored in containers that lie inside other containers, which keeps room in the outer ones. More is better.</summary>
    internal int NestedCells { get; }

    /// <summary>Stored cells weighted by the size of their container, so that large containers are filled before small ones. More is better.</summary>
    internal long StorageWeight { get; }

    /// <summary>
    /// Sum of the squared used cells of every container. More is better: it means full and empty containers instead of
    /// many that are partly filled.
    /// </summary>
    internal long Concentration { get; }

    /// <summary>Distinct pairs of item type and place. Fewer is better.</summary>
    internal int SplitTemplates { get; }

    /// <summary>Positive when this layout is better than <paramref name="other"/>.</summary>
    public int CompareTo(PlanScore other)
    {
        var result = other.ViolatingCells.CompareTo(ViolatingCells);
        if (result == 0) result = SetItems.CompareTo(other.SetItems);
        if (result == 0) result = other.LooseCells.CompareTo(LooseCells);
        if (result == 0) result = other.LooseBulkyItems.CompareTo(LooseBulkyItems);
        if (result == 0) result = PriorityCells.CompareTo(other.PriorityCells);
        if (result == 0) result = SpecialCells.CompareTo(other.SpecialCells);
        if (result == 0) result = NestedCells.CompareTo(other.NestedCells);
        if (result == 0) result = StorageWeight.CompareTo(other.StorageWeight);
        if (result == 0) result = Concentration.CompareTo(other.Concentration);
        if (result == 0) result = other.SplitTemplates.CompareTo(SplitTemplates);
        return result;
    }

    public override string ToString()
    {
        return $"violating {ViolatingCells}, sets {SetItems}, loose {LooseCells}, bulky {LooseBulkyItems}, priority {PriorityCells}, special {SpecialCells}, nested {NestedCells}, size {StorageWeight}, concentration {Concentration}, split {SplitTemplates}";
    }
}
