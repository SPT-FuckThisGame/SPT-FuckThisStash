using System;
using System.Collections.Generic;

namespace FuckThisStash.Planning;

/// <summary>A gun or a part of one, with what the game needs to work out how many cells the whole takes.</summary>
internal sealed class GunPart
{
    internal string Id { get; init; }

    /// <summary>Size of the part alone.</summary>
    internal int Width { get; init; }

    internal int Height { get; init; }

    /// <summary>Cells by which the part sticks out of whatever it is attached to.</summary>
    internal PartExtent Extent { get; init; }

    /// <summary>Whether the game lets the part be taken off.</summary>
    internal bool IsRemovable { get; init; }

    internal bool IsFolded { get; init; }

    /// <summary>Cells saved to the right while folded.</summary>
    internal int FoldReduction { get; init; }

    /// <summary>True for the part a folded parent hides, which then takes no cells.</summary>
    internal bool IsHiddenByFolding { get; init; }

    internal IReadOnlyList<GunPart> Children { get; init; } = Array.Empty<GunPart>();

    /// <summary>Cells of this part and everything attached to it.</summary>
    /// <param name="without">Parts to leave out, together with what is attached to them.</param>
    internal (int Width, int Height) SizeWithout(ICollection<GunPart> without)
    {
        // The game adds the largest extent per side once, and all forced extents on top of it.
        var largest = default(PartExtent);
        var forced = default(PartExtent);
        Measure(isRoot: true, without, ref largest, ref forced);
        return (Width + largest.Width + forced.Width, Height + largest.Height + forced.Height);
    }

    private void Measure(bool isRoot, ICollection<GunPart> without, ref PartExtent largest, ref PartExtent forced)
    {
        // A folded gun gets shorter as a whole, a folded part only sticks out less.
        var reduction = IsFolded ? FoldReduction : 0;
        if (isRoot) forced = new PartExtent(0, -reduction, 0, 0);
        else if (Extent.IsForced) forced = forced.Plus(Extent);
        else largest = largest.Max(new PartExtent(Extent.Left, Extent.Right - reduction, Extent.Up, Extent.Down));

        foreach (var child in Children)
        {
            if ((IsFolded && child.IsHiddenByFolding) || without.Contains(child)) continue;
            child.Measure(isRoot: false, without, ref largest, ref forced);
        }
    }
}
