// Playmode fixture, main menu of the disposable profile. Moves items through LayoutApplier and reports what the client holds.
// MODE: "cross" one container that moves and receives in the same request; "mirror" every grid mirrored; "dump" only report.
// The report file lists every stash item as id|parent|slot|x|y|rotation|stack, for comparison with the server's saved profile.
const string mode = "@@MODE@@";
Assembly.LoadFrom("@@SPT@@/BepInEx/core/BepInEx.dll");
Assembly.LoadFrom("@@SPT@@/BepInEx/core/0Harmony.dll");
var plugin = Assembly.Load(System.IO.File.ReadAllBytes("@@BIN@@/FuckThisStash.dll"));
const string patchKey = "FuckThisStash.Patches";
if (AppDomain.CurrentDomain.GetData(patchKey) == null)
{
    // One set of patches per Play session; they belong to the plugin copy that is loaded with them, so that copy is reused below.
    var harmonyType = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "0Harmony").GetType("HarmonyLib.Harmony", true);
    var harmony = Activator.CreateInstance(harmonyType, "fuckthisstash.fixture");
    var patchClass = plugin.GetType("FuckThisStash.Patches.BatchEventsPatch", true);
    var processor = harmonyType.GetMethod("CreateClassProcessor", new[] { typeof(Type) }).Invoke(harmony, new object[] { patchClass });
    processor.GetType().GetMethod("Patch", Type.EmptyTypes).Invoke(processor, null);
    AppDomain.CurrentDomain.SetData(patchKey, plugin);
}
plugin = (Assembly)AppDomain.CurrentDomain.GetData(patchKey);
var moveType = plugin.GetType("FuckThisStash.Inventory.PlannedMove", true);
var applier = plugin.GetType("FuckThisStash.Inventory.LayoutApplier", true);
const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

var game = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Assembly-CSharp");
var appType = game.GetType("EFT.TarkovApplication", true);
var app = Resources.FindObjectsOfTypeAll(appType).First();
var menu = appType.GetField("_menuOperation", any).GetValue(app) ?? throw new Exception("menu not ready");
var controller = (EFT.InventoryLogic.InventoryController)menu.GetType().GetProperty("InventoryController", any).GetValue(menu);
var stash = controller.Inventory.Stash;

IEnumerable<EFT.InventoryLogic.CompoundItem> Containers(EFT.InventoryLogic.CompoundItem root)
{
    yield return root;
    foreach (var grid in root.Grids)
        foreach (var child in grid.Items.OfType<EFT.InventoryLogic.CompoundItem>().Where(c => c.Grids.Length > 0).ToList())
            foreach (var nested in Containers(child)) yield return nested;
}

IEnumerable<EFT.InventoryLogic.Item> Parents(EFT.InventoryLogic.Item item)
{
    // The root's OwnerItself address names the root as its own parent: without the type check this never ends and hangs the Editor.
    for (var a = item.CurrentAddress; a != null && !(a is EFT.InventoryLogic.OwnerItself); a = a.Container.ParentItem.CurrentAddress) yield return a.Container.ParentItem;
}

string Dump()
{
    var lines = new List<string>();
    foreach (var container in Containers(stash))
        foreach (var grid in container.Grids)
            foreach (var item in grid.Items)
            {
                var l = grid.GetItemLocation(item);
                lines.Add(item.Id + "|" + container.Id + "|" + grid.ID + "|" + l.x + "|" + l.y + "|" + (int)l.r + "|" + item.StackObjectsCount);
            }
    lines.Sort(StringComparer.Ordinal);
    System.IO.File.WriteAllLines("@@OUT@@", lines);
    return lines.Count + " items";
}

if (mode == "dump") return Dump();

var moves = new List<(EFT.InventoryLogic.Item item, EFT.InventoryLogic.Grid grid, LocationInGrid location)>();
var note = "";
if (mode == "mirror")
{
    foreach (var container in Containers(stash))
        foreach (var grid in container.Grids)
            foreach (var item in grid.Items)
            {
                var l = grid.GetItemLocation(item);
                var size = item.CalculateRotatedSize(l.r);
                moves.Add((item, grid, new LocationInGrid(grid.GridWidth - size.X - l.x, grid.GridHeight - size.Y - l.y, l.r)));
            }
}
else
{
    // The mover leaves its container for the stash or another container, gives one item away and takes one in, all at once.
    var all = Containers(stash).Skip(1).ToList();
    foreach (var mover in all.Where(c => c.Grids.Length == 1 && c.Grids[0].Items.Any()))
    {
        var give = mover.Grids[0].Items.FirstOrDefault(i => !(i is EFT.InventoryLogic.CompoundItem c && c.Grids.Length > 0));
        if (give == null) continue;
        var giveAt = mover.Grids[0].GetItemLocation(give);
        var target = all.FirstOrDefault(c => c != mover && c != mover.Parent.Container.ParentItem && !Parents(c).Contains(mover) && c.Grids.Any(g => g.FindLocationForItem(mover) != null));
        if (target == null) continue;
        var take = stash.Grids[0].Items.FirstOrDefault(i => i != mover && i != target && !Parents(target).Contains(i) && !Parents(mover).Contains(i)
            && !(i is EFT.InventoryLogic.CompoundItem c && c.Grids.Length > 0)
            && i.CalculateCellSize().Equals(give.CalculateCellSize()) && mover.Grids[0].CheckCompatibility(i));
        if (take == null) continue;
        var takeAt = stash.Grids[0].GetItemLocation(take);
        var targetGrid = target.Grids.First(g => g.FindLocationForItem(mover) != null);
        moves.Add((mover, targetGrid, targetGrid.FindLocationForItem(mover).LocationInGrid));
        moves.Add((take, mover.Grids[0], new LocationInGrid(giveAt.x, giveAt.y, giveAt.r)));
        moves.Add((give, stash.Grids[0], new LocationInGrid(takeAt.x, takeAt.y, takeAt.r)));
        note = "mover " + mover.Id + " depth " + Parents(mover).Count() + " -> " + target.Id + ", take " + take.Id + ", give " + give.Id + "; ";
        break;
    }
    if (moves.Count == 0) throw new Exception("no candidate found");
}

var listType = typeof(List<>).MakeGenericType(moveType);
var planned = (System.Collections.IList)Activator.CreateInstance(listType);
foreach (var m in moves) planned.Add(Activator.CreateInstance(moveType, any, null, new object[] { m.item, m.grid.CreateItemAddress(m.location) }, null));

var watch = System.Diagnostics.Stopwatch.StartNew();
var error = applier.GetMethod("Simulate", any).Invoke(null, new object[] { stash, controller, planned });
var simulateMs = watch.ElapsedMilliseconds;
if (error != null) return "simulate failed: " + error;
var untouched = moves.Count(m => m.item.CurrentAddress == null);
watch.Restart();
var task = (System.Threading.Tasks.Task<Comfort.Common.IResult>)applier.GetMethod("ApplyAsync", any).Invoke(null, new object[] { controller, planned });
var state = new Dictionary<string, object> { ["info"] = note + moves.Count + " moves, simulate " + simulateMs + " ms, detached after simulate " + untouched };
AppDomain.CurrentDomain.SetData("FuckThisStash.SingleRequest", state);
task.ContinueWith(t => { state["ms"] = watch.ElapsedMilliseconds; state["result"] = t.IsFaulted ? t.Exception.ToString() : t.Result.Succeed + " " + t.Result.Error; });
return state["info"] + ", completed synchronously " + task.IsCompleted;
