using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EFT.Communications;
using EFT.InventoryLogic;
using FuckThisStash.Planning;
using FuckThisStash.Rules;

namespace FuckThisStash.Inventory;

/// <summary>The actions behind the buttons: sort, organize, unload, flatten, unload ammo, undo.</summary>
internal static class StashActions
{
    /// <summary>Opened packs free cells, which can make room to open more.</summary>
    private const int MaxPasses = 6;

    private static UndoRecord _undo;

    private static readonly HashSet<string> Unresolved = new();

    /// <summary>Raised after Organize, when <see cref="HasUnresolvedItems"/> may have changed.</summary>
    internal static event Action Organized;

    /// <summary>True while an action runs. Only one can run at a time.</summary>
    internal static bool IsRunning { get; private set; }

    internal static bool CanUndo => !IsRunning && _undo != null && _undo.IsCurrent();

    /// <summary>Whether the last run had to leave items in the container that break its rules.</summary>
    internal static bool HasUnresolvedItems(string containerId) => Unresolved.Contains(containerId);

    internal static int RankOf(Item item) => SortOrderFile.RankOf(ItemKinds.Of(item));

    /// <summary>Merges, folds and sorts the direct contents of a container.</summary>
    /// <param name="only">One-off criterion that replaces the configured order.</param>
    internal static Task SortAsync(InventoryController controller, CompoundItem container, SortOption only = SortOption.Off)
    {
        return RunAsync(async () =>
        {
            await PrepareAsync(controller, () => container.Grids.SelectMany(grid => grid.Items), _ => Settings.FoldPacks.Value);
            await SortContainerAsync(controller, container, Settings.GetSortSettings(only));
        });
    }

    /// <summary>Sorts the loose stash and all managed containers by their rules.</summary>
    internal static Task OrganizeAsync(InventoryController controller) => RunAsync(() => OrganizeAsync(controller, new UndoRecord()));

    /// <summary>Moves everything found in raid from the character to managed containers and the stash.</summary>
    internal static Task UnloadAsync(InventoryController controller)
    {
        return RunAsync(async () =>
        {
            var undo = new UndoRecord();
            var found = CharacterLoot.Find(controller.Inventory.Equipment).Items.Count;
            if (found == 0)
            {
                Inform("Nothing to unload was found in raid.");
                return;
            }

            if (!await UnloadAsync(controller, undo)) return;
            if (Settings.OrganizeAfterUnload.Value)
            {
                await OrganizeAsync(controller, undo);
                if (CharacterLoot.Find(controller.Inventory.Equipment).Items.Count > 0 && !await UnloadAsync(controller, undo)) return;
            }

            var rest = CharacterLoot.Find(controller.Inventory.Equipment);
            var left = rest.Items.Count;
            var inUse = rest.ContainersInUse == 0 ? "" : $" Found-in-raid containers left on you because other items are in them: {rest.ContainersInUse}.";
            if (left == 0) Inform($"Items unloaded: {found}." + inUse);
            else Warn($"Items unloaded: {found - left} of {found}. There is no room for the others." + (Settings.OrganizeAfterUnload.Value ? "" : " Organize may free some.") + inUse);
        });
    }

    /// <summary>The guns that "Flatten guns" would take apart right now, without changing anything.</summary>
    internal static FlattenPlan PreviewFlatten(InventoryController controller) => PlanFlatten(controller, FindGuns(controller))?.Plan;

    /// <summary>Takes the parts off that make guns higher than necessary, then sorts the stash and all managed containers.</summary>
    internal static Task FlattenAllAsync(InventoryController controller)
    {
        return RunAsync(async () =>
        {
            var undo = new UndoRecord();
            if (Settings.FoldWeapons.Value) await ItemFolder.FoldAsync(controller, FindGuns(controller));
            if (await FlattenAsync(controller, FindGuns(controller), undo)) await OrganizeAsync(controller, undo);
        });
    }

    /// <summary>Flattens one gun and leaves the rest of the stash as it is.</summary>
    internal static Task FlattenAsync(InventoryController controller, Weapon gun)
    {
        return RunAsync(() => FlattenAsync(controller, new[] { gun }, new UndoRecord()));
    }

