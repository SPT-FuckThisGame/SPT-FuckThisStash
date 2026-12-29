namespace FuckThisStash.Planning;

/// <summary>Size and limits of one grid of a container.</summary>
internal sealed class GridSnapshot
{
    internal GridSnapshot(int width, int height, int filter, int maxItems = int.MaxValue)
    {
        Width = width;
        Height = height;
        Filter = filter;
        MaxItems = maxItems;
    }

    internal int Width { get; }

    internal int Height { get; }

    /// <summary>Row in the snapshot's <see cref="FilterTable"/>.</summary>
    internal int Filter { get; }

    internal int MaxItems { get; }

    internal int Cells => Width * Height;
}
