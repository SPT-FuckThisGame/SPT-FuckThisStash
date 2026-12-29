using System.Collections.Generic;
using System.Linq;

namespace FuckThisStash.Planning;

/// <summary>Finds the few parts that make a gun take more than one row, such as the magazine and the pistol grip.</summary>
internal static class FlattenOptions
{
    /// <summary>No gun of the game needs more than three. Bounds the search for heavily modded ones.</summary>
    private const int MaxParts = 4;

    /// <returns>The cheapest option for every height that can be reached, lowest height first.</returns>
    internal static IReadOnlyList<FlattenOption> Find(GunPart gun)
    {
        var (width, height) = gun.SizeWithout(new List<GunPart>());
        var candidates = new List<GunPart>();
        foreach (var part in gun.Children) Collect(part, candidates);

        var best = new Dictionary<int, (FlattenOption Option, (int, int, int) Cost)>();
        Search(0, new List<GunPart>());
        return best.OrderBy(pair => pair.Key).Select(pair => pair.Value.Option).ToArray();

        void Search(int start, List<GunPart> removed)
        {
            if (removed.Count > 0) Consider(removed);
            if (removed.Count == MaxParts) return;
            for (var i = start; i < candidates.Count; i++)
            {
                // Candidates list a part before what is attached to it, so only this direction can occur.
                if (removed.Any(part => Contains(part, candidates[i]))) continue;
                removed.Add(candidates[i]);
                Search(i + 1, removed);
                removed.RemoveAt(removed.Count - 1);
            }
        }

        void Consider(List<GunPart> removed)
        {
            var size = gun.SizeWithout(removed);
            if (size.Height >= height) return;
            var cells = size.Width * size.Height;
            var cost = (cells + removed.Sum(CellsOf), removed.Count, removed.Sum(CountParts));
            if (best.TryGetValue(size.Height, out var known) && known.Cost.CompareTo(cost) <= 0) return;
            best[size.Height] = (new FlattenOption(removed.ToArray(), size.Width, size.Height, width * height - cells), cost);
        }
    }

    internal static int CellsOf(GunPart part)
    {
        var (width, height) = part.SizeWithout(new List<GunPart>());
        return width * height;
    }

    /// <summary>Lists the removable parts that add height themselves or hold one that does.</summary>
    private static bool Collect(GunPart part, List<GunPart> candidates)
    {
        var index = candidates.Count;
        var addsHeight = part.Extent.Height > 0;
        foreach (var child in part.Children) addsHeight |= Collect(child, candidates);
        if (addsHeight && part.IsRemovable) candidates.Insert(index, part);
        return addsHeight;
    }

    private static bool Contains(GunPart part, GunPart other) => part.Children.Any(child => child == other || Contains(child, other));

    private static int CountParts(GunPart part) => 1 + part.Children.Sum(CountParts);
}
