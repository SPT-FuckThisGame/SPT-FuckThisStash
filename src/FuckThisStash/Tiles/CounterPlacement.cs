using System;
using System.Collections.Generic;

namespace FuckThisStash.Tiles;

/// <summary>Finds a place for the counter along the left or right edge of a tile, clear of names, tags and icons.</summary>
/// <remarks>Taken over from SPT-FreeSpace.</remarks>
internal static class CounterPlacement
{
    internal const float Inset = 3f;
    internal const float LabelHeight = 16f;
    private const float Clearance = 2f;

    /// <summary>Anything this thin is an outline, for example of a wishlisted item, and may be covered.</summary>
    private const float HairlineThickness = 3f;

    /// <returns>False when there is no room, so that the counter never covers anything.</returns>
    internal static bool TryPlace(float tileWidth, float tileHeight, float preferredWidth, bool isRight, IReadOnlyList<TileRect> obstacles, out TileRect placement)
    {
        placement = default;
        var width = Math.Min(preferredWidth, tileWidth - 2f * Inset);
        var left = isRight ? tileWidth - Inset - width : Inset;
        var top = Inset;
        if (!new TileRect(0f, 0f, tileWidth, tileHeight).IsValid || !new TileRect(left, top, width, LabelHeight).IsValid) return false;

        // Every collision moves the counter below an obstacle, after which all others have to be checked again.
        while (top + LabelHeight <= tileHeight - Inset)
        {
            var next = top;
            foreach (var obstacle in obstacles)
            {
                if (IsInTheWay(obstacle, left, top, width)) next = Math.Max(next, obstacle.Bottom + Clearance);
                if (next > top) break;
            }

            if (next == top)
            {
                placement = new TileRect(left, top, width, LabelHeight);
                return true;
            }

            top = next;
        }

        return false;
    }

    private static bool IsInTheWay(TileRect obstacle, float left, float top, float width)
    {
        return obstacle.IsValid && obstacle.Width > HairlineThickness && obstacle.Height > HairlineThickness &&
               left < obstacle.Right + Clearance && left + width > obstacle.Left - Clearance &&
               top < obstacle.Bottom + Clearance && top + LabelHeight > obstacle.Top - Clearance;
    }
}
