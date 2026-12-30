using System;
using BepInEx.Unity.IL2CPP.Configuration;
using FuckThisStash.UI;
using UnityEngine;

namespace FuckThisStash;

/// <summary>The mod's only per-frame work: the hotkeys and the position of the free space counters.</summary>
internal sealed class FrameUpdater : MonoBehaviour
{
    private static readonly ErrorThrottle Errors = new(nameof(FrameUpdater));

    public FrameUpdater(IntPtr pointer)
        : base(pointer)
    {
    }

    private void LateUpdate()
    {
        try
        {
            if (IsPressed(Settings.DebugLoggingHotkey.Value)) Settings.DebugLogging.Value = !Settings.DebugLogging.Value;
            if (IsPressed(Settings.UnloadHotkey.Value)) SortButtons.PressUnload();
            CapacityCounter.UpdateAll();
        }
        catch (Exception exception)
        {
            Errors.Report(exception);
        }
    }

    /// <summary>Hotkeys are unbound by default; the input is only polled when the user bound one.</summary>
    private static bool IsPressed(KeyboardShortcut hotkey) => hotkey.MainKey != KeyCode.None && hotkey.IsDown();
}
