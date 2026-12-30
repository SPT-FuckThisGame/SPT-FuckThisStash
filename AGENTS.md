# Agent guide: Fuck This Stash

Read `skill://tarkov-modding` before any work in this repo. It holds the shared Tarkov/SPT conventions: environment variables, identity rules, build and package flow, runtime behaviour. For investigation also read `skill://tarkov-investigate`. When delegating, name these skills in the subagent's task context: subagents don't receive this file. This file holds only rules specific to this project; where it conflicts with the skill, this file wins.

## Project rules

- `docs/DESIGN.md` is the agreed behaviour. Update it when behaviour changes.
- `Planning/` and `Tiles/` must stay free of game and Unity types; the unit tests compile its sources directly. The same goes for `Rules/{CategoryFilter,CategoryNode,CheckState,ContainerRule,ListedNode,RuleEditor}.cs`.
- The server stores whatever layout it is sent. Every plan has to pass `PlanValidator` and `LayoutApplier.Simulate` before `ApplyAsync`. `PlanValidator` must not share code with the planner.
- A run must never score worse than the current layout, and a second Organize must move nothing. Both are covered by `ProfileTests`; don't relax them.
- `BatchEventsPatch` keeps large runs fast: 3,510 moves took 40.5 s without it and 0.37 s with it.
- The game's `GetRootItem` stops at the first container with a grid. It never leads from an item in a case to the stash.
- `BatchMoveOperation` may only hold listeners back for moves within the stash. Items that leave the character need every event.
- Walks up the parents of an item must stop at `OwnerItself`, otherwise they never end.
- UIFixes replaces `GridSortPanel.Sort`, and HarmonyX runs both prefixes. That is why `SortPatch` targets `ButtonClickHandler`.
- Anything drawn on item tiles must cover more than half of the tile in both directions, or the free space counter, ours and that of SPT-FreeSpace, moves or hides. Test with `tests/fixtures/LoadFreeSpace.cs`, run before `LoadPlugin.cs`.
- Never continue inside the callback of an inventory operation: the game sends the next command first then, and the server fails or ends up with another inventory. `Transactions` and `LayoutApplier` take care of it; run every operation through them.
- Only the topmost stack of a magazine or ammo pack can be taken out, and `LoadedAmmo.Next` lists just those. Take the others in another pass.
- Containers are unmanaged until the user enables them. Never enable one automatically.
- Smart Stash Manager has no license. Don't copy from it.

## Testing in the Editor

Use a disposable profile. `tests/fixtures/LoadPlugin.cs` starts the plugin in the main menu, once per Play session. `ContainerMoves.cs` moves items into a container, off the character, or organizes everything, and counts the events. `UnloadAmmo.cs` runs Unload ammo on the items `add-loaded-items.py` adds to the profile, `--full` leaves no free cell; close the server before the script. `MakePacksFoldable.cs` imitates the Foldables mod. The server writes its profile once per minute; wait for that before running `scripts/Compare-StashDump.py`.

## Persisted contracts

- Settings: sections and keys in `Settings.cs`, and the member names of `SortOption`, `CounterPosition` and `CapacityDisplay`.
- Rules file `BepInEx/config/FuckThisStash/<profileId>.json`: the property names of `ContainerRule` (camel case), `version`, `containers`, and the member names of `ContainerPriority`, `FirFilter` and `NestedContainers`.
- `sort-order.json`: the member names of `ItemKind`.
