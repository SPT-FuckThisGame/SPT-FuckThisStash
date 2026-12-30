"""Compares the stash a client reported (tests/fixtures, MODE=dump) with a saved SPT profile.

Usage: python scripts/Compare-StashDump.py <client dump> <profile.json> [--all]
With --all, items in slots and magazines count as well; UnloadAmmo.cs lists them, the other fixtures don't.
Exits with 1 when an item is missing on one side or lies elsewhere.
"""
import json
import sys


def server_items(path):
    with open(path, encoding="utf-8-sig") as file:
        inventory = json.load(file)["characters"]["pmc"]["Inventory"]
    children = {}
    for item in inventory["items"]:
        children.setdefault(item.get("parentId"), []).append(item)

    pending = [inventory["stash"]]
    while pending:
        for item in children.get(pending.pop(), []):
            location = item.get("location")
            in_grid = isinstance(location, dict)
            if not in_grid and "--all" not in sys.argv:
                continue
            place = (location["x"], location["y"], int(location["r"] in (1, "Vertical"))) if in_grid else (-1, -1, 0)
            stack = (item.get("upd") or {}).get("StackObjectsCount", 1)
            yield item["_id"], (item["parentId"], item["slotId"], *place, int(stack))
            pending.append(item["_id"])


def client_items(path):
    with open(path, encoding="utf-8-sig") as file:
        for line in file:
            identifier, parent, slot, x, y, rotation, stack = line.rstrip("\n").split("|")
            yield identifier, (parent, slot, int(x), int(y), int(rotation), int(stack))


client, server = dict(client_items(sys.argv[1])), dict(server_items(sys.argv[2]))
different = [i for i in client.keys() & server.keys() if client[i] != server[i]]
print(f"client {len(client)}, server {len(server)}, only client {len(client.keys() - server.keys())}, "
      f"only server {len(server.keys() - client.keys())}, different {len(different)}")
for identifier in different[:10]:
    print(identifier, client[identifier], server[identifier])
sys.exit(client != server)
