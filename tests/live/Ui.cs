// DevBridge snippet, main menu, agent profile only: drives the mod's buttons, menus and windows in the running game.
// STEP: "open" | "state" | "shot" | "sort-menu" | "organize-menu" | "press" | "accept" | "pack" | "rules".
//! noncollectible
// ARG: "sort-menu" and "organize-menu": start of the caption to click, or empty to only list the entries; "press": name of the button.
// CLOSEFIRST: true | false, whether the menu closes before the clicked entry runs.
// OUT: file for the item list and, with ".png", for the screenshot.
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using FuckThisStash;
using FuckThisStash.Inventory;
using FuckThisStash.Rules;
using FuckThisStash.UI;
using HarmonyLib;
using UnityEngine.EventSystems;

const string agent = "6b2cec4658152f59ccb0c914";
var menu = Resources.FindObjectsOfTypeAll<TarkovApplication>().First()._menuOperation ?? throw new Exception("The main menu is not ready.");
var controller = (BackEndInventoryController)menu.InventoryController;
if (controller.Profile.ProfileId != agent) throw new Exception("Wrong profile: " + controller.Profile.ProfileId);
var stash = controller.Inventory.Stash;
var context = ItemUiContext.Instance;

string[] Dump()
{
    var lines = new List<string>();
    foreach (var item in stash.GetAllItems().Concat(controller.Inventory.Equipment.GetAllItems()))
    {
        if (item == stash || item == controller.Inventory.Equipment || item.CurrentAddress == null) continue;
        var container = item.CurrentAddress.Container;
        var place = item.CurrentAddress is GridItemAddress address
            ? address.LocationInGrid.x + "|" + address.LocationInGrid.y + "|" + (int)address.LocationInGrid.r
            : "-1|-1|0";
        lines.Add(item.Id + "|" + container.ParentItem.Id + "|" + container.ID + "|" + place + "|" + item.StackObjectsCount);
    }

    lines.Sort(StringComparer.Ordinal);
    File.WriteAllLines("@@OUT@@", lines);
    return lines.ToArray();
}

string Differences(string[] before, string[] after) => before.SequenceEqual(after) ? "none" : before.Except(after).Count() + " items differ";

async Task<double> Idle()
{
    var watch = Stopwatch.StartNew();
    await Task.Yield();
    while (StashActions.IsRunning && watch.Elapsed.TotalSeconds < 60) await Task.Yield();
    return watch.Elapsed.TotalMilliseconds;
}

// The stash's own sort button, not that of an open container.
SortButtons StashButtons() => UnityEngine.Object.FindObjectsOfType<SortButtons>().First(buttons => buttons._container == stash);

async Task<object> UseMenu(MonoBehaviour target, Action<PointerEventData> click)
{
    var before = Dump();
    Menus.Released.Clear();
    var harmony = new Harmony("fuckthisstash.live-test-ui");
    harmony.Patch(AccessTools.Method(typeof(StashMenu), "Release"), new HarmonyMethod(typeof(Menus), nameof(Menus.Before)), new HarmonyMethod(typeof(Menus), nameof(Menus.After)));
    try
    {
        click(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Right, position = target.transform.position });
        await Task.Delay(200);
        var entries = context.ContextMenu.GetComponentsInChildren<SimpleContextMenuButton>().Where(button => button._shown || button.gameObject.activeInHierarchy).ToList();
        var captions = entries.Select(entry => entry.GetComponentInChildren<TMPro.TMP_Text>()?.text).ToList();
        var wanted = "@@ARG@@";
        double ms = 0;
        if (wanted.Length == 0) context.ContextMenu.Close();
        else
        {
            // With a real mouse the menu closes itself in the frame the button is released, before or after the click arrives.
            var entry = entries[captions.FindIndex(caption => caption != null && caption.StartsWith(wanted, StringComparison.OrdinalIgnoreCase))];
            if (@@CLOSEFIRST@@) context.ContextMenu.Close();
            entry._button.onClick.Invoke();
            if (!@@CLOSEFIRST@@) context.ContextMenu.Close();
            ms = await Idle();
        }

        await Task.Delay(200);
        return new { captions, ms, released = string.Join("; ", Menus.Released), items = Differences(before, Dump()), StashActions.CanUndo };
    }
    finally
    {
        harmony.UnpatchSelf();
    }
}

