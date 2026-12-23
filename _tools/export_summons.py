"""Exports the original Magicraft summon art (unit icons + unit model skins) for reference.

The seven summoned families live at unit ids 7001xx..7007xx. Their icons come from
Resources.Load("Textures/UnitIcons/<id>") and their skins from "Textures/UnitModels/<id>",
so the ResourceManager container is again the authoritative name -> asset mapping.

Nothing is written into the mod; output goes to _origunit/ so a human (or an ASCII dump) can
compare the vanilla silhouettes and palettes against the rigs in SummonParts.
"""
import io
import json
import os
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
OUT = r"D:\minecraft-magicraft-1.21.2\_origunit"

UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

units = json.loads(open(BASE + r"\UnitConfig.json", "rb").read().decode("utf-8"))
summons = [u["id"] for u in units if 700000 < u["id"] < 710000]
print("summon unit ids:", len(summons), summons[:12], "...")

env = UnityPy.load(GAME)
rm = None
types = {}
for o in env.objects:
    types[o.path_id] = o.type.name
    if o.type.name == "ResourceManager":
        rm = o.read()

want = {}
for uid in summons:
    want["textures/uniticons/%d" % uid] = "icon_%d" % uid
    want["textures/unitmodels/%d" % uid] = "skin_%d" % uid

index = {}
for p, v in rm.m_Container:
    lp = p.lower()
    if lp in want:
        index.setdefault(lp, []).append(v.m_PathID)
print("matched keys:", len(index), "of", len(want))

os.makedirs(OUT, exist_ok=True)
for f in os.listdir(OUT):
    if f.endswith(".png"):
        os.remove(os.path.join(OUT, f))

written = []
for key, pids in index.items():
    tag = want[key]
    # prefer a Sprite (what the UI draws); fall back to the texture itself
    sprites = [p for p in pids if types.get(p) == "Sprite"]
    texs = [p for p in pids if types.get(p) == "Texture2D"]
    pid = (sprites or texs)[0] if (sprites or texs) else None
    if pid is None:
        print("  no asset for", key)
        continue
    obj = next((o for o in env.objects if o.path_id == pid), None)
    if obj is None:
        print("  missing object for", key)
        continue
    try:
        img = obj.read().image.convert("RGBA")
    except Exception as e:
        print("  read fail", key, e)
        continue
    path = os.path.join(OUT, tag + ".png")
    img.save(path)
    written.append("%s %dx%d" % (tag, img.size[0], img.size[1]))

print("written:", len(written))
for w in sorted(written):
    print(" ", w)
