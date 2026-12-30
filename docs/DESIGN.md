# FuckThisStash: design

Status: ported to SPT 5.0.1 / EFT 1.3.5.1.48982 (IL2CPP) on 2026-12-30. Tested in the game, see [SPT 5.0](#spt-50). Written 2026-12-29 for SPT 4.1.6 / EFT 0.16.9.40743.

FuckThisStash replaces StashManagementHelper. It keeps that mod's sort order and look, and adds moving items into containers by rules the user sets per container, re-sorting what is already stored.

Claims about the game are tagged **CONFIRMED** (read in decompiled 40743 code, SPT 4.1.6 server source or the SPT database) or **TESTED** (run in the 4.1 Unity Editor). Claims tagged **TESTED 5.0** were run in the game on SPT 5.0.1. The figures under [Evidence](#evidence) and [Milestones](#milestones) are from 4.1.

## Goals

- Sort a grid the way StashManagementHelper does, without failing when it is nearly full.
- Free as much stash space as possible by legitimate means: merge, fold, rotate, route into containers, nest containers.
- Control per container: on/off, priority, FIR, allowed categories and items, nested containers.
- Re-sort stored items when a rule changes, across all containers and depths, in one click.
- Keep the stash looking tidy: containers and large items first, equal sizes grouped by item type.

## Non-goals

- Loading magazines or stripping weapons beyond what [Flatten](#flatten) does.
- Sorting equipped containers, or doing anything in raid.
- Tags or a rule syntax.
- A server component.

## User-facing behaviour

### Actions

| Action | Effect |
|---|---|
| **Sort** | Replaces the logic behind the game's sort button. Sorts one container: merge, fold, lay out by the [sort order](#sort-order). Works on any container the user clicks it for, managed or not. Keeps the game's confirmation dialog. |
| **Sort by value / Sort by weight** | One-off sorts in the right-click menu of the sort button, highest first. |
| **Organize** | New button next to the stash sort button. Re-sorts the loose stash and all managed containers. Runs on click, without preview or confirmation. |
| **Unload** | Moves everything found in raid from the character to managed containers and the stash, see [Unload](#unload). |
| **Flatten guns / Flatten** | Takes parts off guns that make them higher than necessary, see [Flatten](#flatten). All guns from the menu of Organize, one gun from its own menu. |
| **Unload ammo** | Empties magazines, chambers and, if set, ammo packs, merges the rounds and organizes, see [Unload ammo](#unload-ammo). In the menu of Organize. |
| **Undo last run** | Restores the positions before the last Sort, Organize, Unload or Flatten. Refuses without moving anything if something else lies in the way. Available until one of the moved items is moved again or the game closes. Packs opened by the run are folded again. Merged stacks stay merged, folded items stay folded and unloaded rounds stay unloaded. |
| **Manage all cases / backpacks and rigs** | Two actions that enable every such container in the stash; those without rules get the default rule. Asks for confirmation. |

The right-click menu of the sort button has the one-off sorts, undo and, for containers, the rules window. The menu of Organize has Flatten guns, Unload ammo and the bulk actions. Unload has none. Trader screens get neither Organize nor Unload; the game hides its own sort button there too.

After a run, a short message shows the cells freed and the number of items that did not fit or still break a rule. If no container is managed, it says that only the loose stash was sorted.

### Sort order

Sort and Organize use the same order and placement as StashManagementHelper. The defaults are its defaults plus the item type criterion, which is the setup in use today:

| # | Criterion | Default |
|---|---|---|
| 1 | Container size (storage cells; other items come after all containers) | On, descending |
| 2 | Item size (cells) | On, descending |
| 3 | Item type, in a configurable type order | On |
| 4 | Weight | Off |
| 5 | Trader value | Off |

- Each criterion can be switched off or reversed, and the order of the criteria can be changed. Remaining ties go by item template, so identical items end up side by side.
- The default type order is StashManagementHelper's: ammo, grenades, magazines, weapons, headgear and so on.
- Each item goes to the topmost free spot, in whichever rotation gets it higher.
- Options taken over: rotate items, keep the first N stash rows free, sort from the bottom up. The free rows are used if the items do not fit otherwise. They only exist in the stash, never in containers.

If this order does not fit, the densest layout is used instead of failing.

### Managed containers

Every container starts **unmanaged**, including newly bought and modded ones. Only the user changes that.

Unmanaged means Organize never adds to the container, takes from it or rearranges its contents. The container itself is still an item: it can be repositioned, or moved into a managed container set to **Allow** that accepts its type.

Each container's own switch decides. A managed case inside an unmanaged backpack is still sorted.

### Container settings

The context menu entry on a container reads "Manage container", or "Managed: High" when it is on. It opens a modal:

| Setting | Values | Default |
|---|---|---|
| Managed by Organize | Yes / No | No; opening the modal preselects Yes |
| Manage when locked | Yes / No | No |
| Priority | High / Medium / Low | Medium |
| FIR | Any / Only FIR / Only non-FIR | Any |
| Containers inside this one | Keep / Allow / Deny | Keep |
| Allowed items | Searchable category tree with a checkbox on every category and item | Everything the container accepts |

The modal also shows the fill level and how many stored items break the rules. It can copy and paste all settings, or save them for all containers of the same type.

**Allowed items**

- The tree uses the game's handbook categories. Items without a handbook entry or in a category without a name, mostly armor inserts and other fixed parts, are not listed; the setting for "Everything" applies to them.
- Items the container can never accept are hidden.
- During a search, the checkbox of a category stands for the listed matches only, for its state as well as for clicks. A category that matches by its own name is changed as a whole. "Only owned" doesn't limit clicks.
- Ticking a category includes items that mods add to it later. A setting on an item or subcategory overrides its parent category.

**Containers inside this one**

| Value | Containers already inside | Other containers |
|---|---|---|
| Keep | Stay in this container, even if their type is not ticked or they fail the FIR filter | Never added |
| Allow | Stay or move, wherever fits best | Added if their type is ticked |
| Deny | Moved out; stay and get reported if they fit nowhere else | Never added |

Keep fixes the parent, not the cell: a kept container can shift inside the grid. Its contents are only sorted if it is managed itself.

Settings apply to a container's direct contents. A nested container follows its own settings.

**Streamer item case**

The quest Collector asks for one of each item in this case, all found in raid (**CONFIRMED** in the quest data of SPT 4.1.6 and 5.0). A managed streamer case therefore holds a set:

- One of each allowed item, FIR only. The FIR setting and "Containers inside this one" don't apply, because three of the items are containers themselves.
- It gets its items before all other containers, also from containers with a higher priority or that keep the containers inside them. Items already inside stay before other copies.
- Surplus and non-FIR copies count as items that break a rule. Pinned and locked ones stay.
- With several cases, the first one is completed first.
- **TESTED** in the 4.1 Editor: a case with 6 non-FIR items and 6 duplicates, the other items loose or in a case of high priority. It ended up with all 39 items, a second run moved nothing, and client and saved profile agreed.
- The 39 items on 4.1 take 75 of 77 cells. On 5.0, Collector asks for 44 items that need 95 cells, but the case has 88. Missing items are added from the smallest up, which leaves only one out. Six more items fit into the case that the quest no longer asks for; the rules of a new streamer case start with those unticked.

### Marker

Managed containers show a cogwheel in the center of their tile, wherever the tile appears in the player's own inventory.

- Colored by priority, with a thin dark outline, slightly transparent.
- 24 px on tiles that are one cell wide or high, 32 px on larger ones.
- Makes room for the [free space counter](#free-space-counter): on 1×1 tiles it sits lower when the counter is in a corner, and on all tiles slightly higher when the counter is below it. `TileLayout` decides both.
- Drawn by a graphic that covers the whole tile. The counter, also that of SPT-FreeSpace, avoids small graphics but treats large ones as background.
- Has a red exclamation mark when the last Organize had to leave items inside that break the rules.
- Never receives input. Clicks and drags reach the tile.
- Settings: show/hide and opacity.

The same cogwheel is used for the context menu entry.

### Free space counter

The number SPT-FreeSpace shows, taken over into this mod. FreeSpace stays a separate mod for those who only want the number.

- Used or available cells and the total, over the container and everything nested in it. Folded containers take cells but offer none. By default the cells nested containers take count as used; otherwise they are left out of the total.
- On containers of the player only, in and out of raid. Two settings (both on) turn it off on the character, which covers raids, and on the flea market. Offers there are included: the game shows them as if the player owned them.
- Position: top left (default), top right, or under the cogwheel. In a corner it moves down to stay clear of names, tags and icons, and is hidden when there is no room. Under the cogwheel it keeps its place, on containers without a cogwheel too, and gets a dark plate because it lies on the item's picture.
- Colored by fullness (on).
- Counted only when something inside changes: the game invokes `Item.ChildrenChanged` on all containers around a changed item, also for folding. The position is checked every 0.25 s, because other mods change tiles without notice.
- Stays off while SPT-FreeSpace is installed.
- TextMeshPro ignores Unity's `Shadow` and `Outline` components, so they are no way to make the number stand out.

### Pinned and locked items

| State | Behaviour |
|---|---|
| Pinned | Keeps its exact position. If it is a managed container, its contents are still sorted. |
| Locked | Never touched, including its contents. |
| Locked, container with "Manage when locked" | Like pinned: keeps its exact position, its contents are managed. Applies to every action. Inside a locked container without the setting it is not touched. |

The game itself allows changes inside a locked container. Its checks (`ItemManipulator.CanModifyItem`, `CanTransferTo`) only look at parents that merge with their children, such as a gun with its parts, and stop at the first grid. **CONFIRMED** on 4.1. **TESTED** in the 4.1 Editor: 32 moves and merges into a locked case; client and saved profile agreed.

## Organize

### What a good plan is

Plans are compared in this order. A later point only decides when all earlier ones are equal.

1. Fewest cells of items that break a rule of the container they are in. Then most different items in the [streamer case](#container-settings).
2. Fewest loose cells in the stash.
3. Fewest bulky items (larger than 1×1) left loose.
4. Best match with priorities: an item goes to the highest-priority container that takes it, unless using a lower one lets something else fit.
5. Most cells stored in containers for special items. First come those whose grids take less than half as many item types as the least picky one, such as an ammo case; then those that only their rules limit that much, or to items by their FIR mark.
6. Most cells stored in containers that lie inside other containers, which keeps room in the outer ones.
7. Most cells stored in large containers.
8. Full and empty containers instead of many partly filled ones.
9. Same item types kept together.
10. Fewest moves.

The current distribution is always one of the candidates. If no plan beats it, every item stays in its container.

### Steps

1. **Snapshot** the stash and all nested grids into plain data. Sizes, filters and limits come from the running game, never from database files, because mods change them.
2. **Merge** partial stacks. FIR and non-FIR stacks are never merged.
3. **Fold** weapons and empty packs.
4. **Pool** the loose stash items and the contents of all managed containers. Stored items get no special treatment.
5. **Assign.** Within a priority, containers that accept fewer item types, by their rules as well, are filled first, and FIR-restricted ones before unrestricted ones. That only decides where loose items start; step 6 applies the final order. Bulky items first, nested containers included; 1×1 items fill the gaps.
6. **Improve** by swapping items between containers while the plan gets better, within a fixed number of attempts. The result therefore does not depend on the speed of the PC. Stored items then move to better containers as far as those have room, in the order of points 4 to 8 above. Finally, an item that only few containers take, such as a case, may swap places with items of a better container that is full.
7. **Lay out** the stash and every managed container by the [sort order](#sort-order), also those whose contents stay the same. If that does not fit, the densest layout is used.
8. **Validate, apply, report.**

An item that no container can take goes to the loose stash. If there is no room there either, it stays where it is and is reported.

Example: two junk boxes with equal priority, one switched to Only FIR. FIR items fill the FIR-only box first, which leaves the other box free for non-FIR items. Non-FIR items in the FIR-only box move to any container that allows them.

### Container efficiency

Filling a cell in a container that is already open frees one stash cell, whatever the container's own size. The ratio of storage to footprint therefore does not decide where items go.

Folding is the exception. With the Foldables mod, an empty pack folds to 2–8 cells by default, so opening it has a cost. A folded 5×7 pack with 35 cells of storage gains only 8 cells when opened and completely filled. The planner decides per empty managed pack whether to fold it or to open and fill it.

### Constraints the planner must enforce

| Constraint | Source |
|---|---|
| Items stay inside the grid and do not overlap | `Grid.AddInternal` |
| Per-grid filters and maximum item count | `Grid.CheckCompatibility`, `MaxItemsCount` |
| Exclusion filters of **every** outer container apply to everything nested inside it | `ItemExtensions.ParentRecursiveCheck` |
| No container inside itself, directly or through others | Not checked by the sort operation |
| Backpacks in one nesting chain ≤ `MaxBackpackInserting` (7 by default; 0 or less means no limit) | Checked only by `ItemManipulator.Move`, not by the sort operation |

There is no other depth limit.

## Unload

- Takes items with the found-in-raid mark (`Item.SpawnedInSession`) from all equipment slots except the dogtag, and from grids at any depth. The game removes the mark from everything a PMC takes into a raid (`Profile.SetSpawnedInSession`, called when a raid starts; Fika does the same), so after a raid the marked items are the loot. **CONFIRMED** in code. `Ammo` and `Money` always report false.
- Contents come out separately, so that each item can go to its own container. A found-in-raid container follows when nothing is left in it.
- Uses the planner's rules and priorities, but treats everything already stored as fixed. Bulky items first; what no container takes goes to free cells of the stash.
- One request, like Organize. Undo puts worn gear back on with single moves, because that request can only place items in grids.
- For items that leave the character, the inventory-wide listeners get every event: weight, quick slots and the character model depend on them.
- Equipped gear stays on unless its setting is on; its contents are unloaded either way.
- Settings: include equipped gear (off), include secure container (on), organize afterwards (off), hotkey (unbound).

## Flatten

The game sizes a gun by its own cells plus, per side, the **largest** extent of all parts; forced extents add up instead (`CompoundItem.CalculateExtraSize`). **CONFIRMED** in code. So only the parts that stick out furthest matter, and the magazine alone rarely does: over the 148 default presets it shrinks 12 guns, together with the grip it brings 122 to one row.

- `FlattenOptions` finds, for each height a gun can reach, the parts to remove with the fewest cells for gun and parts together. There is no list of part types, so modded parts work. Guns for which the game reports another size than `GunPart` are skipped.
- `FlattenPlanner` starts with the lowest height for every gun and places the parts like Unload does. A gun whose parts take at least as many loose cells as it saves falls back to its next height, or stays whole.
- The Organize menu shows the gain and asks, then folds, flattens and organizes, with one Undo for all of it. The gun's own menu flattens only that gun.
- Pinned and locked guns, and guns in unmanaged containers, are left out. The gun's own menu also works in unmanaged containers.
- There is no reassemble action. Parts may be gone, and the gun needs room to grow.

## Unload ammo

- Takes the rounds out of magazines, revolver cylinders and the chambers of guns and launchers, loose or on a gun. Ammo packs only if their setting is on, because an emptied pack is thrown away, as the game does it.
- Covers the loose stash and managed containers. Pinned and locked items, unmanaged containers and what the character wears stay loaded, so all of these are ways to keep a loadout. Disposable launchers and the round in a jammed gun stay, too.
- Rounds first fill up partial stacks. Of the others, only as many stacks as necessary get a cell, by the rules like in Unload, and the rest is merged into them (`StackCount`). The stash therefore never needs more room than the merged stacks take.
- The game only gives away the topmost stack of a magazine (`StackSlot.Remove`, **CONFIRMED** in code), so a magazine with mixed rounds takes one pass per stack.
- Without room, rounds stay where they are. After Organize the rest is tried once more; what is left then is reported.
- The menu shows the numbers and asks, because Undo can't take rounds apart again.
- **TESTED** in the 4.1 Editor, and **TESTED 5.0** with two loaded guns, an SVD magazine with two stacks, five more magazines and seven packs: 0.42 s without and 0.26 s with packs, no round lost, client and saved profile agreed. Also with a move that fails halfway: both sides kept the old state. Revolvers, pinned and locked items and a full stash were tested on 4.1 only.

## Applying a plan

### One request for all moves

The game's sort sends one `ApplyInventoryChanges` command. **CONFIRMED** in code:

- Each entry carries its own parent ID, slot ID and location (`ApplyInventoryChangesOperation.FlatItemSelector`). The client operation removes all listed items, then adds each at its target address, and rolls back if a step fails.
- The server (`InventoryController.SortInventory`) writes parent, slot and location per item. It does not check overlap, filters or cycles.
- `BackEndInventoryController.Execute` takes any operation. `BatchMoveOperation` sends the same command as the game's sort, but also takes slots as targets, which Undo needs to put parts back on guns.
- A gun may only change size while it is in no grid. So it is part of the request itself: before the parts that come off, after the parts that go on.
- Sorting is only allowed out of raid.

**TESTED:** a result with targets in several containers moves everything in one request, including a container that moves, receives an item and gives one away at the same time. 3,510 moves took 0.37 s; client, saved profile and a restarted client agreed on every item.

The game raises four events per item, and quest and hideout listeners make them expensive: the same 3,510 moves took 40.5 s before the listeners were held back until the last item (`BatchEventsPatch`). They may only be held back for items that start and end in the stash. The operation looks up where each item starts before the first move, because a worn backpack can move to the stash together with its contents.

Consequences:

- Outer containers come before the items placed into them, so the game checks filters against the final chain.
- Only items whose position changes are sent.
- Merging and folding are separate operations and run before the sort request.

### Safety

A wrong plan would be saved to the profile, so every plan passes three checks:

1. **Own validator**, separate from the planner: every item placed exactly once, all constraints above hold. Cycles must be caught here, because the game's parent walk may never end on one.
2. **Game dry run:** apply the plan locally through the game's own `Grid.Add` and roll it back, as the vanilla sort does.
3. **Staleness check:** if the inventory changed since the snapshot, the run stops and asks the user to try again.

**On 5.0 the server goes first.** `BackEndInventoryController.Execute` sends the request and runs the operation only after the server accepted it. An error on the client therefore leaves the server with the new layout:

- `BatchMoveOperation.ExecuteInternal` catches everything, rolls back and reports a failed result. An exception that leaves it would never reach the caller.
- `LayoutApplier` then sends the old positions as a second request. If that or the rollback fails, the user is told to restart the game.
- **TESTED 5.0** with an exception thrown halfway through removing and through adding: client and saved profile matched the old layout. Without the second request, all 52 moved items differed.
- Operations are never collected on 5.0. `LayoutApplier` clears each one when it is done, whatever the outcome.

If a check fails, nothing is sent. The run logs one error and tells the user.

If the sort request fails after merging or folding, the stash is still valid: merged stacks and folded items stay where they were.

### Opening folded packs

A folded pack can only unfold where it has room, and it only takes items once it is open. Filling one therefore needs two sort requests: the first clears its full footprint and parks its future contents loose in the stash, then it is unfolded, then the second one fills it.

- Organize plans once with all empty managed packs folded and then with sets of them open. A pack stays folded unless it stores more cells than opening it costs. The better plan wins.
- If there is no room to open all of them at once, fewer are opened, and another pass uses the space they free.
- Only folded packs lying loose in the stash are opened. Opening one inside another container would take that container's room.
- Packs that hold something are never emptied just to fold them.

## Architecture

| Part | Responsibility |
|---|---|
| `Planning/` | Snapshot model, packing, assignment, validator. No game or Unity types, so it is unit-tested on net10.0. |
| `Inventory/` | Builds snapshots from game items; merges, folds and applies plans; undo. |
| `Rules/` | Rule model, matching, JSON storage. |
| `Tiles/` | Capacity arithmetic and placement of the counter. No game or Unity types, so it is unit-tested. |
| `UI/` | Modal, tile marker, free space counter, menus, buttons. |
| `Patches/` | Harmony patches only. |

The snapshot is taken and the plan applied on the main thread. Planning runs on a worker thread.

### Hook points

| Purpose | Target |
|---|---|
| Tile marker | Postfix on `EFT.UI.DragAndDrop.GridItemView.NewGridItemView` |
| Context menu entry | Postfix on `EFT.UI.ItemUiContext.GetItemContextInteractions` |
| Organize button | Postfix on `EFT.UI.DragAndDrop.GridSortPanel.Show` |
| Sort | Prefix on `EFT.UI.DragAndDrop.GridSortPanel.ButtonClickHandler` |
| Batch events | Prefixes on `ItemController.SafeAddItemEventInvoke` and `SafeRemoveItemEvent` |
| Rule window | Postfix on `EFT.UI.ItemUiContext.CloseAllWindows` |
| Trader sorting | Postfix on `EFT.InventoryLogic.ItemSorter.Sort` |

Rules are keyed by the player's item ids, so the marker can't appear on trader, flea or other people's items.

### Storage

- Rules: `BepInEx/config/FuckThisStash/<profileId>.json`, keyed by container item ID. Nothing is written to item data.
- Rules of containers that are no longer in the profile are kept.
- Item type order: `BepInEx/config/FuckThisStash/sort-order.json`, created with the defaults.
- Settings: the regular BepInEx config file.

```json
{
  "version": 1,
  "containers": {
    "<item id>": {
      "enabled": true,
      "manageWhenLocked": false,
      "priority": "High",
      "fir": "OnlyFir",
      "containers": "Keep",
      "allowByDefault": false,
      "categories": { "<handbook category id>": true },
      "items": { "<template id>": false }
    }
  }
}
```

### Global settings

- Sort criteria and options, see [Sort order](#sort-order).
- Merge stacks, fold weapons, fold empty packs (all on).
- Unload ammo includes ammo packs (off).
- Marker visibility and opacity.
- Free space counter: visibility, also on the character and on the flea market, position, first number, color, nested containers.
- Sort trader stock (off). StashManagementHelper has this option, so dropping it would be a regression.
- Debug logging (off).

## Compatibility

| Mod | Handling |
|---|---|
| StashManagementHelper | Replaced. Both change the sort button, so FuckThisStash logs an error and stays off while it is installed. It is MIT-licensed, so its ordering code can be adapted with attribution. |
| SPT-FreeSpace | Shows the same number. While it is installed, the counter of this mod stays off, and the marker leaves room for its counter. Tested in the Editor with 1.2.2. |
| Foldables | Supported through the game's `FoldableComponent`. Folded sizes are read from the game. |
| UI Fixes | Its "Combine Stacks Before Sorting" replaces `GridSortPanel.Sort`. FuckThisStash takes over at the button click, so it is not reached. |
| Fika | Client-local. Stash operations happen out of raid. |

## Evidence

Simulated offline in Python against the stock 4.1.6 database.

**Vanilla sort compared with the planner.** 60 random 10×68 stashes per fill level. Vanilla is an emulation of the decompiled algorithm with approximated item type order. It places small groups first, rotates only when nothing else fits, and gives up after five failures.

| Fill | Vanilla succeeds | Planner succeeds |
|---|---|---|
| 60% | 60 | 60 |
| 80% | 60 | 60 |
| 90% | 57 | 60 |
| 95% | 34 | 60 |
| 98% | 2 | 60 |

The planner figures hold for StashManagementHelper's sort order, for grouping by category first, and for sorting purely by size. After Organize on the five profiles below, StashManagementHelper's order needed as many rows as category-first on three and one row fewer on two. Keeping its order therefore costs no space.

**FIR-only junk box.** Two junk boxes, items worth 92% of their combined space, 30 runs each. Values are cells left out.

| FIR share | First matching box | Restricted box first | Minimum possible |
|---|---|---|---|
| 30% | 117 | 54 | 54 |
| 50% | 86 | 3 | 3 |
| 70% | 50 | 0 | 0 |

**Five real SPT 4.0 profiles.** Every case accepts anything, nesting allowed everywhere.

| Profile | Items / containers | Loose cells | Freed, packs and rigs off | Freed, packs and rigs on |
|---|---|---|---|---|
| A | 4,770 / 157 | 928 | 337 | 477 |
| B | 3,151 / 116 | 508 | 201 | 184 |
| C | 2,083 / 72 | 477 | 94 | 190 |
| D | 1,781 / 56 | 562 | 4 | 106 |
| E | 1,183 / 23 | 466 | 46 | 59 |

- Planning took under 0.5 s in Python.
- The size model matched the stored layouts, with 15 overlaps in 9,666 placed items.
- Emptying and folding every pack made profile D 81 cells worse. This is why the current layout is always a candidate.
- Limits: 133 items from missing mods were approximated, and enlarged case grids were inferred from item positions. The simulation did not enforce `MaxBackpackInserting`. With the default Keep, or with restrictive rules, less space is freed.

## Milestones

| # | Content | Result |
|---|---|---|
| 0 | Single-request test on a disposable profile | Passed, see [One request for all moves](#one-request-for-all-moves). |
| 1 | Planner and validator, without game code | Unit tests pass, including reduced copies of the five profiles: never worse, and a second run moves nothing. |
| 2 | Sort replaces StashManagementHelper | Works in the Editor, by configured order and by value. |
| 3 | Rules, modal and marker | Work in the Editor. |
| 4 | Organize and undo | 4,401 items in 146 containers: 1.0 s with Keep, 1.5 s with Allow, including merging. The loose stash went from 916 to 551 and 314 cells. Undo restored the exact layout. |
| 5 | Opening folded packs | Works in the Editor with imitated folding, including undo. |

## SPT 5.0

**TESTED 5.0** in the main menu, on a test profile with 1,299 items and 13 cases:

| Test | Result |
|---|---|
| Organize, about 1,200 moves, most of them into cases | 0.53 s. A second run moves nothing. |
| Organize with an empty managed backpack inside a case, nothing loose | The backpack is filled (20 of 20 cells). A second run moves nothing, Undo restores the exact layout. |
| 151 moves in one request, 150 of them into a case | 49 ms, one event for the listeners |
| Undo after Organize, Sort, Unload and Flatten | Every item is back in its place |
| Buttons, both menus, rule window, cogwheel, counter positions, trader sorting | Work |
| Saved profile after each group of tests | Same as the client |
| Counter on 9 tiles | Nothing allocated on frames without a check. A check runs every 0.25 s per tile and takes 10 µs and 136 bytes on the C# heap. No measurable difference in frame time. |

## Still open

- Unload after a real raid, and the counter during a raid.
- The real Foldables, UI Fixes and SPT-FreeSpace, as far as they exist for 5.0.
- Containers keep their id through a raid, but items sent by mail get new ids (`MailSendService`, **CONFIRMED**). A container returned by insurance loses its rules.

## Game facts used

In the shared knowledge base (`$TARKOV_KB`):

- `items-quests/inventory-sort-operation.md`
- `items-quests/container-nesting-limits.md`
- `items-quests/freespace-grid-footprint.md`
- `ui/freespace-grid-item-view.md`
