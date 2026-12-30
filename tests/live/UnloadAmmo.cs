// DevBridge snippet, main menu, agent profile only: runs Unload ammo on whatever is loaded in the stash. add-loaded-items.py
// adds magazines, guns and packs when there is not enough. The container rules stay as they are.
// PACKS: "true" | "false", whether ammo packs are emptied.
// STEP: "check" only reports. "throw" moves rounds with a failure halfway through, after which nothing may have changed, also
// not on the server. "run" unloads.
// OUT: file that lists every item in the stash as id|parent|slot|x|y|rotation|stack, for scripts/Compare-StashDump.py.
using System.Diagnostics;
using System.IO;
using EFT.InventoryLogic;
using FuckThisStash;
using FuckThisStash.Inventory;

const string step = "@@STEP@@";
const string agent = "6b2cec4658152f59ccb0c914";
var menu = Resources.FindObjectsOfTypeAll<TarkovApplication>().First()._menuOperation ?? throw new Exception("The main menu is not ready.");
var controller = (BackEndInventoryController)menu.InventoryController;
if (controller.Profile.ProfileId != agent) throw new Exception("Wrong profile: " + controller.Profile.ProfileId);
var stash = controller.Inventory.Stash;

string[] Dump()
{
    var lines = new List<string>();
    foreach (var item in stash.GetAllItems())
    {
        if (item == stash || item.CurrentAddress == null) continue;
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

// Per type: all rounds, those still loaded, and how many stacks in grids are not full.
Dictionary<string, string> Rounds()
{
    var all = new List<Ammo>();
    foreach (var item in stash.GetAllItems()) if (item is Ammo round) all.Add(round);
    return all.GroupBy(round => round.StringTemplateId).ToDictionary(group => group.Key, group =>
    {
        var stored = group.Where(round => round.CurrentAddress is GridItemAddress).ToList();
        return group.Sum(round => round.StackObjectsCount) + " total, " + group.Where(round => round.CurrentAddress is not GridItemAddress).Sum(round => round.StackObjectsCount) +
            " loaded, " + stored.Count + " stacks, " + stored.Count(round => round.StackObjectsCount < round.StackMaxSize) + " partial";
    });
}

List<string> Holders()
{
    var holders = new List<string>();
    foreach (var item in stash.GetAllItems())
    {
        if (item is Ammo && item.CurrentAddress is not GridItemAddress) holders.Add(item.CurrentAddress.Container.ParentItem.GetIl2CppType().Name + " " + item.CurrentAddress.Container.ParentItem.PinLockState);
    }

    return holders;
}

Settings.UnloadAmmoPacks.Value = @@PACKS@@;
var before = Dump();
var rounds = Rounds();
var loaded = StashActions.FindLoadedAmmo(controller);
switch (step)
{
    case "check":
        return new { plugin = PluginInfo.Version, items = before.Length, loaded.Rounds, holders = loaded.Holders.Count, rounds, all = Holders() };

    case "throw":
    {
        var moves = new List<PlannedMove>();
        var target = stash.Grids[0].FindLocationForItem(loaded.Next[0]);
        moves.Add(new PlannedMove(loaded.Next[0], target));
        // The second item goes to the same cell, which the game refuses after the first one was moved.
        moves.Add(new PlannedMove(loaded.Next[1], target));
        var problem = await LayoutApplier.ApplyAsync(controller, moves);
        return new { problem, client = before.SequenceEqual(Dump()) ? "unchanged" : "CHANGED" };
    }

    case "run":
    {
        var watch = Stopwatch.StartNew();
        await StashActions.UnloadAmmoAsync(controller);
        var ms = watch.ElapsedMilliseconds;
        var after = Dump();
        return new { ms, items = before.Length + " -> " + after.Length, before = rounds, after = Rounds(), left = Holders(), running = StashActions.IsRunning };
    }

    default:
        throw new Exception("Unknown step " + step);
}
