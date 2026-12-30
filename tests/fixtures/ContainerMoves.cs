// Playmode fixture, main menu of the disposable profile, after LoadPlugin.cs. The result is in the AppDomain under
// "FuckThisStash.ContainerMoves"; read it with MODE "result".
// MODE: "in" moves up to 200 items from anywhere in the stash into one container within one request. The inventory-wide
// listeners must hear of it once. "back" undoes it. "worn" moves an item from the character to the stash, for which they
// must hear every event. "organize" manages every container and organizes, "undo" undoes that. "dump" only writes the report.
// The report file lists every stash item as id|parent|slot|x|y|rotation|stack.
const string mode = "@@MODE@@";
const string key = "FuckThisStash.ContainerMoves";
if (mode == "result") return string.Join("\n", ((Dictionary<string, object>)AppDomain.CurrentDomain.GetData(key)).Select(pair => pair.Key + ": " + pair.Value));
const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
var plugin = (Assembly)AppDomain.CurrentDomain.GetData("FuckThisStash.Plugin") ?? throw new Exception("Run LoadPlugin.cs first.");
Type T(string name) => plugin.GetType("FuckThisStash." + name, true);
var appType = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Assembly-CSharp").GetType("EFT.TarkovApplication", true);
var menu = appType.GetField("_menuOperation", any).GetValue(Resources.FindObjectsOfTypeAll(appType).First()) ?? throw new Exception("menu not ready");
var controller = (EFT.InventoryLogic.InventoryController)menu.GetType().GetProperty("InventoryController", any).GetValue(menu);
var stash = controller.Inventory.Stash;

bool IsContainer(EFT.InventoryLogic.Item item) => item is EFT.InventoryLogic.CompoundItem c && c.Grids.Length > 0;
IEnumerable<EFT.InventoryLogic.Item> All(EFT.InventoryLogic.CompoundItem root)
{
    foreach (var grid in root.Grids)
        foreach (var item in grid.Items.ToList())
        {
            yield return item;
            if (IsContainer(item)) foreach (var nested in All((EFT.InventoryLogic.CompoundItem)item)) yield return nested;
        }
}

string Dump()
{
    var lines = All(stash).Select(item =>
    {
        var grid = (EFT.InventoryLogic.Grid)item.CurrentAddress.Container;
        var at = grid.GetItemLocation(item);
        return item.Id + "|" + grid.ParentItem.Id + "|" + grid.ID + "|" + at.x + "|" + at.y + "|" + (int)at.r + "|" + item.StackObjectsCount;
    }).OrderBy(line => line, StringComparer.Ordinal).ToArray();
    System.IO.File.WriteAllLines("@@OUT@@", lines);
    return lines.Length + " items";
}

if (mode == "dump") return Dump();
var state = new Dictionary<string, object> { ["mode"] = mode, ["done"] = false };
int adds = 0, removes = 0;
Action<EFT.InventoryLogic.AddItemEventArgs> onAdd = _ => adds++;
Action<EFT.InventoryLogic.RemoveItemEventArgs> onRemove = _ => removes++;
controller.AddItemEvent += onAdd;
controller.RemoveItemEvent += onRemove;
var watch = System.Diagnostics.Stopwatch.StartNew();
void Finish(System.Threading.Tasks.Task task)
{
    state["ms"] = watch.ElapsedMilliseconds;
    controller.AddItemEvent -= onAdd;
    controller.RemoveItemEvent -= onRemove;
    var result = task.IsFaulted ? null : task.GetType().GetProperty("Result")?.GetValue(task) as Comfort.Common.IResult;
    state["result"] = task.IsFaulted ? task.Exception.ToString() : result == null ? "ok" : result.Succeed + " " + result.Error;
    state["events"] = adds + " adds, " + removes + " removes";
    state["report"] = Dump();
    state["done"] = true;
}

