namespace FuckThisStash.Tiles;

/// <summary>A rectangle on an item tile, measured to the right and downwards from the tile's top left corner.</summary>
internal readonly struct TileRect
{
    internal TileRect(float left, float top, float width, float height)
    {
        Left = left;
        Top = top;
        Width = width;
        Height = height;
    }

    internal float Left { get; }

    internal float Top { get; }

    internal float Width { get; }

    internal float Height { get; }

    internal float Right => Left + Width;

    internal float Bottom => Top + Height;

    /// <summary>False for empty rectangles and those of texts that were never laid out.</summary>
    internal bool IsValid => IsFinite(Left) && IsFinite(Top) && IsFinite(Right) && IsFinite(Bottom) && Width > 0f && Height > 0f;

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
