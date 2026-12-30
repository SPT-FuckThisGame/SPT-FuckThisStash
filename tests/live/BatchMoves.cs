// DevBridge snippet, main menu, agent profile only: tests BatchMoveOperation against the running game and server.
// STEP: "check" | "mirror" | "throw-remove" | "throw-add" | "desync" | "restore" | "nested" | "worn" | "sort-undo" | "flatten-undo".
//! noncollectible
// OUT: file that lists every item in the stash as id|parent|slot|x|y|rotation|stack, for scripts/Compare-StashDump.py.
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using EFT.InventoryLogic;
using FuckThisStash;
using FuckThisStash.Inventory;
using HarmonyLib;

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

// Every item of the stash grid at the mirrored place. Applied twice, everything is back.
List<PlannedMove> Mirror()
{
    var grid = stash.Grids[0];
    return grid.Items.ToList().Select(item =>
    {
        var at = grid.GetItemLocation(item);
        var size = item.CalculateRotatedSize(at.r);
        return new PlannedMove(item, grid.CreateItemAddress(new LocationInGrid(grid.GridWidth - size.X - at.x, grid.GridHeight - size.Y - at.y, at.r)));
    }).ToList();
}

string Differences(string[] before, string[] after) => before.SequenceEqual(after) ? "none" : before.Except(after).Count() + " items differ";

// Remembers the operations LayoutApplier released, to look at what they still refer to.
var harmony = new Harmony("fuckthisstash.live-test");
harmony.Patch(AccessTools.Method(typeof(BatchMoveOperation), nameof(BatchMoveOperation.Release)), postfix: new HarmonyMethod(typeof(Released), nameof(Released.Remember)));
string StillHeld() => Released.Operations.Count == 0 ? "NOTHING WAS RELEASED" : string.Join("; ", Released.Operations.Select(operation =>
{
    var held = typeof(BatchMoveOperation).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
        .Where(field => !field.FieldType.IsValueType && field.GetValue(operation) != null).Select(field => field.Name).ToList();
    if (operation.Controller != null) held.Add("Controller");
    return held.Count == 0 ? "nothing" : string.Join(",", held);
}));

