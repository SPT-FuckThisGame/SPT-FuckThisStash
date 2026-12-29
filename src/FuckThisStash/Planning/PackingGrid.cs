using System;

namespace FuckThisStash.Planning;

/// <summary>Occupancy of one grid, one bit per cell.</summary>
internal sealed class PackingGrid
{
    /// <summary>Widest grid the bit rows can hold. Wider grids must not be planned.</summary>
    internal const int MaxWidth = 64;

    private readonly ulong[] _rows;
    private readonly ulong _fullRow;

    internal PackingGrid(int width, int height)
    {
        if (width < 1 || width > MaxWidth) throw new ArgumentOutOfRangeException(nameof(width));
        Width = width;
        Height = height;
        FreeCells = width * height;
        _rows = new ulong[height];
        _fullRow = width == MaxWidth ? ulong.MaxValue : (1UL << width) - 1;
    }

    internal int Width { get; }

    internal int Height { get; }

    internal int FreeCells { get; private set; }

    internal bool IsFree(int x, int y, int width, int height)
    {
        if (x < 0 || y < 0 || x + width > Width || y + height > Height) return false;
        var mask = Mask(x, width);
        for (var row = y; row < y + height; row++)
        {
            if ((_rows[row] & mask) != 0) return false;
        }

        return true;
    }

    internal void Occupy(int x, int y, int width, int height)
    {
        if (!IsFree(x, y, width, height)) throw new InvalidOperationException("The cells are occupied or outside the grid.");
        var mask = Mask(x, width);
        for (var row = y; row < y + height; row++) _rows[row] |= mask;
        FreeCells -= width * height;
    }

    internal void Release(int x, int y, int width, int height)
    {
        var mask = Mask(x, width);
        for (var row = y; row < y + height; row++) _rows[row] &= ~mask;
        FreeCells += width * height;
    }

    /// <summary>
    /// Finds the topmost free spot, leftmost within its row, in whichever rotation lies higher; with
    /// <paramref name="bottomUp"/> the lowest and rightmost instead.
    /// </summary>
    /// <param name="rotate">When false the item is only rotated if it fits nowhere unrotated.</param>
    /// <param name="skippedRows">Rows at the top that must stay free.</param>
    internal bool TryFind(int width, int height, bool rotate, bool bottomUp, int skippedRows, out int x, out int y, out bool rotated)
    {
        rotated = false;
        var found = TryFindUnrotated(width, height, bottomUp, skippedRows, out x, out y);
        if (width == height || (found && !rotate)) return found;
        if (!TryFindUnrotated(height, width, bottomUp, skippedRows, out var otherX, out var otherY)) return found;

        // Compare the edge the scan starts from, so that both directions prefer the rotation closest to it.
        var rotatedIsCloser = bottomUp ? otherY + width > y + height : otherY < y;
        if (found && !rotatedIsCloser) return true;
        x = otherX;
        y = otherY;
        rotated = true;
        return true;
    }

    private bool TryFindUnrotated(int width, int height, bool bottomUp, int skippedRows, out int x, out int y)
    {
        x = 0;
        y = 0;
        if (width > Width || height > Height - skippedRows || width * height > FreeCells) return false;
        var last = Height - height;
        for (var step = 0; step <= last - skippedRows; step++)
        {
            var row = bottomUp ? last - step : skippedRows + step;
            var occupied = 0UL;
            for (var i = 0; i < height; i++) occupied |= _rows[row + i];

            // After the shifts, a set bit marks a column where the whole width is free.
            var starts = ~occupied & _fullRow;
            for (var i = 1; i < width && starts != 0; i++) starts &= starts >> 1;
            if (starts == 0) continue;

            y = row;
            x = bottomUp ? HighestBit(starts) : LowestBit(starts);
            return true;
        }

        return false;
    }

    private static ulong Mask(int x, int width)
    {
        return (width == MaxWidth ? ulong.MaxValue : (1UL << width) - 1) << x;
    }

    private static int LowestBit(ulong bits)
    {
        var index = 0;
        while ((bits & 1) == 0)
        {
            bits >>= 1;
            index++;
        }

        return index;
    }

    private static int HighestBit(ulong bits)
    {
        var index = -1;
        while (bits != 0)
        {
            bits >>= 1;
            index++;
        }

        return index;
    }
}
