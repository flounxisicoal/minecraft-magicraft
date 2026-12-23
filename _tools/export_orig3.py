"""Exports the original Magicraft wand/relic icons into the mod's item texture folder.

The game loads icons through Resources.Load("Textures/WandIcons/<icon>") and
Resources.Load("Textures/RelicIcons/<id>"), so Unity's ResourceManager container is the
authoritative name -> asset mapping. Each icon key appears twice (a Texture2D and a Sprite);
the Sprite is what the UI draws. Keys whose sprite is missing from the index fall back to a
same-named sprite picked by shape.

Only ids the mod already ships are exported; the config's endless-mode extras stay untouched.
"""
import io
import json
import os
import shutil
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
RAW = r"D:\minecraft-magicraft-1.21.2\_origicon"
DST = r"D:\minecraft-magicraft-1.21.2\src\main\resources\assets\magicraft\textures\item"
ICON = 128

UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

wands = json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8"))
relics = json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))

shipped = set(os.listdir(DST))
want = {}           # resource path -> [output tags]
for w in wands:
    tag = "wand_%d" % w["id"]
    if tag + ".png" in shipped:
        want.setdefault("textures/wandicons/%s" % w["icon"], []).append(tag)
for r in relics:
    tag = "relic_%d" % r["id"]
    if tag + ".png" in shipped:
        want.setdefault("textures/relicicons/%s" % r["id"], []).append(tag)

print("icon keys wanted:", len(want), "tags:", sum(len(v) for v in want.values()))

env = UnityPy.load(GAME)
rm = None
types = {}
for o in env.objects:
    types[o.path_id] = o.type.name
    if o.type.name == "ResourceManager":
        rm = o.read()

index = {}
for p, v in rm.m_Container:
    lp = p.lower()
    if lp in want:
        index.setdefault(lp, []).append(v.m_PathID)

chosen = {}
for key, pids in index.items():
    sprites = [p for p in pids if types.get(p) == "Sprite"]
    if sprites:
        for tag in want[key]:
            chosen[tag] = sprites[0]

# keys with no indexed sprite: find a same-named sprite, preferring a square icon-sized box
left = {k: v for k, v in want.items() if not any(t in chosen for t in v)}
names = set(k.rsplit("/", 1)[1] for k in left)
cands = {}
for o in env.objects:
    if o.type.name != "Sprite":
        continue
    try:
        d = o.read()
    except Exception:
        continue
    n = getattr(d, "m_Name", "")
    if n not in names:
        continue
    rd = getattr(rd_ := getattr(d, "m_RD", None), "textureRect", None)
    if rd is None:
        continue
    w_, h_ = int(rd.width), int(rd.height)
    cands.setdefault(n, []).append((min(w_, h_), w_ * h_, o.path_id))

for key, tags in left.items():
    n = key.rsplit("/", 1)[1]
    pool = [c for c in cands.get(n, []) if c[0] >= 96] or cands.get(n, [])
    if not pool:
        print("  no fallback for", key, tags)
        continue
    best = max(pool, key=lambda c: (c[0], c[1]))
    for tag in tags:
        chosen[tag] = best[2]
    print("  fallback %-28s -> %s" % (key, best[2]))

by_id = {}
for tag, pid in chosen.items():
    by_id.setdefault(pid, []).append(tag)

os.makedirs(RAW, exist_ok=True)
for f in os.listdir(RAW):
    if f.endswith(".png"):
        os.remove(os.path.join(RAW, f))

written = {}
for o in env.objects:
    tags = by_id.get(o.path_id)
    if not tags:
        continue
    try:
        img = o.read().image.convert("RGBA")
    except Exception as e:
        print("  read fail", tags, e)
        continue
    if img.size != (ICON, ICON):
        img = img.resize((ICON, ICON), 1)
    for tag in tags:
        img.save(os.path.join(RAW, tag + ".png"))
        written[tag] = True

all_tags = [t for tags in want.values() for t in tags]
lost = [t for t in all_tags if t not in written]
print("exported", len(written), "of", len(all_tags), "missing", lost[:20])

for tag in all_tags:
    src = os.path.join(RAW, tag + ".png")
    if os.path.exists(src):
        shutil.copyfile(src, os.path.join(DST, tag + ".png"))
print("copied into", DST)
