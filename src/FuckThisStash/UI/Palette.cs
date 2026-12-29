using FuckThisStash.Planning;
using UnityEngine;

namespace FuckThisStash.UI;

/// <summary>Colors of the mod's windows, close to the game's own.</summary>
internal static class Palette
{
    internal static readonly Color Background = new(0.055f, 0.06f, 0.062f, 0.985f);
    internal static readonly Color Panel = new(0.09f, 0.1f, 0.102f, 1f);
    internal static readonly Color Border = new(0.32f, 0.35f, 0.353f, 1f);
    internal static readonly Color Control = new(0.16f, 0.175f, 0.18f, 1f);
    internal static readonly Color Selected = new(0.77f, 0.76f, 0.70f, 1f);
    internal static readonly Color Text = new(0.77f, 0.76f, 0.70f, 1f);
    internal static readonly Color DimText = new(0.5f, 0.52f, 0.51f, 1f);
    internal static readonly Color DarkText = new(0.06f, 0.06f, 0.06f, 1f);
    internal static readonly Color Warning = new(0.93f, 0.62f, 0.28f, 1f);
    internal static readonly Color Error = new(1f, 0.25f, 0.2f, 1f);

    internal static Color Of(ContainerPriority priority)
    {
        return priority switch
        {
            ContainerPriority.Low => new Color(0.55f, 0.72f, 0.85f),
            ContainerPriority.High => new Color(1f, 0.7f, 0.22f),
            _ => new Color(0.93f, 0.92f, 0.86f)
        };
    }
}