if (mode == "organize" || mode == "undo")
{
    if (mode == "organize")
    {
        var store = T("Rules.RuleStore").GetMethod("For", any).Invoke(null, new object[] { controller.Profile.ProfileId });
        var ruleType = T("Rules.ContainerRule");
        var pairType = typeof(KeyValuePair<,>).MakeGenericType(typeof(string), ruleType);
        var pairs = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(pairType));
        foreach (var item in All(stash).Where(IsContainer))
        {
            var rule = Activator.CreateInstance(ruleType, true);
            ruleType.GetProperty("Enabled", any).SetValue(rule, true);
            pairs.Add(Activator.CreateInstance(pairType, item.Id, rule));
        }

        store.GetType().GetMethods(any).First(m => m.Name == "Set" && m.GetParameters().Length == 1).Invoke(store, new object[] { pairs });
        state["containers"] = pairs.Count;
    }

    var method = T("Inventory.StashActions").GetMethods(any).First(m => m.Name == (mode == "undo" ? "UndoAsync" : "OrganizeAsync") && m.GetParameters().Length == 1);
    AppDomain.CurrentDomain.SetData(key, state);
    ((System.Threading.Tasks.Task)method.Invoke(null, new object[] { controller })).ContinueWith(Finish, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
    return "started";
}

var moves = new List<(EFT.InventoryLogic.Item Item, EFT.InventoryLogic.ItemAddress To)>();
const string backKey = key + ".Back";
if (mode == "back") moves.AddRange((List<(EFT.InventoryLogic.Item, EFT.InventoryLogic.ItemAddress)>)AppDomain.CurrentDomain.GetData(backKey));
else if (mode == "worn")
{
    var item = controller.Inventory.Equipment.Slots.Select(slot => slot.ContainedItem).OfType<EFT.InventoryLogic.CompoundItem>().Where(worn => worn.Grids.Length > 0)
        .SelectMany(worn => worn.Grids).SelectMany(grid => grid.Items).First(content => stash.Grids[0].FindLocationForItem(content) != null);
    moves.Add((item, stash.Grids[0].FindLocationForItem(item)));
}
else
{
    var single = new Func<EFT.InventoryLogic.Item, bool>(item => !IsContainer(item) && item.CalculateCellSize().X == 1 && item.CalculateCellSize().Y == 1);
    var target = All(stash).Where(IsContainer).Cast<EFT.InventoryLogic.CompoundItem>().Where(c => c.Grids.Length == 1)
        .OrderByDescending(c => c.Grids[0].GridWidth * c.Grids[0].GridHeight - c.Grids[0].Items.Sum(i => i.CalculateCellSize().X * i.CalculateCellSize().Y)).First();
    var grid = target.Grids[0];
    var taken = new HashSet<(int, int)>();
    foreach (var item in grid.Items)
    {
        var at = grid.GetItemLocation(item);
        var size = item.CalculateRotatedSize(at.r);
        for (var x = 0; x < size.X; x++) for (var y = 0; y < size.Y; y++) taken.Add((at.x + x, at.y + y));
    }

    var free = new Queue<(int X, int Y)>(from y in Enumerable.Range(0, grid.GridHeight) from x in Enumerable.Range(0, grid.GridWidth) where !taken.Contains((x, y)) select (x, y));
    foreach (var item in All(stash).Where(item => single(item) && item.CurrentAddress.Container != grid && grid.CheckCompatibility(item)).Take(Math.Min(200, free.Count)).ToList())
    {
        var cell = free.Dequeue();
        moves.Add((item, grid.CreateItemAddress(new LocationInGrid(cell.X, cell.Y, ItemRotation.Horizontal))));
    }

    state["target"] = target.Id + ", " + moves.Select(move => move.Item.CurrentAddress.Container.ParentItem).Distinct().Count() + " sources";
}

if (moves.Count == 0) throw new Exception("nothing to move");
if (mode != "back") AppDomain.CurrentDomain.SetData(backKey, moves.Select(move => (move.Item, move.Item.CurrentAddress)).ToList());
var moveType = T("Inventory.PlannedMove");
var planned = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(moveType));
foreach (var move in moves) planned.Add(Activator.CreateInstance(moveType, any, null, new object[] { move.Item, move.To }, null));
var applier = T("Inventory.LayoutApplier");
var error = applier.GetMethod("Simulate", any).Invoke(null, new object[] { stash, controller, planned });
if (error != null) throw new Exception("simulate failed: " + error);
state["moves"] = moves.Count;
AppDomain.CurrentDomain.SetData(key, state);
watch.Restart();
((System.Threading.Tasks.Task)applier.GetMethod("ApplyAsync", any).Invoke(null, new object[] { controller, planned })).ContinueWith(Finish, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
return "started";
