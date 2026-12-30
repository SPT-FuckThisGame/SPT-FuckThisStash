"""Fills the stash of the agent's test profile with cases and loose items, for tests of large runs.

Usage: python tests/live/fill-stash.py [--write]

Only works on the profile named below. Close the game and the server first: the server keeps profiles in memory and
overwrites the file. A copy of the old file goes to artifacts/live/ before anything is written.
"""
import json, os, random, shutil, sys, time
from pathlib import Path

PROFILE = "6b2cec4658152f59ccb0c914"
RUNTIME = Path(os.environ["TARKOV_SPT5_INSTALL"]) / "SPT_Runtime"
CASES = [
    ("5c0a840b86f7742ffa4f2482", 4),  # THICC item case
    ("59fb042886f7746c5005a7b2", 3),  # item case
    ("5b7c710788a4506dec015957", 2),  # lucky scav junk box
    ("59fb023c86f7746d0d4b423c", 1),  # weapon case
    ("5aafbcd986f7745e590fff23", 1),  # medicine case
    ("5aafbde786f774389d0cbc0f", 2),  # ammunition case
]
BARTER = "5448eb774bdc2d0a728b4567"
AMMO = "5485a8684bdc2da71d8b4567"

path = RUNTIME / "user/profiles" / (PROFILE + ".json")
profile = json.loads(path.read_text("utf-8-sig"))
templates = json.loads((RUNTIME / "SPT_Data/database/templates/items.json").read_text("utf-8"))
handbook = {entry["Id"] for entry in json.loads((RUNTIME / "SPT_Data/database/templates/handbook.json").read_text("utf-8"))["Items"]}
inventory = profile["characters"]["pmc"]["Inventory"]
items = inventory["items"]
stash = inventory["stash"]
if any(item["_tpl"] == CASES[0][0] for item in items): sys.exit("The stash is filled already.")
random.seed(5)
counter = 0


def new_id():
    global counter
    counter += 1
    return "f7a5" + format(counter, "020x")


def is_a(template, parent):
    while template:
        if template == parent: return True
        template = templates.get(template, {}).get("_parent")
    return False


def props(template): return templates[template]["_props"]


def single_cell(template):
    p = props(template)
    return template in handbook and p.get("Width") == p.get("Height") == 1 and not p.get("QuestItem") and not p.get("Grids")


goods = [t for t in templates if templates[t]["_type"] == "Item" and is_a(t, BARTER) and single_cell(t) and props(t)["StackMaxSize"] == 1
         and not any(props(t).get(name) for name in ("MaxResource", "MaxRepairResource"))]
rounds = [t for t in templates if templates[t]["_type"] == "Item" and is_a(t, AMMO) and single_cell(t) and props(t)["StackMaxSize"] >= 40]


class Area:
    """The cells of a grid, filled from the top left."""

    def __init__(self, parent, slot, width, height, taken=()):
        self.parent, self.slot, self.width, self.height, self.taken = parent, slot, width, height, set(taken)

    def place(self, template, upd, start=0):
        w, h = props(template)["Width"], props(template)["Height"]
        for y in range(start, self.height - h + 1):
            for x in range(self.width - w + 1):
                cells = {(x + i, y + j) for i in range(w) for j in range(h)}
                if cells & self.taken: continue
                self.taken |= cells
                item = {"_id": new_id(), "_tpl": template, "parentId": self.parent, "slotId": self.slot, "location": {"x": x, "y": y, "r": 0}, "upd": upd}
                items.append(item)
                return item["_id"]
        return None


def loose():
    if random.random() < 0.2:
        template = random.choice(rounds)
        return template, {"StackObjectsCount": random.randint(1, props(template)["StackMaxSize"])}
    return random.choice(goods), {"StackObjectsCount": 1, "SpawnedInSession": random.random() < 0.5}


# Everything the profile has already lies in the first rows, attachments included.
first_row = max(item["location"]["y"] for item in items if item.get("parentId") == stash) + 8
grid = props(next(item["_tpl"] for item in items if item["_id"] == stash))["Grids"][0]["_props"]
area = Area(stash, "hideout", grid["cellsH"], grid["cellsV"])
cases = [(template, area.place(template, {"StackObjectsCount": 1}, first_row)) for template, count in CASES for _ in range(count)]
assert all(case for _, case in cases)
for template, case in cases:
    if template not in (CASES[0][0], CASES[1][0]): continue
    inside = props(template)["Grids"][0]
    content = Area(case, inside["_name"], inside["_props"]["cellsH"], inside["_props"]["cellsV"])
    for _ in range(content.width * content.height * 9 // 10): assert content.place(*loose())
for _ in range(280): assert area.place(*loose(), start=first_row)
for pocket in ("pocket1", "pocket2", "pocket4"):
    # The mannequins of the hideout have pockets, too.
    pockets = next(item["_id"] for item in items if item.get("slotId") == "Pockets" and item["parentId"] == inventory["equipment"])
    if not any(item.get("parentId") == pockets and item.get("slotId") == pocket for item in items):
        assert Area(pockets, pocket, 1, 1).place(random.choice(goods), {"StackObjectsCount": 1, "SpawnedInSession": True})

print(f"{counter} new items, {len(cases)} of them cases, from row {first_row} on; {len(items)} in total")
if "--write" in sys.argv:
    backup = Path(__file__).resolve().parents[2] / "artifacts/live" / f"agent-before-fill-{int(time.time())}.json"
    shutil.copy2(path, backup)
    path.write_text(json.dumps(profile, ensure_ascii=False, indent=2), "utf-8")
    print("Written. Old profile:", backup)
