using System;
using System.Collections.Generic;
using System.Linq;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using FuckThisStash.Inventory;
using FuckThisStash.Rules;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace FuckThisStash.UI;

/// <summary>The right-click menus of the sort and Organize buttons.</summary>
/// <remarks>
/// Objects of this class are never collected, because its base is neither a component nor a plain object. A menu
/// therefore lets go of its entries, which refer to the inventory, as soon as it is closed.
/// </remarks>
internal sealed class StashMenu : BaseEmptyContextInteractions
{
    /// <summary>Used by the interop to wrap an existing object.</summary>
    public StashMenu(IntPtr pointer)
        : base(pointer)
    {
    }

    private StashMenu(ItemUiContext context)
        : base(ClassInjector.DerivedConstructorPointer<StashMenu>())
    {
        ClassInjector.DerivedConstructorBody(this);
        ClassInjector.InvokeBaseConstructor(this, context);
    }

    public override bool HasIcons => false;

    internal static void OpenForSort(InventoryController controller, CompoundItem container, Vector2 position)
    {
        if (StashActions.IsRunning) return;
        var menu = new StashMenu(ItemUiContext.Instance);
        menu.Add("SortByValue", "Sort by value", () => StashActions.SortAsync(controller, container, SortOption.MostValuableFirst));
        menu.Add("SortByWeight", "Sort by weight", () => StashActions.SortAsync(controller, container, SortOption.HeaviestFirst));
        if (StashActions.CanUndo) menu.Add("Undo", "Undo last run", () => StashActions.UndoAsync(controller));
        if (container is not Stash) menu.Add("Manage", "Manage container", () => RuleWindow.Open(controller, container));
        menu.Show(position);
    }

    internal static void OpenForOrganize(InventoryController controller, Vector2 position)
    {
        if (StashActions.IsRunning) return;
        var context = ItemUiContext.Instance;
        var stash = controller.Inventory.Stash;
        var rules = RuleStore.For(controller.Profile.ProfileId);
        var containers = stash.GetAllItems().Where(item => item != stash && Containers.HasGrids(item)).ToArray();
        var menu = new StashMenu(context);
        menu.Add("Flatten", "Flatten guns", () => ConfirmFlatten(controller));
        menu.Add("UnloadAmmo", "Unload ammo", () => ConfirmUnloadAmmo(controller));
        var unmanaged = containers.Where(item => rules.FindEnabled(item.Id) == null).ToArray();
        AddManageAll("ManageCases", "cases", unmanaged.Where(item => !IsWearable(item)).ToArray());
        AddManageAll("ManagePacks", "backpacks and rigs", unmanaged.Where(IsWearable).ToArray());
        if (unmanaged.Length < containers.Length)
        {
            menu.Add("UnmanageAll", "Stop managing containers", () => context.ShowMessageWindow(
                "Stop managing all containers? Their rules are kept.",
                () => SetEnabled(rules, containers.Except(unmanaged), enabled: false), () => { }));
        }

        menu.Show(position);

        void AddManageAll(string id, string kind, Item[] items)
        {
            if (items.Length == 0) return;
            menu.Add(id, $"Manage all {kind} ({items.Length} more)", () => context.ShowMessageWindow(
                $"Manage {items.Length} more {kind} in the stash? Those without rules accept everything the game allows. Nothing is moved until you press Organize.",
                () => SetEnabled(rules, items, enabled: true), () => { }));
        }
    }

    private static void ConfirmFlatten(InventoryController controller)
    {
        var plan = StashActions.PreviewFlatten(controller);
        if (plan == null)
        {
            NotificationManager.DisplayMessageNotification("No gun in the stash would save space by taking parts off.");
            return;
        }

        ItemUiContext.Instance.ShowMessageWindow(
            $"Take {plan.PartCount} parts off {plan.Choices.Count} guns? This saves {plan.SavedCells} cells. The stash is organized afterwards. Pinned and locked guns stay as they are.",
            () => StashActions.FlattenAllAsync(controller), () => { });
    }

    private void Show(Vector2 position)
    {
        var contextMenu = ItemUiContext.Instance.ContextMenu;
        Action onClosed = null;
        onClosed = () =>
        {
            contextMenu.OnMenuClosed._onChange -= onClosed;
            Release();
        };
        contextMenu.OnMenuClosed._onChange += onClosed;
        contextMenu.Show<EEmptyEnum>(position, this, null, (Item)null);
    }

    /// <remarks>The game runs a clicked entry before it closes the menu, and a pending question keeps its own reference to what it needs.</remarks>
    private void Release()
    {
        _dynamicInteractions.Clear();
        UIContext = null;
    }

    private static void ConfirmUnloadAmmo(InventoryController controller)
    {
        var loaded = StashActions.FindLoadedAmmo(controller);
        if (loaded.Rounds == 0)
        {
            NotificationManager.DisplayMessageNotification("Nothing in the stash is loaded.");
            return;
        }

        var magazines = loaded.Holders.Count(holder => holder is Magazine);
        var packs = loaded.Holders.Count(holder => holder is AmmoBox);
        var sources = $"Magazines: {magazines}. Guns with a round in the chamber: {loaded.Holders.Count - magazines - packs}.";
        if (packs > 0) sources += $" Ammo packs: {packs}, which are thrown away once empty.";
        ItemUiContext.Instance.ShowMessageWindow(
            $"Unload {loaded.Rounds} rounds? {sources} Stacks are merged and the stash is organized afterwards. The rounds can't be put back with Undo. Pinned and locked items stay loaded.",
            () => StashActions.UnloadAmmoAsync(controller), () => { });
    }

    private static bool IsWearable(Item item) => item is Backpack or Vest;

    private static void SetEnabled(RuleStore rules, IEnumerable<Item> containers, bool enabled)
    {
        rules.Set(containers.Select(container =>
        {
            var rule = rules.Find(container.Id)?.Clone() ?? new ContainerRule();
            rule.Enabled = enabled;
            return new KeyValuePair<string, ContainerRule>(container.Id, rule);
        }));
    }

    // The key doubles as the caption: the game shows it untranslated when it has no text for it.
    private void Add(string id, string caption, Action action) => AddDynamicInteraction(id, caption, action);
}
