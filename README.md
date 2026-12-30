# Fuck This Stash

Sorts your stash, moves items into your containers by rules you set per container, and unloads your raid loot with one click. For SPT 5.0.

It replaces StashManagementHelper. Remove that mod before you install this one; while both are installed, Fuck This Stash stays off.

## Quick start

1. Right-click a container in your stash and choose **Manage container**. Pick what may go in and press **Save**. A cogwheel now marks the container.
2. Click the cogwheel button above the sort button in your stash. This is **Organize**: it sorts the stash and fills every managed container.

To manage everything at once, right-click the Organize button and choose **Manage all cases** or **Manage all backpacks and rigs**.

Containers you haven't enabled are never filled, emptied or rearranged. Nothing is enabled by default.

## Buttons

| Button | Click | Right-click |
|---|---|---|
| Sort | Sorts this container | Sort by value, sort by weight, undo last run; in containers also manage container |
| Organize (stash only) | Sorts the stash and all managed containers | Flatten guns, unload ammo, manage all cases, manage all backpacks and rigs, stop managing |
| Unload (stash only) | Moves found-in-raid items from your character to managed containers and the stash | - |

Organize and Unload are not shown in the trader screen.

Sort and Organize merge partial stacks and fold weapons first. You can switch that off in the settings. Found-in-raid items are never merged with others.

**Undo last run** in the menu of the sort button puts everything back where it was, as long as you haven't moved those items since. It covers Sort, Organize, Unload and Flatten. Merged stacks stay merged, folded weapons stay folded, and unloaded rounds stay unloaded.

## Unload

The button with the arrow takes the loot off your character: everything found in raid in your pockets, rig, backpack and secure container. Items go to the managed container with the highest priority that takes them, otherwise to free cells in the stash. Nothing already in the stash is moved.

Gear you take into a raid loses its found-in-raid mark, so after a raid this is exactly what you picked up.

What stays on you:

- **Equipped gear**, such as your guns, helmet, armor, rig and backpack. You can include found-in-raid gear in the settings.
- **Ammo and money.** The game never marks them as found in raid.
- **Containers with something else in them.** A looted backpack stays while your own items are in it; its loot is still unloaded.
- **Pinned and locked items.**

You can exclude the secure container in the settings, set a hotkey, or run Organize automatically afterwards.

## Flatten guns

Most guns take two rows only because of the magazine and the pistol grip. Flatten takes off the few parts that make a gun higher than one row, including tall scopes and drum magazines.

- **All guns:** right-click the Organize button and choose **Flatten guns**. It shows how many cells you save and asks first, then organizes the stash.
- **One gun:** right-click it and choose **Flatten**. Nothing else in the stash moves.

The parts go to managed containers that take them, otherwise to free cells. A gun is only taken apart if that saves more cells than its loose parts take. A managed container for magazines and one for weapon parts help a lot.

Pinned and locked guns stay as they are, and so do guns in containers you don't manage. A gun without its pistol grip can't be equipped until you put one back on; the game shows it in red. **Undo last run** puts the parts back, unless something else now lies in the way.

## Unload ammo

Right-click the Organize button and choose **Unload ammo** to empty every magazine, revolver and chamber in your stash. It shows how much is loaded and asks first. The rounds are merged into full stacks, then the stash is organized.

Ammo packs are left alone by default. Turn on **Include ammo packs** in the settings to empty them as well; the empty packs are thrown away.

What stays loaded:

- **Pinned and locked items.** Pin a gun or magazine to keep it ready.
- **Everything in containers you don't manage**, and everything you wear.
- **Rounds without room.** They fill up stacks you already have; if the rest doesn't fit, it stays where it is and you get a message.

**Undo last run** can't put rounds back.

## Container rules

| Setting | What it does |
|---|---|
| Managed by Organize | Switches the container on or off. The rules are kept. |
| Manage when locked | Off by default: a locked container is left alone. Turn it on to have its contents sorted, filled and unloaded as well, while the container itself stays where it is. |
| Priority | When several containers take an item, the one with the higher priority gets it. At the same priority, cases made for special items, such as an ammo case, come first, then containers whose rules allow only a few kinds of items, then containers inside other containers, then larger ones before smaller ones. Of several equal containers, the fullest one is filled up first. |
| Found in raid | Take any items, only found-in-raid ones, or only others. |
| Containers inside this one | **Keep**: containers inside stay, none are added. **Allow**: containers are treated like other items. **Deny**: containers inside are moved out. |
| Items and categories | Tick what may go in. A category also covers items that mods add to it later. While you search, a click on a category only changes the matches listed below it. |

**Streamer item case:** once managed, it collects what the quest Collector asks for, exactly one of each item and found in raid only. It gets them before all other containers, whatever the priorities; other copies are moved out. Copies in containers you don't manage are not used. The case is too small for everything on SPT 5.0, so items the quest no longer asks for start unticked. If you already manage the case, untick them yourself. When room runs out, large items stay outside.

When you change a rule, the next Organize also moves items that are already stored. Items that match no rule go to the stash. If there is no room for them, they stay where they are and the cogwheel shows an exclamation mark.

Large items are put into containers first, because they free the most space. To free as much as possible, set **Containers inside this one** to **Allow**: empty backpacks and cases then go into each other as far as the game permits.

The number next to an item is how many you have in your stash.

## Free space

Every container you own shows how full it is, such as `21/84`, in the stash as well as in raid. The number includes containers inside it and runs from green (empty) to red (full).

By default it sits in the top left corner of the tile and moves out of the way of names, tags and icons. In the settings you can move it to the top right or under the cogwheel, show the available cells instead of the used ones, or turn it off: everywhere, only on your character and in raid, or only on the flea market.

These are free cells, not a promise that an item fits: the free cells may be scattered, and containers don't take everything.

With [SPT-FreeSpace](https://github.com/rootdarkarchon/SPT-FreeSpace) installed, that mod shows the number and this one stays quiet. You don't need both.

## Pinned and locked items

- **Pinned** items keep their exact place. A pinned container is still filled if it is managed.
- **Locked** items are not touched, and neither is anything inside them. If you turn on **Manage when locked** in the rules of a container, it is treated like a pinned one instead. Inside another locked container it still isn't touched.

## Sort order

By default, containers come first, then large items, then the item type. Change the order in the settings menu (F12). To change the order of the item types, edit `BepInEx/config/FuckThisStash/sort-order.json`; it is read again with the next sort.

## Good to know

- Rules belong to one specific container. A container that comes back through insurance counts as a new one, so you have to set its rules again.
- With the Foldables mod, Organize decides for each empty managed backpack whether to fold it or to open and fill it. Folded backpacks inside other containers stay folded.
- Unload, Sort and Organize only work in the main menu, not in raid.
- Works with Fika. The mod only runs on your client and doesn't affect other players or a headless client.

## Files

- Rules: `BepInEx/config/FuckThisStash/<profile id>.json`
- Settings: `BepInEx/config/com.rootdarkarchon.fuckthisstash.cfg`

## Build

Set `TARKOV_SPT5_INSTALL` to your SPT 5.0 folder.

```powershell
.\scripts\Check.ps1            # build, unit tests and static checks
.\scripts\Build.ps1            # creates the zip in artifacts/release
.\scripts\Build.ps1 -Install   # also installs it; close the game first
```

## License

MIT, see [LICENSE](LICENSE). Parts are adapted from other mods, see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
