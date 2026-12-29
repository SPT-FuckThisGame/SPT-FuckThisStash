// Playmode fixture, main menu, disposable profile: gives every backpack in the stash a FoldableComponent, as the Foldables mod
// does, so that folding and opening packs can be tested without that mod. Folds the empty loose ones. The server accepts
// fold requests for any item. Sizes are only reduced in width; Foldables also reduces the height.
// The game only resizes weapons, so ResizePrefix does what Foldables does for packs. Needs LoadPlugin.cs first.
static bool ResizePrefix(EFT.InventoryLogic.Item item, EFT.InventoryLogic.ItemManipulator.EResizeAction resizeAction, bool simulate, ref Diz.LanguageExtensions.OperationResult<EFT.InventoryLogic.ResizeResult> __result)
{
    if (!(item is EFT.InventoryLogic.Backpack pack) || (resizeAction != EFT.InventoryLogic.ItemManipulator.EResizeAction.Fold && resizeAction != EFT.InventoryLogic.ItemManipulator.EResizeAction.Unfold)) return true;
    var size = pack.CalculateExtraSize(pack.GetItemComponent<EFT.InventoryLogic.FoldableComponent>(), resizeAction == EFT.InventoryLogic.ItemManipulator.EResizeAction.Fold).Apply(pack.Width, pack.Height);
    var resized = EFT.InventoryLogic.ItemManipulator.Resize(pack, pack.CalculateCellSize(), size, simulate);
    if (resized.Succeeded) __result = new EFT.InventoryLogic.ResizeResult(item, item.Parent, resizeAction, simulate ? null : new List<EFT.InventoryLogic.Item> { item }, resized.Value);
    else __result = resized.Error;
    return false;
}

const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
var appType = typeof(EFT.InventoryLogic.Item).Assembly.GetType("EFT.TarkovApplication", true);
var menu = appType.GetField("_menuOperation", any).GetValue(Resources.FindObjectsOfTypeAll(appType).First());
var controller = (EFT.InventoryLogic.InventoryController)menu.GetType().GetProperty("InventoryController", any).GetValue(menu);
var prefix = MethodBase.GetCurrentMethod().DeclaringType.GetMethods(any).First(m => m.Name.Contains("ResizePrefix"));
var harmonyAssembly = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "0Harmony");
var harmony = Activator.CreateInstance(harmonyAssembly.GetType("HarmonyLib.Harmony", true), "fuckthisstash.fixture.fold");
var harmonyMethod = harmonyAssembly.GetType("HarmonyLib.HarmonyMethod", true).GetConstructor(new[] { typeof(MethodInfo) }).Invoke(new object[] { prefix });
var original = typeof(EFT.InventoryLogic.ItemManipulator).GetMethod("Resize_Helper", any);
harmony.GetType().GetMethods().First(m => m.Name == "Patch").Invoke(harmony, new[] { original, harmonyMethod, null, null, null, null }.Take(harmony.GetType().GetMethods().First(m => m.Name == "Patch").GetParameters().Length).ToArray());
var changed = 0;
var folded = 0;
void Visit(EFT.InventoryLogic.CompoundItem container)
{
    foreach (var grid in container.Grids)
        foreach (var item in grid.Items.OfType<EFT.InventoryLogic.CompoundItem>().ToList())
        {
            Visit(item);
            if (!(item is EFT.InventoryLogic.Backpack) || item.Width < 2 || item.Components.OfType<EFT.InventoryLogic.FoldableComponent>().Any()) continue;
            var component = new EFT.InventoryLogic.FoldableComponent(item, new EFT.InventoryLogic.PistolTemplate { Foldable = true, FoldedSlot = "", SizeReduceRight = item.Width - 1 });
            item.Components.Add(component);
            changed++;
            if (container != controller.Inventory.Stash || item.Grids.Any(g => g.ItemCollection.Count > 0)) continue;
            if (!EFT.InventoryLogic.ItemManipulator.Fold(component, true, false).Failed) folded++;
        }
}
Visit(controller.Inventory.Stash);
return changed + " backpacks can fold, " + folded + " folded";
