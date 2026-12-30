"""Adds loaded magazines, guns and ammo packs to the stash of the agent's test profile, for UnloadAmmo.cs.

Usage: python tests/live/add-loaded-items.py <SPT_Runtime folder> <profile id> <backup file>

Close the game and the server first: the server keeps profiles in memory and overwrites the file. The old profile is
copied to the backup file, which must not exist yet.
"""
import json
import shutil
import sys
from pathlib import Path

runtime, profile_id, backup = Path(sys.argv[1]), sys.argv[2], Path(sys.argv[3])
path = runtime / "user/profiles" / (profile_id + ".json")
if backup.exists(): sys.exit("The backup file exists already.")
profile = json.loads(path.read_text("utf-8-sig"))
templates = json.loads((runtime / "SPT_Data/database/templates/items.json").read_text("utf-8"))
by_name = {template["_name"]: key for key, template in templates.items()}
inventory = profile["characters"]["pmc"]["Inventory"]
items, stash = inventory["items"], inventory["stash"]
counter = 0

PS, BP = "patron_545x39_PS", "patron_545x39_BP"
MAGAZINE = "mag_ak74_izhmash_6L23_545x39_30"
CASE = templates["59fb042886f7746c5005a7b2"]["_name"]  # item case


def props(name): return templates[by_name[name]]["_props"]


def add(name, parent, slot, location=None, count=1, **upd):
    global counter
    counter += 1
    item = {"_id": "f7a6" + format(counter, "020x"), "_tpl": by_name[name], "parentId": parent, "slotId": slot, "upd": {"StackObjectsCount": count, **upd}}
    if location is not None: item["location"] = location
    items.append(item)
    return item["_id"]


def load(holder, *stacks):
    for index, (name, count) in enumerate(stacks): add(name, holder, "cartridges", index, count)


class Area:
    """The cells of a grid, filled from the top left."""

    def __init__(self, parent, slot, width, height):
        self.parent, self.slot, self.width, self.height, self.taken = parent, slot, width, height, set()

    def place(self, name, reserve=0, **upd):
        w, h = props(name)["Width"] + reserve, props(name)["Height"] + reserve
        for y in range(self.height - h + 1):
            for x in range(self.width - w + 1):
                cells = {(x + i, y + j) for i in range(w) for j in range(h)}
                if cells & self.taken: continue
                self.taken |= cells
                return add(name, self.parent, self.slot, {"x": x, "y": y, "r": 0}, **upd)
        return None


def open_case(name, loose):
    grid = templates[by_name[name]]["_props"]["Grids"][0]
    return Area(loose.place(name), grid["_name"], grid["_props"]["cellsH"], grid["_props"]["cellsV"])


grid = props(templates[next(item["_tpl"] for item in items if item["_id"] == stash)]["_name"])["Grids"][0]["_props"]
loose = Area(stash, "hideout", grid["cellsH"], grid["cellsV"])
# Everything the profile has already lies in the first rows, attachments included.
first_row = max((item["location"]["y"] for item in items if item.get("parentId") == stash), default=-8) + 8
loose.taken |= {(x, y) for x in range(loose.width) for y in range(first_row)}

for _ in range(5): load(loose.place(MAGAZINE), (PS, 30))
load(loose.place(MAGAZINE), (PS, 10), (BP, 10), (PS, 10))  # mixed: one pass per stack
loose.place(PS, count=50)
loose.place(BP, count=59)

rifle = loose.place("weapon_izhmash_ak74n_545x39", reserve=2)  # parts make guns larger
load(add(MAGAZINE, rifle, "mod_magazine"), (BP, 29))
add(BP, rifle, "patron_in_weapon")
add("40 VOG-25", add("launcher_ak_toz_gp25_40_vog", rifle, "mod_launcher"), "patron_in_weapon")

shotgun = loose.place("weapon_izhmeh_mr43e-1c_12g")
shell = next(name for name in by_name if name.startswith("patron_12x70_"))
for chamber in props("weapon_izhmeh_mr43e-1c_12g")["Chambers"]: add(shell, shotgun, chamber["_name"])

revolver = loose.place("weapon_chiappa_rhino_50ds_9x33R", reserve=2)
cylinder_slot = next(slot for slot in props("weapon_chiappa_rhino_50ds_9x33R")["Slots"] if slot["_name"] == "mod_magazine")
cylinder = templates[cylinder_slot["_props"]["filters"][0]["Filter"][0]]["_name"]
cylinder_id = add(cylinder, revolver, "mod_magazine")
for camora in props(cylinder)["Slots"]:
    add(templates[camora["_props"]["filters"][0]["Filter"][0]]["_name"], cylinder_id, camora["_name"])

# These have to stay loaded.
load(loose.place(MAGAZINE, PinLockState="Pinned"), (PS, 30))
load(loose.place(MAGAZINE, PinLockState="Locked"), (PS, 30))
load(open_case(CASE, loose).place(MAGAZINE), (PS, 30))

# UnloadAmmo.cs manages this one.
managed = open_case(CASE, loose)
load(managed.place(MAGAZINE), (PS, 30))

packs = []
for template in templates.values():
    slots = template["_props"].get("StackSlots") if template["_type"] == "Item" else None
    content = templates.get(slots[0]["_props"]["filters"][0]["Filter"][0]) if slots else None
    if content and content["_props"]["StackMaxSize"] < slots[0]["_max_count"]: packs.append((template["_name"], slots[0]["_max_count"], content))
for pack, count, content in packs[:2]:  # both hold more than one stack
    size = content["_props"]["StackMaxSize"]
    load(loose.place(pack), *((content["_name"], min(size, count - start)) for start in range(0, count, size)))

shutil.copy2(path, backup)
path.write_text(json.dumps(profile, ensure_ascii=False, indent=2), "utf-8")
print(f"{counter} items added, managed container {managed.parent}")
