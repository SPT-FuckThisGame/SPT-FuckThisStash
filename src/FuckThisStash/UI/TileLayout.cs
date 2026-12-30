using BepInEx.Unity.IL2CPP;
using FuckThisStash.Tiles;

namespace FuckThisStash.UI;

/// <summary>Keeps the cogwheel and the counter apart, which share the tile of a container.</summary>
internal static class TileLayout
{
    /// <summary>Height of the counter below the cogwheel.</summary>
    internal const float CenteredLabelHeight = 13f;

    private const string FreeSpaceGuid = "com.rootdarkarchon.spt-freespace";

    /// <summary>
    /// On a 1x1 tile the name takes the first line and a counter in the corner the second. This moves the cogwheel right
    /// below them, where it still fits between the icons in the lower corners.
    /// </summary>
    private const float ShiftBelowCounter = 13f;

    /// <summary>Two mods must not show the same number, so SPT-FreeSpace keeps the job where it is installed.</summary>
    internal static bool HasFreeSpaceMod => IL2CPPChainloader.Instance.Plugins.ContainsKey(FreeSpaceGuid);

    internal static bool ShowsCounter => Settings.ShowCapacity.Value && !HasFreeSpaceMod;

    internal static bool IsCounterUnderMarker => ShowsCounter && Settings.CapacityPosition.Value == CounterPosition.UnderCogwheel;

    // The tile may only get its size after it was bound, so the size of the item decides.
    internal static float MarkerSize(IntVec2 cells) => cells.X == 1 || cells.Y == 1 ? 24f : 32f;

    /// <summary>Distance of the cogwheel's center below the center of the tile.</summary>
    internal static float MarkerShift(IntVec2 cells)
    {
        // The cogwheel and the counter below it are centered together.
        if (IsCounterUnderMarker) return -CenteredLabelHeight / 2;
        return cells.X == 1 && cells.Y == 1 && (ShowsCounter || HasFreeSpaceMod) ? ShiftBelowCounter : 0f;
    }
}