    /// <summary>What "Unload ammo" would empty right now.</summary>
    internal static LoadedAmmo FindLoadedAmmo(InventoryController controller)
    {
        var items = ItemsInScope(controller.Inventory.Stash, RuleStore.For(controller.Profile.ProfileId));
        return LoadedAmmo.Find(items.Where(item => item.PinLockState == EItemPinLockState.Free), Settings.UnloadAmmoPacks.Value);
    }

    /// <summary>
    /// Empties magazines, chambers and, if set, ammo packs, merges the rounds, then sorts the stash and all managed
    /// containers. Undo only covers the sorting, because merged stacks can't be told apart again.
    /// </summary>
    internal static Task UnloadAmmoAsync(InventoryController controller)
    {
        return RunAsync(async () =>
        {
            var found = FindLoadedAmmo(controller).Rounds;
            if (!await TakeRoundsOutAsync(controller)) return;
            await OrganizeAsync(controller, new UndoRecord());

            var left = FindLoadedAmmo(controller).Rounds;
            if (left > 0)
            {
                // Organize may have made room for the rest.
                if (!await TakeRoundsOutAsync(controller)) return;
                var rest = FindLoadedAmmo(controller).Rounds;
                if (rest < left) await OrganizeAsync(controller, new UndoRecord());
                left = rest;
            }

            if (left == 0) Inform($"Rounds unloaded: {found}.");
            else Warn($"Rounds unloaded: {found - left} of {found}. There is no room for the others.");
        });
    }

    internal static Task UndoAsync(InventoryController controller)
    {
        return RunAsync(async () =>
        {
            var undo = _undo;
            _undo = null;
            if (undo == null || !undo.IsCurrent())
            {
                Warn("The stash has changed since, so the last run can't be undone.");
                return;
            }

            if (undo.IsBlocked())
            {
                _undo = undo;
                Warn("Something else lies where the items were before. Move it away to undo the last run.");
                return;
            }

            if (!await undo.RunAsync(moves => SendAsync(controller, controller.Inventory.Stash, moves))) return;
            if (undo.LeftBehind == 0) Inform("Everything is back where it was.");
            else Warn($"Everything is back where it was, except for gear that can't be put on again: {undo.LeftBehind}.");
        });
    }

    #region Steps

    private static async Task<bool> UnloadAsync(InventoryController controller, UndoRecord undo)
    {
        var stash = controller.Inventory.Stash;
        var rules = RuleStore.For(controller.Profile.ProfileId);
        if (Settings.FoldWeapons.Value) await ItemFolder.FoldAsync(controller, CharacterLoot.Find(controller.Inventory.Equipment).Items.Where(item => !Containers.HasGrids(item)));

        // From here to the request nothing is awaited, so the inventory can't change in between.
        var loot = CharacterLoot.Find(controller.Inventory.Equipment).Items;
        var snapshot = SnapshotBuilder.BuildAll(stash, RankOf, null, (container, templates) => Resolve(rules, container, templates), incoming: loot);
        var moves = UnloadPlanner.Plan(snapshot.Stash, Settings.GetSortSettings());
        Plugin.LogDebug($"Unload: {loot.Count} items, {moves.Count} fit, {moves.Count(move => move.Value.Container != snapshot.Stash.Root)} of them into containers");
        return IsUsable(snapshot, moves) && await ApplyLayoutAsync(controller, snapshot, moves, undo);
    }

    /// <returns>Whether parts were taken off.</returns>
    private static async Task<bool> FlattenAsync(InventoryController controller, IReadOnlyList<Weapon> guns, UndoRecord undo)
    {
        if (PlanFlatten(controller, guns) is not { } planned)
        {
            Inform("Nothing to flatten: the parts would take as many cells as the guns save.");
            return false;
        }

        var (plan, snapshot) = planned;
        Plugin.LogDebug($"Flatten: {plan.Choices.Count} of {guns.Count} guns, {plan.PartCount} parts, {plan.SavedCells} cells");
        if (!IsUsable(snapshot, plan.Moves) || !await ApplyLayoutAsync(controller, snapshot, plan.Moves, undo)) return false;
        Inform($"Guns flattened: {plan.Choices.Count}. Parts taken off: {plan.PartCount}. Cells saved: {plan.SavedCells}.");
        return true;
    }

