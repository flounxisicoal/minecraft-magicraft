"""Compares the ResourceManager icon keys against the config ids they are supposed to address."""
import io
import json
import sys

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
rows = json.load(open(r"D:\minecraft-magicraft-1.21.2\_tools\resource_manager.json", encoding="utf-8"))
keys = set(r[0].lower() for r in rows)

wands = json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8"))
relics = json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))

wand_icons = sorted(set(w["icon"] for w in wands))
def num(k):
    tail = k.rsplit("/", 1)[1]
    return int(tail) if tail.isdigit() else None


wand_icon_keys = sorted(x for x in (num(k) for k in keys if "wandicons/" in k) if x is not None)
print("wand icons used:", len(wand_icons), "keys:", len(wand_icon_keys))
print("  used but missing:", [i for i in wand_icons if "textures/wandicons/%s" % i not in keys])
print("  keys unused:", [i for i in wand_icon_keys if i not in wand_icons][:20])

rids = sorted(r["id"] for r in relics)
relic_keys = sorted(x for x in (num(k) for k in keys if "relicicons/" in k) if x is not None)
print("relic ids:", len(rids), "keys:", len(relic_keys))
print("  ids but missing:", [i for i in rids if "textures/relicicons/%s" % i not in keys])
print("  keys unused:", [i for i in relic_keys if i not in rids][:20])

nameid = sorted(set(r["nameID"] for r in relics))
print("relic nameIDs:", len(nameid), "min", nameid[0], "max", nameid[-1])
