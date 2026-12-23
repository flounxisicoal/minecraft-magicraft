import io
import json
import os
import sys

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

import UnityPy

BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
RES = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets"
OUT = r"D:\minecraft-magicraft-1.21.2\_origicon"
os.makedirs(OUT, exist_ok=True)

wands = json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8"))
relics = json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))

want = {}
for w in wands:
    want[str(w["icon"])] = "wand_%d" % w["id"]
for r in relics:
    want[str(r["nameID"] - 4000000)] = "relic_%d" % r["id"]

UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
env = UnityPy.load(RES)

saved = 0
sizes = {}
for o in env.objects:
    if o.type.name not in ("Sprite", "Texture2D"):
        continue
    try:
        d = o.read()
    except Exception:
        continue
    n = getattr(d, "m_Name", "")
    if n not in want:
        continue
    tag = want[n]
    p = os.path.join(OUT, tag + ".png")
    if os.path.exists(p):
        continue
    try:
        img = d.image
    except Exception as e:
        print("ERR", tag, n, e)
        continue
    img.save(p)
    sizes[tag] = img.size
    saved += 1

print("saved", saved, "of", len(want))
missing = sorted(set(want.values()) - set(sizes))
print("still missing:", len(missing), missing[:20])
small = {k: v for k, v in sizes.items() if v[0] < 16 or v[1] < 16}
print("tiny:", list(small.items())[:10])
import collections
print("size histogram:", collections.Counter(sizes.values()).most_common(8))
