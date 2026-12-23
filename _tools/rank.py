"""Candidate ranking for icon keys: prefer the sprite box a Resources.Load would return.

Across samples the real icon is a sprite whose textureRect is slightly inset inside a
128x128 source texture (e.g. rect (7,4,115,121) of tex 128x128, pixelsToUnits 180),
while look-alike entries are full-bleed rects or huge banner shapes.
"""
import collections
import io
import json
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

RES = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets"
BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

wands = json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8"))
relics = json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))
keys = set(str(w["icon"]) for w in wands) | set(str(r["nameID"] - 4000000) for r in relics)

env = UnityPy.load(RES)
per = collections.defaultdict(list)
for o in env.objects:
    if o.type.name != "Sprite":
        continue
    try:
        d = o.read()
    except Exception:
        continue
    n = getattr(d, "m_Name", "")
    if n not in keys:
        continue
    rd = getattr(d, "m_RD", None)
    tr = getattr(rd, "textureRect", None) if rd else None
    tex = getattr(rd, "texture", None) if rd else None
    tw = th = None
    if tex is not None:
        try:
            t = tex.read()
            tw, th = t.m_Width, t.m_Height
        except Exception:
            pass
    per[n].append({
        "pid": o.path_id,
        "rect": (int(tr.x), int(tr.y), int(tr.width), int(tr.height)) if tr else None,
        "tex": (tw, th),
        "ppu": getattr(d, "m_PixelsToUnits", None),
    })

feature = collections.Counter()
for n, lst in per.items():
    for c in lst:
        r = c["rect"]
        t = c["tex"]
        if r is None or t is None or t[0] is None:
            feature["norect"] += 1
            continue
        if t[0] <= 0:
            feature["texbad"] += 1
            continue
        inset = (r[0] > 0 or r[1] > 0 or r[0] + r[2] < t[0] or r[1] + r[3] < t[1])
        feature["inset" if inset else "fullbleed"] += 1
        feature["ppu=%s" % c["ppu"]] += 1
        feature["tex128" if t == (128, 128) else "tex%sx%s" % t] += 1

print("keys with sprites:", len(per))
for k, v in feature.most_common(25):
    print("  %-14s %d" % (k, v))
