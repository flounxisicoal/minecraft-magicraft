"""Coverage check: does the game asset index have an icon for every id our mod actually ships?"""
import io
import json
import os
import sys

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
ROOT = r"D:\minecraft-magicraft-1.21.2"
ITEMS = os.path.join(ROOT, r"src\main\resources\assets\magicraft\textures\item")

rows = json.load(open(os.path.join(ROOT, r"_tools\resource_manager.json"), encoding="utf-8"))
keys = set(r[0].lower() for r in rows)

wands = {w["id"]: w for w in json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8"))}
relics = {r["id"]: r for r in json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))}

mod_wand = sorted(int(f.split("_")[1].split(".")[0]) for f in os.listdir(ITEMS) if f.startswith("wand_"))
mod_relic = sorted(int(f.split("_")[1].split(".")[0]) for f in os.listdir(ITEMS) if f.startswith("relic_"))

print("mod wands", len(mod_wand), "relics", len(mod_relic))
print("config has wand entries:", sum(1 for i in mod_wand if i in wands), "relics:", sum(1 for i in mod_relic if i in relics))

miss_w = []
for i in mod_wand:
    w = wands.get(i)
    if not w:
        miss_w.append((i, "NO CONFIG"))
        continue
    k = "textures/wandicons/%s" % w["icon"]
    if k not in keys:
        miss_w.append((i, "icon=%s%s" % (w["icon"], " (iconH=%s)" % w["iconH"] if w.get("iconH") else "")))
print("wands without icon asset:", len(miss_w), miss_w[:20])

miss_r = [(i, relics[i].get("skinName")) for i in mod_relic
          if "textures/relicicons/%d" % i not in keys]
print("relics without icon asset:", len(miss_r))
for m in miss_r[:30]:
    print("   ", m)
