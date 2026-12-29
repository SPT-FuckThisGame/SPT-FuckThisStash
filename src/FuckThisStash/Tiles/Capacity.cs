using System;

namespace FuckThisStash.Tiles;

/// <summary>Cells of a container including everything nested in it.</summary>
internal readonly struct Capacity : IEquatable<Capacity>
{
    internal Capacity(int available, int total)
    {
        Total = Math.Max(0, total);
        Available = Math.Max(0, Math.Min(Total, available));
    }

    internal int Available { get; }

    internal int Total { get; }

    internal int Used => Total - Available;

    /// <summary>0 when empty, 1 when full.</summary>
    internal float Fullness => Total == 0 ? 0f : (float)Used / Total;

    /// <param name="cells">Cells of the container's own grids.</param>
    /// <param name="occupied">Cells its direct contents take.</param>
    /// <param name="nestedCells">The part of <paramref name="occupied"/> that open containers take.</param>
    /// <param name="nested">Sum over these containers.</param>
    /// <param name="countsNestedAsUsed">Whether the cells that nested containers take count as used, or as not there at all.</param>
    internal static Capacity Combine(int cells, int occupied, int nestedCells, Capacity nested, bool countsNestedAsUsed)
    {
        return new Capacity(cells - occupied + nested.Available, cells + nested.Total - (countsNestedAsUsed ? 0 : nestedCells));
    }

    internal Capacity Plus(Capacity other) => new(Available + other.Available, Total + other.Total);

    public bool Equals(Capacity other) => Available == other.Available && Total == other.Total;

    public override bool Equals(object obj) => obj is Capacity other && Equals(other);

    public override int GetHashCode() => (Available * 397) ^ Total;

    public override string ToString() => $"{Available} of {Total} free";
}
