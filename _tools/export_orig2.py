"""Exports the original Magicraft wand/relic icons out of every Unity asset file.

Wand icons are addressed by WandConfig.icon, relic icons by RelicConfig.nameID - 4000000.
One sprite can back several wands (configs share icon ids), so the name -> tags map is a list.
Sprites packed into an atlas need cropping with the sprite's own rect.
"""
import io
import json
import os
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
OUT = r"D:\minecraft-magicraft-1.21.2\_origicon"

UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

wands = json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8"))
relics = json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))

want = {}
wand_icon = {}
for w in wands:
    key = str(w["icon"])
    want.setdefault(key, []).append("wand_%d" % w["id"])
    wand_icon[w["id"]] = key
relic_sprite = {}
for r in relics:
    key = str(r["nameID"] - 4000000)
    want.setdefault(key, []).append("relic_%d" % r["id"])
    relic_sprite[r["id"]] = key

targets = []
for root, dirs, files in os.walk(GAME):
    for f in files:
        if f.endswith(".assets") or "ContentArchives" in root:
            targets.append(os.path.join(root, f))
targets.sort(key=lambda p: os.path.getsize(p), reverse=True)

os.makedirs(OUT, exist_ok=True)
done = {}
problems = []

for path in targets:
    if len(done) >= len(want):
        break
    try:
        env = UnityPy.load(path)
    except Exception as e:
        print("skip", os.path.basename(path), e)
        continue
    for o in env.objects:
        if o.type.name not in ("Sprite", "Texture2D"):
            continue
        try:
            d = o.read()
        except Exception:
            continue
        n = getattr(d, "m_Name", "")
        tags = want.get(n)
        if not tags or n in done:
            continue
        try:
            img = d.image
        except Exception as e:
            problems.append((n, "image error %s" % e))
            continue
        if o.type.name == "Sprite":
            rd = getattr(d, "m_RD", None)
            tex = getattr(rd, "texture", None) if rd else None
            tr = getattr(rd, "textureRect", None) if rd else None
            if tr is not None and tex is not None:
                tw, th = int(tex.m_Width), int(tex.m_Height)
                x, y, w, h = int(tr.x), int(tr.y), int(tr.width), int(tr.height)
                if (w, h) != img.size and w > 0 and h > 0:
                    base = tex.image
                    if base.size == (tw, th):
                        box = (x, th - y - h, x + w, th - y)   # Unity rects are bottom-left origin
                        img = base.crop(box)
                    else:
                        problems.append((n, "texture size mismatch %s vs %s" % (base.size, (tw, th))))
        for tag in tags:
            img.save(os.path.join(OUT, tag + ".png"))
        done[n] = (os.path.basename(path), img.size, len(tags))

missing = sorted(set(want) - set(done))
print("sprite names wanted", len(want), "found", len(done))
print("missing names", len(missing), missing[:20])
for p in problems[:15]:
    print("  problem", p)

from collections import Counter
print("sources:", Counter(v[0] for v in done.values()).most_common())
print("sizes:", Counter(v[1] for v in done.values()).most_common(6))
