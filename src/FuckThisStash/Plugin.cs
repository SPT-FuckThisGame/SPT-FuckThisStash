using System;
using BepInEx;
using BepInEx.Logging;
using FuckThisStash.Patches;
using FuckThisStash.UI;
using HarmonyLib;

namespace FuckThisStash;

[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
[BepInDependency("com.SPT.core")]
[BepInDependency(StashManagementHelperGuid, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log;
    private const string StashManagementHelperGuid = "com.markosz.stashmanagementhelper";
    private Harmony _harmony;

    private void Awake()
    {
        Log = Logger;
        Settings.Bind(Config);
        if (!Settings.Enabled.Value)
        {
            Log.LogInfo("Disabled in the settings.");
            return;
        }

        if (BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(StashManagementHelperGuid))
        {
            Log.LogError("StashManagementHelper is installed and changes the same sort button. Remove it to use FuckThisStash.");
            return;
        }

        _harmony = new Harmony(PluginInfo.Guid);
        StartFeatures(_harmony);
        Log.LogInfo(PluginInfo.Name + " " + PluginInfo.Version + " loaded.");
    }

    /// <summary>Patches the game, one feature after the other, so that a failing one doesn't take the others down.</summary>
    internal static void StartFeatures(Harmony harmony)
    {
        // Without the batch patch every action would still work, only slowly, so nothing depends on its success.
        TryStart("Fast batches", () => Patch(typeof(BatchEventsPatch)));
        TryStart("Sort", () => Patch(typeof(SortPatch)));
        TryStart("Buttons", () => Patch(typeof(SortPanelShowPatch)));
        TryStart("Rules", () => Patch(typeof(ItemContextMenuPatch), typeof(CloseAllWindowsPatch)));
        TryStart("Markers", () => Patch(typeof(GridItemViewPatch)));
        TryStart("Trader sorting", () => Patch(typeof(TraderSortPatch)));

        void Patch(params Type[] patches)
        {
            foreach (var patch in patches) harmony.CreateClassProcessor(patch).Patch();
        }
    }

    private void Update()
    {
        if (IsPressed(Settings.DebugLoggingHotkey.Value)) Settings.DebugLogging.Value = !Settings.DebugLogging.Value;
        if (IsPressed(Settings.UnloadHotkey.Value)) SortButtons.PressUnload();

        // Hotkeys are unbound by default; poll only when the user bound one.
        static bool IsPressed(BepInEx.Configuration.KeyboardShortcut hotkey) => hotkey.MainKey != UnityEngine.KeyCode.None && hotkey.IsDown();
    }

    private void OnDestroy()
    {
        _harmony?.UnpatchSelf();
        _harmony = null;
    }

    // Runs one feature's start-up. On failure the feature stays off, one error is logged, and the plugin keeps running.
    internal static bool TryStart(string feature, Action start)
    {
        try
        {
            start();
            return true;
        }
        catch (Exception exception)
        {
            Log.LogError("Feature '" + feature + "' failed to start and is disabled: " + exception);
            return false;
        }
    }

    // Debug output only, gated on the Debug logging setting. Rate-limit callers that run often; never log per frame.
    internal static void LogDebug(string message)
    {
        if (Settings.DebugLogging != null && Settings.DebugLogging.Value)
        {
            Log.LogInfo("[debug] " + message);
        }
    }
}
