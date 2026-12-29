using System.IO;

namespace FuckThisStash;

/// <summary>Where this mod reads and writes files.</summary>
/// <remarks>
/// The BepInEx settings stay at BepInEx/config/&lt;GUID&gt;.cfg, and nothing is written to the plugin folder.
/// The folder is created when the first file is written.
/// </remarks>
internal static class ModPaths
{
    /// <summary>Files the user may edit: the container rules of each profile and the item type order.</summary>
    internal static readonly string ConfigDir = Path.Combine(BepInEx.Paths.ConfigPath, PluginInfo.ModName);
}