var addEvents = 0;
var removeEvents = 0;
Action<AddItemEventArgs> onAdd = _ => addEvents++;
Action<RemoveItemEventArgs> onRemove = _ => removeEvents++;
controller.AddItemEvent += onAdd;
controller.RemoveItemEvent += onRemove;
var settings = (Settings.MergeStacks.Value, Settings.FoldWeapons.Value);
try
{
    var before = Dump();
    switch (step)
    {
        case "check":
            return new { plugin = PluginInfo.Version, items = before.Length, loose = stash.Grids[0].Items.Count(), running = StashActions.IsRunning };

        case "mirror":
        {
            var moves = Mirror();
            var simulated = LayoutApplier.Simulate(stash, controller, moves);
            var afterSimulation = Differences(before, Dump());
            var watch = Stopwatch.StartNew();
            var problem = await LayoutApplier.ApplyAsync(controller, moves);
            var first = watch.ElapsedMilliseconds;
            var misplaced = moves.Count(move => !move.To.Equals(move.Item.CurrentAddress));
            var events = (addEvents, removeEvents);
            Dump();
            return new { moves = moves.Count, simulated = simulated?.ToString(), afterSimulation, problem, ms = first, misplaced, events = events.ToString(), held = StillHeld() };
        }

        case "throw-remove":
        case "throw-add":
        {
            // ApplyAsync reads the moves twice before the game calls back, then once to remove and once to add.
            var moves = new Bomb(Mirror(), step == "throw-remove" ? 3 : 4);
            var problem = await LayoutApplier.ApplyAsync(controller, moves);
            return new { exploded = moves.HasExploded, problem, client = Differences(before, Dump()), events = (addEvents, removeEvents).ToString(),
                BatchMoveOperation.HoldsListeners, held = StillHeld() };
        }

        case "desync":
        {
            // The same failure without LayoutApplier, to see what the server is left with. "restore" has to follow.
            var moves = new Bomb(Mirror(), 3);
            var operation = new BatchMoveOperation(controller, moves);
            var result = await LayoutApplier.RunAsync(callback => controller.Execute(operation, callback));
            operation.Release();
            return new { exploded = moves.HasExploded, result.Succeed, result.Error, client = Differences(before, Dump()) };
        }

        case "restore":
            return await LayoutApplier.TryRestoreServerAsync(controller,
                stash.Grids[0].Items.ToList().Select(item => new PlannedMove(item, item.CurrentAddress)).ToList());

        case "nested":
        {
            // A container moves and takes items in within one request, then a second request takes all of it back.
            var grid = stash.Grids[0];
            var pack = grid.Items.ToList().OfType<CompoundItem>().First(item => Containers.HasGrids(item) && item.Grids[0].Items.Count() == 0);
            var content = stash.GetAllItems().Where(item => item is not CompoundItem && item is not Money && item.CurrentAddress is GridItemAddress &&
                item.CalculateCellSize().X == 1 && item.CalculateCellSize().Y == 1 && pack.Grids[0].CheckCompatibility(item)).Take(150).ToList();
            var moves = new List<PlannedMove> { new(pack, grid.FindLocationForItem(pack)) };
            for (var i = 0; i < content.Count; i++) moves.Add(new PlannedMove(content[i], pack.Grids[0].CreateItemAddress(new LocationInGrid(i % pack.Grids[0].GridWidth, i / pack.Grids[0].GridWidth, ItemRotation.Horizontal))));
            var undo = new UndoRecord();
            var remember = undo.PrepareLayout(controller, moves);
            var simulated = LayoutApplier.Simulate(stash, controller, moves);
            var watch = Stopwatch.StartNew();
            var problem = simulated == null ? await LayoutApplier.ApplyAsync(controller, moves) : simulated.ToString();
            var ms = watch.ElapsedMilliseconds;
            if (problem != null) return new { problem };
            remember();
            var inside = pack.Grids[0].Items.Count();
            var state = (undo.IsCurrent(), undo.IsBlocked()).ToString();
            Dump();
            File.Copy("@@OUT@@", "@@OUT@@.moved", true);
            var undone = await undo.RunAsync(async back => await LayoutApplier.ApplyAsync(controller, back) == null);
            return new { moves = moves.Count, ms, inside, state, undone, client = Differences(before, Dump()), events = (addEvents, removeEvents).ToString(), held = StillHeld() };
        }

        case "worn":
        {
            // Into the secure container and back. The inventory-wide listeners have to hear of both.
            var secured = (CompoundItem)controller.Inventory.Equipment.GetSlot(EquipmentSlot.SecuredContainer).ContainedItem;
            var item = stash.Grids[0].Items.ToList().First(candidate => candidate is not CompoundItem && candidate is not Money &&
                secured.Grids[0].CheckCompatibility(candidate) && secured.Grids[0].FindLocationForItem(candidate) != null);
            var origin = item.CurrentAddress;
            var there = await LayoutApplier.ApplyAsync(controller, new[] { new PlannedMove(item, secured.Grids[0].FindLocationForItem(item)) });
            var inside = item.CurrentAddress.Container.ParentItem == secured;
            var back = await LayoutApplier.ApplyAsync(controller, new[] { new PlannedMove(item, origin) });
            return new { item = item.StringTemplateId, there, inside, back, client = Differences(before, Dump()), events = (addEvents, removeEvents).ToString(), held = StillHeld() };
        }

        case "sort-undo":
        case "flatten-undo":
        {
            Settings.MergeStacks.Value = Settings.FoldWeapons.Value = false;
            var gun = stash.Grids[0].Items.ToList().OfType<Weapon>().First(GunFlattener.CanFlatten);
            if (step == "sort-undo") await StashActions.SortAsync(controller, stash);
            else await StashActions.FlattenAsync(controller, gun);
            var changed = Dump();
            var canUndo = StashActions.CanUndo;
            var problem = await LayoutApplier.ApplyAsync(controller, new Bomb(Mirror(), 4));
            var afterFailure = Differences(changed, Dump());
            var canStillUndo = StashActions.CanUndo;
            await StashActions.UndoAsync(controller);
            return new { run = Differences(before, changed), canUndo, problem, afterFailure, canStillUndo, undone = Differences(before, Dump()),
                canUndoTwice = StashActions.CanUndo, held = StillHeld() };
        }

        default:
            throw new Exception("Unknown step " + step);
    }
}
finally
{
    (Settings.MergeStacks.Value, Settings.FoldWeapons.Value) = settings;
    controller.AddItemEvent -= onAdd;
    controller.RemoveItemEvent -= onRemove;
    harmony.UnpatchSelf();
    Released.Operations.Clear();
}

// DevBridge runs this file as the body of a method in a static class. Closing it here makes room for types;
// the unfinished method at the end takes the lines DevBridge appends.
}

private static class Released
{
    internal static readonly List<BatchMoveOperation> Operations = new();

    public static void Remember(BatchMoveOperation __instance) => Operations.Add(__instance);
}

/// <summary>A list of moves that throws in the middle of the nth time it is read.</summary>
private sealed class Bomb : IReadOnlyList<PlannedMove>
{
    private readonly IReadOnlyList<PlannedMove> _moves;
    private readonly int _fatalPass;
    private int _pass;

    internal Bomb(IReadOnlyList<PlannedMove> moves, int fatalPass)
    {
        _moves = moves;
        _fatalPass = fatalPass;
    }

    internal bool HasExploded { get; private set; }

    public int Count => _moves.Count;

    public PlannedMove this[int index] => _moves[index];

    public IEnumerator<PlannedMove> GetEnumerator()
    {
        var pass = ++_pass;
        for (var i = 0; i < _moves.Count; i++)
        {
            if (pass == _fatalPass && i == _moves.Count / 2)
            {
                HasExploded = true;
                throw new InvalidOperationException("Thrown on purpose by the live test.");
            }

            yield return _moves[i];
        }
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

private static object End()
{