    /// <returns>False when the run has to stop. Rounds that stay because there is no room are no reason to.</returns>
    private static async Task<bool> TakeRoundsOutAsync(InventoryController controller)
    {
        // A magazine with mixed rounds needs one pass per stack, because only the topmost one can be taken out.
        var loaded = FindLoadedAmmo(controller);
        while (loaded.Rounds > 0)
        {
            var before = loaded.Rounds;
            if (!await TakeTopStacksOutAsync(controller, loaded)) return false;
            loaded = FindLoadedAmmo(controller);
            Plugin.LogDebug($"Unload ammo: {before - loaded.Rounds} rounds taken out, {loaded.Rounds} left");
            if (loaded.Rounds == before) break;
        }

        return true;
    }

    /// <returns>False when the run has to stop.</returns>
    private static async Task<bool> TakeTopStacksOutAsync(InventoryController controller, LoadedAmmo loaded)
    {
        var stash = controller.Inventory.Stash;
        var rules = RuleStore.For(controller.Profile.ProfileId);
        var partial = ItemsInScope(stash, rules).Where(item => item is Ammo && StackMerger.CanGrow(item)).ToLookup(StackMerger.KeyOf);

        // Only as many stacks as necessary get a cell, the others are merged into them.
        var needed = loaded.Next.GroupBy(StackMerger.KeyOf).SelectMany(group => group.OrderByDescending(item => item.StackObjectsCount)
            .Take(StackCount.CountNew(group.First().StackMaxSize, partial[group.Key].Select(item => item.StackObjectsCount).ToArray(),
                group.Select(item => item.StackObjectsCount)))).ToArray();
        var snapshot = SnapshotBuilder.BuildAll(stash, RankOf, null, (container, templates) => Resolve(rules, container, templates), incoming: needed);
        var moves = UnloadPlanner.Plan(snapshot.Stash, Settings.GetSortSettings());
        if (!IsUsable(snapshot, moves)) return false;
        if (moves.Count > 0 && !await SendAsync(controller, stash, snapshot.ToGameMoves(moves))) return false;

        var placed = new HashSet<Item>(moves.Select(move => snapshot.ItemOf(move.Key)));
        await StackMerger.FillAsync(controller, loaded.Next.Where(item => !placed.Contains(item)), partial.SelectMany(group => group).Concat(placed));
        foreach (var holder in loaded.Holders)
        {
            // The game throws an emptied pack away as well.
            if (holder is AmmoBox { Count: 0 }) await Transactions.TryRunAsync(controller, ItemManipulator.Discard(holder, controller, simulate: true));
            else holder.RaiseRefreshEvent();
        }

        return true;
    }

    private static async Task OrganizeAsync(InventoryController controller, UndoRecord undo)
    {
        var stash = controller.Inventory.Stash;
        var rules = RuleStore.For(controller.Profile.ProfileId);
        var cellsBefore = CountUsedCells(stash);

        // Whether managed packs are folded or filled is part of the plan.
        await PrepareAsync(controller, () => ItemsInScope(stash, rules),
            pack => Settings.FoldPacks.Value && rules.FindEnabled(pack.Id) == null);

        var settings = Settings.GetSortSettings();
        var valueOf = await GetValueFunctionAsync(settings);
        var planner = new OrganizePlanner(foldStates => SnapshotBuilder.BuildAll(stash, RankOf, valueOf,
            (container, templates) => Resolve(rules, container, templates), foldStates), settings);
        for (var pass = 0; pass < MaxPasses; pass++)
        {
            var proposal = await planner.PlanAsync(FindFoldablePacks(stash, rules));
            if (proposal == null)
            {
                Warn("The stash is too full to be sorted. Make some room and try again.");
                return;
            }

            var plan = proposal.Plan;
            Plugin.LogDebug($"Organize: {plan.Moves.Count} moves, {proposal.ToFold.Count} packs folded, {proposal.ToOpen.Count} opened, {plan.Before} -> {plan.After}");
            if (!await ApplyAsync(controller, proposal, undo)) return;
            if (proposal.ToOpen.Count > 0 && pass < MaxPasses - 1) continue;
            Unresolved.Clear();
            Unresolved.UnionWith(plan.Unresolved.Select(item => item.Position.Container.Id));
            Organized?.Invoke();
            Report(cellsBefore - CountUsedCells(stash), plan, undo.IsEmpty, proposal.Snapshot.Stash.Items.Any(item => item.Settings != null));
            return;
        }
    }

