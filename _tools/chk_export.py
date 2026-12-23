import io
import json
import os
import sys

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
OUT = r"D:\minecraft-magicraft-1.21.2\_origicon"

relics = json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))
wands = json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8"))

have_rel = set(int(p.split("_")[1].split(".")[0]) for p in os.listdir(OUT) if p.startswith("relic_"))
have_wand = set(int(p.split("_")[1].split(".")[0]) for p in os.listdir(OUT) if p.startswith("wand_"))

rids = [r["id"] for r in relics]
wids = [w["id"] for w in wands]
print("relic cfg", len(rids), "unique", len(set(rids)), "have", len(have_rel))
print("  missing:", sorted(set(rids) - have_rel)[:20])
print("  extra:", sorted(have_rel - set(rids))[:20])
print("wand cfg", len(wids), "unique", len(set(wids)), "icons", len(set(w['icon'] for w in wands)), "have", len(have_wand))
print("  missing ids:", sorted(set(wids) - have_wand)[:20])

# which wands share icons
import collections
by_icon = collections.defaultdict(list)
for w in wands:
    by_icon[w["icon"]].append(w["id"])
shared = {k: v for k, v in by_icon.items() if len(v) > 1}
print("shared icons:", len(shared), list(shared.items())[:8])
