using System;
using System.Reflection;
using EFT.UI;
using FuckThisStash.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace FuckThisStash.Patches;

/// <summary>Closes the rule window together with the game's own windows.</summary>
internal sealed class CloseAllWindowsPatch : ModulePatch
{
    private static readonly ErrorThrottle Errors = new(nameof(CloseAllWindowsPatch));

    internal CloseAllWindowsPatch()
        : base(PluginInfo.Guid)
    {
    }

    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(ItemUiContext), nameof(ItemUiContext.CloseAllWindows));

    [PatchPostfix]
    private static void Postfix()
    {
        try
        {
            RuleWindow.CloseIfOpen();
        }
        catch (Exception exception)
        {
            Errors.Report(exception);
        }
    }
}
