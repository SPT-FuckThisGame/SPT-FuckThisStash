using System;

namespace FuckThisStash.Planning;

/// <summary>Cells added on each side.</summary>
internal readonly struct PartExtent
{
    /// <param name="isForced">Forced extents add up; of the others only the largest per side counts.</param>
    internal PartExtent(int left, int right, int up, int down, bool isForced = false)
    {
        Left = left;
        Right = right;
        Up = up;
        Down = down;
        IsForced = isForced;
    }

    internal int Left { get; }

    internal int Right { get; }

    internal int Up { get; }

    internal int Down { get; }

    internal bool IsForced { get; }

    internal int Width => Left + Right;

    internal int Height => Up + Down;

    internal PartExtent Plus(PartExtent other) => new(Left + other.Left, Right + other.Right, Up + other.Up, Down + other.Down);

    internal PartExtent Max(PartExtent other)
    {
        return new PartExtent(Math.Max(Left, other.Left), Math.Max(Right, other.Right), Math.Max(Up, other.Up), Math.Max(Down, other.Down));
    }
}
