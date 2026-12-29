using System;

namespace FuckThisStash.Planning;

/// <summary>A position in one grid of a container.</summary>
internal readonly struct Placement : IEquatable<Placement>
{
    internal Placement(ItemSnapshot container, int grid, int x, int y, bool rotated)
    {
        Container = container;
        Grid = grid;
        X = x;
        Y = y;
        Rotated = rotated;
    }

    internal ItemSnapshot Container { get; }

    internal int Grid { get; }

    internal int X { get; }

    internal int Y { get; }

    internal bool Rotated { get; }

    public bool Equals(Placement other)
    {
        return ReferenceEquals(Container, other.Container) && Grid == other.Grid && X == other.X && Y == other.Y &&
               Rotated == other.Rotated;
    }

    public override bool Equals(object obj) => obj is Placement other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Container?.Index ?? -1, Grid, X, Y, Rotated);
}