    private static async Task RunAsync(Func<Task> action)
    {
        if (IsRunning) return;
        IsRunning = true;
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError(exception);
            Warn("Sorting failed. Nothing more was moved. See BepInEx/LogOutput.log.");
        }
        finally
        {
            IsRunning = false;
        }
    }

    /// <summary>Merges and folds, which both free cells before anything is planned.</summary>
    /// <param name="items">Called again after merging, because stacks disappear.</param>
    private static async Task PrepareAsync(InventoryController controller, Func<IEnumerable<Item>> items, Func<Item, bool> foldsPack)
    {
        SortOrderFile.Refresh();
        if (Settings.MergeStacks.Value) await StackMerger.MergeAsync(controller, items().ToArray());
        await ItemFolder.FoldAsync(controller, items().Where(item => Containers.HasGrids(item) ? foldsPack(item) : Settings.FoldWeapons.Value));
    }

    private static async Task SortContainerAsync(InventoryController controller, CompoundItem container, SortSettings settings)
    {
        var valueOf = await GetValueFunctionAsync(settings);
        var snapshot = SnapshotBuilder.BuildSingle(container, RankOf, valueOf);
        var moves = StashPlanner.PlanSort(snapshot.Stash, snapshot.Stash.Root, settings, container is Stash);
        if (moves == null)
        {
            Warn("The items don't fit in any order. Make some room and try again.");
            return;
        }

        if (!IsUsable(snapshot, moves)) return;
        await ApplyLayoutAsync(controller, snapshot, moves, new UndoRecord());
    }

    private static async Task<bool> ApplyAsync(InventoryController controller, OrganizeProposal proposal, UndoRecord undo)
    {
        var snapshot = proposal.Snapshot;
        if (!IsUsable(snapshot, proposal.Plan.Moves)) return false;
        if (await ItemFolder.FoldAsync(controller, proposal.ToFold) < proposal.ToFold.Count)
        {
            Warn("A pack could not be folded. Please try again.");
            return false;
        }

        if (!await ApplyLayoutAsync(controller, snapshot, proposal.Opening?.First ?? proposal.Plan.Moves, undo)) return false;
        if (proposal.Opening == null) return true;
        var opened = await ItemFolder.OpenAsync(controller, proposal.ToOpen);
        undo.AddOpened(controller, opened);
        if (opened.Count < proposal.ToOpen.Count) Plugin.Log.LogWarning("Some packs could not be opened; what was meant for them stays loose.");
        var contents = proposal.Opening.Second.Where(move => opened.Contains(snapshot.ItemOf(move.Value.Container))).ToArray();
        return await ApplyLayoutAsync(controller, snapshot, contents, undo);
    }

    /// <summary>Checks a plan before anything is sent. The server stores whatever it gets.</summary>
    private static bool IsUsable(GameSnapshot snapshot, IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> moves)
    {
        var problem = PlanValidator.FindProblem(snapshot.Stash, moves);
        if (problem != null) throw new InvalidOperationException("The planner produced an invalid layout: " + problem);
        if (snapshot.IsCurrent()) return true;
        Warn("The inventory changed while sorting. Please try again.");
        return false;
    }

    private static async Task<bool> ApplyLayoutAsync(InventoryController controller, GameSnapshot snapshot,
        IReadOnlyList<KeyValuePair<ItemSnapshot, Placement>> moves, UndoRecord undo)
    {
        if (moves.Count == 0) return true;
        var gameMoves = snapshot.ToGameMoves(moves);
        var remember = undo.PrepareLayout(controller, gameMoves);
        if (!await SendAsync(controller, snapshot.Root, gameMoves)) return false;
        remember();
        _undo = undo;
        return true;
    }

    private static async Task<bool> SendAsync(InventoryController controller, CompoundItem root, IReadOnlyList<PlannedMove> moves)
    {
        var error = LayoutApplier.Simulate(root, controller, moves);
        if (error != null)
        {
            Plugin.Log.LogError("The game refused the layout: " + error);
            Warn("The game refused the new layout. Nothing was moved.");
            return false;
        }

        // The actions are only offered for this controller; raids use others, which have no backend request.
        var problem = await LayoutApplier.ApplyAsync((BackEndInventoryController)controller, moves);
        if (problem == null) return true;
        Warn(problem);
        return false;
    }

    #endregion

    #region Helpers

    private static Weapon[] FindGuns(InventoryController controller)
    {
        return ItemsInScope(controller.Inventory.Stash, RuleStore.For(controller.Profile.ProfileId)).OfType<Weapon>()
            .Where(gun => gun.PinLockState == EItemPinLockState.Free).ToArray();
    }

    private static (FlattenPlan Plan, GameSnapshot Snapshot)? PlanFlatten(InventoryController controller, IReadOnlyList<Weapon> guns)
    {
        var rules = RuleStore.For(controller.Profile.ProfileId);
        return GunFlattener.Plan(guns, (parts, sizes) => SnapshotBuilder.BuildAll(controller.Inventory.Stash, RankOf, null,
            (container, templates) => Resolve(rules, container, templates), incoming: parts, sizes: sizes), Settings.GetSortSettings());
    }

    /// <summary>Loose items and the contents of managed containers at any depth.</summary>
    private static IEnumerable<Item> ItemsInScope(CompoundItem container, RuleStore rules, bool isInScope = true)
    {
        foreach (var grid in container.Grids)
        {
            foreach (var item in grid.Items)
            {
                if (Containers.IsContentLocked(item, rules)) continue;
                if (isInScope) yield return item;
                if (!Containers.HasGrids(item)) continue;
                foreach (var nested in ItemsInScope((CompoundItem)item, rules, rules.FindEnabled(item.Id) != null)) yield return nested;
            }
        }
    }

    /// <summary>Empty managed packs for which Organize decides whether they are folded or filled.</summary>
    private static List<CompoundItem> FindFoldablePacks(CompoundItem stash, RuleStore rules)
    {
        var result = new List<CompoundItem>();
        foreach (var item in ItemsInScope(stash, rules))
        {
            if (!Containers.HasGrids(item) || rules.FindEnabled(item.Id) == null || !Containers.IsEmpty((CompoundItem)item)) continue;
            if (item.PinLockState != EItemPinLockState.Free || item.GetItemComponent<FoldableComponent>() is not { } foldable) continue;

            // Opening a pack inside another container would take the room away from that container.
            if (foldable.Folded ? item.CurrentAddress.Container.ParentItem == stash : Settings.FoldPacks.Value) result.Add((CompoundItem)item);
        }

        return result;
    }

    private static ContainerSettings Resolve(RuleStore rules, CompoundItem container, IReadOnlyList<Item> templates)
    {
        var rule = rules.FindEnabled(container.Id);
        if (rule == null) return null;
        var allowed = new bool[templates.Count];
        for (var i = 0; i < allowed.Length; i++) allowed[i] = rule.Allows(templates[i].StringTemplateId, ItemCategories.PathOf(templates[i].StringTemplateId));
        var isSet = Containers.HoldsOneOfEach(container);
        return new ContainerSettings
        {
            ManageWhenLocked = rule.ManageWhenLocked, OneOfEach = isSet,
            Priority = rule.Priority, Fir = isSet ? FirFilter.OnlyFir : rule.Fir, Nested = rule.Containers, AllowedTemplates = allowed
        };
    }

    private static async Task<Func<Item, double>> GetValueFunctionAsync(SortSettings settings)
    {
        if (settings.Criteria.All(criterion => criterion.Key != SortKey.Value)) return null;
        return (await TraderValues.LoadAsync()).ValueOf;
    }

    private static int CountUsedCells(CompoundItem container)
    {
        return container.Grids.SelectMany(grid => grid.Items).Select(item => item.CalculateCellSize()).Sum(size => size.X * size.Y);
    }

    private static void Report(int freed, StashPlan plan, bool isUnchanged, bool hasManagedContainers)
    {
        if (!hasManagedContainers)
        {
            Inform("Only the loose stash was sorted: no container is managed yet. Right-click a container and choose Manage container.");
            return;
        }

        var message = freed > 0 ? $"Organized the stash, {freed} cells freed." : isUnchanged ? "The stash is already organized." : "Organized the stash.";
        if (plan.Unresolved.Count == 0) Inform(message);
        else Warn($"{message} {plan.Unresolved.Count} items don't match the rules of their container, but there is no room for them elsewhere.");
    }

    private static void Inform(string message) => NotificationManager.DisplayMessageNotification(message);

    private static void Warn(string message) => NotificationManager.DisplayWarningNotification(message);

    #endregion
}
