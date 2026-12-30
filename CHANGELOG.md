# Changelog

What changed in Fuck This Stash for SPT 5.0, newest first. Versions for SPT 4.1 are in the [changelog of the `main` branch](https://github.com/SPT-FuckThisGame/SPT-FuckThisStash/blob/main/CHANGELOG.md).

## 1.2.0 (2026-12-30)

### Added

- **Streamer item case**: once managed, it collects exactly one of each item for the quest Collector, found in raid only, before all other containers. Duplicates and items not found in raid move out. This also applies to a case you already manage.
  - The case is too small for everything Collector asks for on SPT 5.0. When room runs out, large items stay outside.
  - The 6 items the case accepts but Collector no longer asks for start unticked. If you managed the case before this version, untick them yourself.
- **Manage when locked**, a rule per container (off by default): a locked container stays where it is, but its contents are sorted, filled and unloaded.
- Settings **Show on character and in raid** and **Show on the flea market** (both on by default): turn off the free space number in those places.

## 1.1.0 (2026-12-30)

### Added

- **Unload ammo**, in the right-click menu of the Organize button: empties the magazines, revolvers and chambers in your stash, merges the rounds into full stacks, then organizes. It shows how much is loaded and asks first. Pinned and locked items, containers you don't manage and what you wear stay loaded. Undo can't put rounds back.
- Setting **Include ammo packs** (off by default): Unload ammo empties ammo packs as well and throws the empty packs away.

### Changed

- Organize sorts the inside of every managed container, even if nothing new goes in. It overwrites layouts you made by hand in those containers.
- Free rows at the top apply only to the stash, no longer to containers.

## 1.0.0 (2026-12-30)

First release for SPT 5.0, with the features of version 0.2.0 for SPT 4.1. Rules, settings and the sort order file from SPT 4.1 stay compatible.

- **Sort** the stash or a single container by size, item type, value or weight. Partial stacks are merged and weapons folded first.
- **Organize** sorts the stash and moves items into your containers by the rules you set for each one: allowed items, priority, found in raid, and containers inside containers. No container is managed until you enable it.
- **Unload** moves everything found in raid from your character to managed containers and the stash.
- **Flatten guns** takes off the parts that make guns higher than one row, for all guns or a single one.
- **Undo last run** for Sort, Organize, Unload and Flatten.
- A number on every container shows how full it is, and a cogwheel marks the managed ones.