switch ("@@STEP@@")
{
    case "open":
        menu.ShowScreen(EMenuType.Player, true);
        await Task.Delay(3000);
        goto case "state";

    case "state":
    {
        var counters = UnityEngine.Object.FindObjectsOfType<CapacityCounter>();
        var markers = UnityEngine.Object.FindObjectsOfType<ManagedMarker>();
        return new
        {
            sortButtons = UnityEngine.Object.FindObjectsOfType<SortButtons>().Length,
            actions = UnityEngine.Object.FindObjectsOfType<ActionButton>().Select(button => button.name).ToList(),
            counters = counters.Length + ": " + string.Join(", ", counters.Take(12).Select(counter => counter._container?.ShortName.Localized() + " " + counter._label.text + (counter._label.enabled ? "" : " (hidden)"))),
            markers = markers.Length + ", " + markers.Count(marker => marker._graphic != null && marker._graphic.enabled) + " shown",
            TileLayout.HasFreeSpaceMod, items = Dump().Length, StashActions.CanUndo
        };
    }

    case "shot":
        ScreenCapture.CaptureScreenshot("@@OUT@@.png");
        await Task.Delay(500);
        return Screen.width + "x" + Screen.height;

    case "sort-menu":
    {
        var buttons = StashButtons();
        return await UseMenu(buttons, buttons.OnPointerClick);
    }

    case "organize-menu":
    {
        var button = UnityEngine.Object.FindObjectsOfType<ActionButton>().First(action => !action.IsUnload);
        return await UseMenu(button, button.OnPointerClick);
    }

    case "press":
    {
        var before = Dump();
        var button = UnityEngine.Object.FindObjectsOfType<ActionButton>().First(action => action.name.EndsWith("@@ARG@@"));
        button._button.onClick.Invoke();
        var ms = await Idle();
        return new { ms, items = Differences(before, Dump()), StashActions.CanUndo };
    }

    case "accept":
    {
        // The confirmation of the last clicked entry.
        var before = Dump();
        if (!context.MessageWindowActive) throw new Exception("There is no question to accept.");
        context._messageWindow.Accept();
        var ms = await Idle();
        return new { ms, items = Differences(before, Dump()), StashActions.CanUndo };
    }

    case "pack":
    {
        // Found-in-raid items for Unload, put into the secure container.
        var pouch = (CompoundItem)controller.Inventory.Equipment.GetSlot(EquipmentSlot.SecuredContainer).ContainedItem;
        var found = stash.GetAllItems().Where(item => item.SpawnedInSession && item is not CompoundItem && item.CalculateCellSize().X == 1 && item.CalculateCellSize().Y == 1
            && pouch.Grids[0].CheckCompatibility(item)).Take(5).ToList();
        var moves = found.Select((item, i) => new PlannedMove(item, pouch.Grids[0].CreateItemAddress(new LocationInGrid(i % 3, i / 3, ItemRotation.Horizontal)))).ToList();
        var problem = await LayoutApplier.ApplyAsync(controller, moves);
        return new { problem, inside = pouch.Grids[0].Items.Count(), items = Dump().Length };
    }

    case "rules":
    {
        var item = (CompoundItem)stash.Grids[0].Items.ToList().First(entry => entry.TemplateId == "59fb042886f7746c5005a7b2");
        RuleWindow.Open(controller, item);
        await Task.Delay(500);
        return new { title = RuleWindow._instance._title.text, summary = RuleWindow._instance._summary.text };
    }

    default:
        throw new Exception("Unknown step.");
}

}

// DevBridge wraps the snippet in a method; the method is closed above so that a class can follow.
public static class Menus
{
    internal static readonly List<string> Released = new();
    internal static void Before(StashMenu __instance) => Released.Add("had " + __instance._dynamicInteractions.Count + " entries");
    internal static void After(StashMenu __instance) => Released.Add("has " + __instance._dynamicInteractions.Count + ", context " + (__instance.UIContext == null ? "gone" : "KEPT"));
}

private static object End()
{
