# Changelog

What changed in Fuck This Stash for SPT 4.1, newest first. Versions for SPT 5.0 are in the [changelog of the `spt5` branch](https://github.com/SPT-FuckThisGame/SPT-FuckThisStash/blob/spt5/CHANGELOG.md).

## 0.4.0 (2026-12-30)

### Added

- **Streamer item case**: once managed, it collects exactly one of each item for the quest Collector, found in raid only, before all other containers. Duplicates and items not found in raid move out. This also applies to a case you already manage.
- **Manage when locked**, a rule per container (off by default): a locked container stays where it is, but its contents are sorted, filled and unloaded.
- Settings **Show on character and in raid** and **Show on the flea market** (both on by default): turn off the free space number in those places.

### Fixed

- The rule window no longer lists a category without a name.

## 0.3.0 (2026-12-30)

### Added

- **Unload ammo**, in the right-click menu of the Organize button: empties the magazines, revolvers and chambers in your stash, merges the rounds into full stacks, then organizes. It shows how much is loaded and asks first. Pinned and locked items, containers you don't manage and what you wear stay loaded. Undo can't put rounds back.
- Setting **Include ammo packs** (off by default): Unload ammo empties ammo packs as well and throws the empty packs away.

### Changed

- Organize sorts the inside of every managed container, even if nothing new goes in. It overwrites layouts you made by hand in those containers.
- Free rows at the top apply only to the stash, no longer to containers.

### Fixed

- After a large move, the steps that followed could reach the server in reverse order, so your stash no longer matched the saved profile. This affected Flatten guns, Unload with Organize afterwards, and Organize itself.

## 0.2.0 (2026-12-30)

### Changed

- At the same priority, Organize prefers cases made for special items, then containers whose rules allow only a few kinds of items, then containers inside other containers, then larger ones. Of several equal containers, it fills up the fullest one first.
- A case stored in a small container can swap places with items in a better one that is full.
- Moving many items into containers takes less time.

### Fixed

- **Save for all containers of this type** now reaches all of them. For a container inside another one, it missed those elsewhere in the stash.

## 0.1.0 (2026-12-29)

First release.

- **Sort** the stash or a single container by size, item type, value or weight. Partial stacks are merged and weapons folded first.
- **Organize** sorts the stash and moves items into your containers by the rules you set for each one: allowed items, priority, found in raid, and containers inside containers. No container is managed until you enable it.
- **Unload** moves everything found in raid from your character to managed containers and the stash.
- **Flatten guns** takes off the parts that make guns higher than one row, for all guns or a single one.
- **Undo last run** for Sort, Organize, Unload and Flatten.
- A number on every container shows how full it is, and a cogwheel marks the managed ones.
