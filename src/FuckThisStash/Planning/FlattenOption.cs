using System.Collections.Generic;

namespace FuckThisStash.Planning;

/// <summary>One way to make a gun lower by taking parts off.</summary>
internal sealed class FlattenOption
{
    internal FlattenOption(IReadOnlyList<GunPart> parts, int width, int height, int savedCells)
    {
        Parts = parts;
        Width = width;
        Height = height;
        SavedCells = savedCells;
    }

    internal IReadOnlyList<GunPart> Parts { get; }

    /// <summary>Unrotated size of the gun without the parts.</summary>
    internal int Width { get; }

    internal int Height { get; }

    /// <summary>Cells the gun itself gets smaller by. What the parts take is not subtracted.</summary>
    internal int SavedCells { get; }
}
