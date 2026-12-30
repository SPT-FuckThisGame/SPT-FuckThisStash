using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT.InventoryLogic;
using FuckThisStash.Patches;
using SPTushonka.Reflection.Patching;

namespace FuckThisStash;

[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
[BepInDependency("com.sptushonka.core")]
[BepInDependency(StashManagementHelperGuid, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BasePlugin
{
    private const string StashManagementHelperGuid = "com.markosz.stashmanagementhelper";

    /// <summary>The plugin's only log source, for the static code that can't reach <see cref="BasePlugin.Log"/>.</summary>
    internal static new ManualLogSource Log;

    public override void Load()
    {
        Log = base.Log;
        Settings.Bind(Config);
        if (!Settings.Enabled.Value)
        {
            Log.LogInfo("Disabled in the settings.");
            return;
        }

        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(StashManagementHelperGuid))
        {
            Log.LogError("StashManagementHelper is installed and changes the same sort button. Remove it to use FuckThisStash.");
            return;
        }

        // Without the batch patch every action would still work, only slowly, so nothing depends on its success.
        TryStart("Fast batches", () => [new BatchEventsPatch(nameof(ItemController.SafeAddItemEventInvoke)), new BatchEventsPatch(nameof(ItemController.SafeRemoveItemEvent))]);
        TryStart("Sort", () => [new SortPatch()]);
        TryStart("Buttons", () => [new SortPanelShowPatch()]);
        TryStart("Rules", () => [new ItemContextMenuPatch(), new CloseAllWindowsPatch()]);
        TryStart("Markers", () => [new GridItemViewPatch()]);
        TryStart("Trader sorting", () => [new TraderSortPatch()]);
        AddComponent<FrameUpdater>();
        ModulePatch.Summarise(PluginInfo.Name);
        Log.LogInfo(PluginInfo.Name + " " + PluginInfo.Version + " loaded.");
    }

    /// <summary>Debug output only, gated on the Debug logging setting. Rate-limit callers that run often; never log per frame.</summary>
    internal static void LogDebug(string message)
    {
        if (Settings.DebugLogging != null && Settings.DebugLogging.Value) Log.LogInfo("[debug] " + message);
    }

    /// <summary>
    /// Enables the patches of one feature. If one fails, those already applied are disabled again, one error is logged
    /// and the rest of the plugin keeps running.
    /// </summary>
    private static void TryStart(string feature, Func<ModulePatch[]> createPatches)
    {
        ModulePatch[] patches = [];
        try
        {
            patches = createPatches();
            foreach (var patch in patches) patch.Enable();
        }
        catch (Exception exception)
        {
            Log.LogError("Feature '" + feature + "' failed to start and is disabled: " + exception);
            foreach (var patch in patches) TryDisable(patch);
        }
    }

    private static void TryDisable(ModulePatch patch)
    {
        // Without a target nothing was applied, and Disable would throw.
        if (patch.TargetMethod is null) return;
        try
        {
            patch.Disable();
        }
        catch (Exception exception)
        {
            Log.LogError($"Could not disable {patch.GetType().Name}: {exception}");
        }
    }
}
