# Agent guide: Fuck This Stash

This branch targets SPT 5.0 (IL2CPP); `main` targets SPT 4.1. Read `skill://tarkov5-modding` before any work here. It holds the shared conventions: environment variables, identity rules, build and package flow, runtime behaviour. For investigation also read `skill://tarkov5-investigate`. When delegating, name these skills in the subagent's task context: subagents don't receive this file. This file holds only rules specific to this project; where it conflicts with the skill, this file wins.

## Project rules

- `docs/DESIGN.md` is the agreed behaviour. Update it when behaviour changes.
- `Planning/` and `Tiles/` must stay free of game and Unity types; the unit tests compile its sources directly. The same goes for `Rules/{CategoryFilter,CategoryNode,CheckState,ContainerRule,ListedNode,RuleEditor,RuleFile}.cs`.
- The server stores whatever layout it is sent. Every plan has to pass `PlanValidator` and `LayoutApplier.Simulate` before `ApplyAsync`. `PlanValidator` must not share code with the planner.
- A run must never score worse than the current layout, and a second Organize must move nothing. Both are covered by `ProfileTests`; don't relax them.
- `BatchMoveOperation`: `ExecuteInternal` must catch everything, roll back and call the callback with a failed result, or the caller waits forever.
- The server accepts a request before the client applies it. When the client fails, `LayoutApplier` therefore sends the old positions as a second request. Never drop that: without it, client and server disagree from then on.
- Objects of `BatchMoveOperation`, `StashMenu`, `RuleWindow` and `MarkerGraphic` are never collected. They must let go of items and controllers when they are done, also after a failure.
- `BatchEventsPatch` keeps large runs fast. On 4.1, 3,510 moves took 40.5 s without it and 0.37 s with it.
- The game's `GetRootItem` stops at the first container with a grid. It never leads from an item in a case to the stash.
- `BatchMoveOperation` may only hold listeners back for moves within the stash. Items that leave the character need every event.
- Walks up the parents of an item must stop at `OwnerItself`, otherwise they never end.
- UIFixes replaces `GridSortPanel.Sort`, and HarmonyX runs both prefixes. That is why `SortPatch` targets `ButtonClickHandler`.
- Anything drawn on item tiles must cover more than half of the tile in both directions, or the free space counter, ours and that of SPT-FreeSpace, moves or hides. Test with `tests/fixtures/LoadFreeSpace.cs`, run before `LoadPlugin.cs`.
- Only the topmost stack of a magazine or ammo pack can be taken out, and `LoadedAmmo.Next` lists just those. Take the others in another pass.
- Containers are unmanaged until the user enables them. Never enable one automatically.
- Smart Stash Manager has no license. Don't copy from it.

## Testing in the game

There is no Editor for 5.0. Use the agent's own profile, never another one; the snippets check it. The user starts and closes the game.

- `tests/live/BatchMoves.cs` tests the moves and Undo, also with an exception thrown halfway through. `tests/live/Ui.cs` tests menus, windows and tiles with the stash screen open. Both run through DevBridge (`$TARKOV_SPT5_TOOLS/DevBridge/scripts/Invoke-Bridge5.ps1`) in the main menu.
- `tests/live/UnloadAmmo.cs` tests Unload ammo on the items `tests/live/add-loaded-items.py` adds. Run the script with game and server closed.
- Compare with the server after every change: `scripts/Compare-StashDump.py`. The server writes a changed profile once per minute; wait for that first.
- `tests/live/fill-stash.py --write` fills the stash of the test profile. Game and server have to be closed.
- Never resend a snippet that moves items after a timeout.

## Persisted contracts

- Settings: sections and keys in `Settings.cs`, and the member names of `SortOption`, `CounterPosition` and `CapacityDisplay`.
- Rules file `BepInEx/config/FuckThisStash/<profileId>.json`: the property names of `ContainerRule` (camel case), `version`, `containers`, and the member names of `ContainerPriority`, `FirFilter` and `NestedContainers`.
- `sort-order.json`: the member names of `ItemKind`.
