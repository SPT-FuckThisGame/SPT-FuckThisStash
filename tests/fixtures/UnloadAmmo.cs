// Playmode fixture, main menu of the disposable profile with the items of add-loaded-items.py, after LoadPlugin.cs.
// MODE: "run" runs Unload ammo, with ammo packs when PACKS is "true". RULE decides about the container CASE before that: "none"
// leaves it unmanaged, "all" lets everything in, "no-ammo" everything but the rounds in the stash. "confirm" shows the question
// the menu asks. "dump" only writes the report. "result" reads the outcome of the last run.
// The report file lists every item in the stash as id|parent|slot|x|y|rotation|stack, for scripts/Compare-StashDump.py --all.
const string mode = "@@MODE@@";
const string key = "FuckThisStash.UnloadAmmo";
if (mode == "result") return string.Join("\n", ((Dictionary<string, object>)AppDomain.CurrentDomain.GetData(key)).Select(pair => pair.Key + ": " + pair.Value));
const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
var plugin = (Assembly)AppDomain.CurrentDomain.GetData("FuckThisStash.Plugin") ?? throw new Exception("Run LoadPlugin.cs first.");
Type T(string name) => plugin.GetType("FuckThisStash." + name, true);
var appType = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Assembly-CSharp").GetType("EFT.TarkovApplication", true);
var menu = appType.GetField("_menuOperation", any).GetValue(Resources.FindObjectsOfTypeAll(appType).First()) ?? throw new Exception("menu not ready");
var controller = (EFT.InventoryLogic.InventoryController)menu.GetType().GetProperty("InventoryController", any).GetValue(menu);
var stash = controller.Inventory.Stash;
IEnumerable<EFT.InventoryLogic.Item> All() => EFT.InventoryLogic.ItemExtensions.GetAllItems(stash);

string Dump()
{
    var lines = All().Where(item => item != stash).Select(item =>
    {
        var container = item.CurrentAddress.Container;
        var place = item.CurrentAddress is EFT.InventoryLogic.GridItemAddress address
            ? address.LocationInGrid.x + "|" + address.LocationInGrid.y + "|" + (int)address.LocationInGrid.r
            : "-1|-1|0";
        return item.Id + "|" + container.ParentItem.Id + "|" + container.ID + "|" + place + "|" + item.StackObjectsCount;
    }).OrderBy(line => line, StringComparer.Ordinal).ToArray();
    System.IO.File.WriteAllLines("@@OUT@@", lines);
    return lines.Length + " items";
}

// Rounds per type, first the total, then what is still in something, then the stacks in grids.
string Rounds() => string.Join("; ", All().OfType<EFT.InventoryLogic.Ammo>().GroupBy(round => round.StringTemplateId).OrderBy(group => group.Key).Select(group =>
    group.Key + " " + group.Sum(round => round.StackObjectsCount) + " total, " +
    group.Where(round => round.CurrentAddress is not EFT.InventoryLogic.GridItemAddress).Sum(round => round.StackObjectsCount) + " loaded, stacks " +
    string.Join("+", group.Where(round => round.CurrentAddress is EFT.InventoryLogic.GridItemAddress).Select(round => round.StackObjectsCount).OrderByDescending(count => count))));
string Holders() => string.Join("; ", All().OfType<EFT.InventoryLogic.Ammo>().Where(round => round.CurrentAddress is not EFT.InventoryLogic.GridItemAddress)
    .Select(round => round.CurrentAddress.Container.ParentItem).Distinct().Select(holder => holder.GetType().Name + " " + holder.PinLockState + " in " + holder.CurrentAddress.Container.ParentItem.GetType().Name));

if (mode == "dump") return Dump() + "\n" + Rounds() + "\n" + Holders();
var state = new Dictionary<string, object> { ["done"] = false, ["before"] = Rounds(), ["holders before"] = Holders(),
    ["packs before"] = All().OfType<EFT.InventoryLogic.AmmoBox>().Count() };
var store = T("Rules.RuleStore").GetMethod("For", any).Invoke(null, new object[] { controller.Profile.ProfileId });
var ruleType = T("Rules.ContainerRule");
var pairType = typeof(KeyValuePair<,>).MakeGenericType(typeof(string), ruleType);
var pairs = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(pairType));
var rule = Activator.CreateInstance(ruleType, true);
ruleType.GetProperty("Enabled", any).SetValue(rule, "@@RULE@@" != "none");
if ("@@RULE@@" == "no-ammo") foreach (var round in All().OfType<EFT.InventoryLogic.Ammo>()) ((IDictionary<string, bool>)ruleType.GetProperty("Items", any).GetValue(rule))[round.StringTemplateId] = false;
pairs.Add(Activator.CreateInstance(pairType, "@@CASE@@", rule));
store.GetType().GetMethods(any).First(m => m.Name == "Set" && m.GetParameters().Length == 1).Invoke(store, new object[] { pairs });
var packs = T("Settings").GetField("UnloadAmmoPacks", any).GetValue(null);
packs.GetType().GetProperty("Value").SetValue(packs, @@PACKS@@);

if (mode == "confirm")
{
    T("UI.StashMenu").GetMethod("ConfirmUnloadAmmo", any).Invoke(null, new object[] { controller });
    return string.Join("\n", Resources.FindObjectsOfTypeAll<TMPro.TMP_Text>().Where(text => text.isActiveAndEnabled && text.text.Contains("rounds")).Select(text => text.text));
}

var log = (List<string>)AppDomain.CurrentDomain.GetData("FuckThisStash.Log");
int logged;
lock (log) logged = log.Count;
AppDomain.CurrentDomain.SetData(key, state);
var watch = System.Diagnostics.Stopwatch.StartNew();
((System.Threading.Tasks.Task)T("Inventory.StashActions").GetMethod("UnloadAmmoAsync", any).Invoke(null, new object[] { controller })).ContinueWith(task =>
{
    state["ms"] = watch.ElapsedMilliseconds;
    state["result"] = task.IsFaulted ? task.Exception.ToString() : "ok";
    state["after"] = Rounds();
    state["holders after"] = Holders();
    state["packs after"] = All().OfType<EFT.InventoryLogic.AmmoBox>().Count();
    lock (log) state["log"] = string.Join(" / ", log.Skip(logged));
    state["report"] = Dump();
    state["done"] = true;
}, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
return "started";
