"""Flags exported icons that look wrong: full-bleed art instead of a cut-out icon, or a
source sprite far larger than an icon (a hint that the atlas region, not the icon, was taken)."""
import io
import json
import os
import sys

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

ITEM = r"D:\minecraft-magicraft-1.21.2\src\main\resources\assets\magicraft\textures\item"

rows = []
for f in sorted(os.listdir(ITEM)):
    if not (f.startswith("wand_") or f.startswith("relic_")):
        continue
    im = Image.open(os.path.join(ITEM, f)).convert("RGBA")
    px = list(im.getdata())
    n = len(px)
    opaque = sum(1 for p in px if p[3] > 200) / n
    corner = [px[0][3], px[im.width - 1][3], px[-im.width][3], px[-1][3]]
    rows.append((f, round(opaque, 3), sum(1 for c in corner if c > 200)))

rows.sort(key=lambda r: -r[1])
print("most opaque (a real icon is a cut-out, so near 1.0 is suspicious):")
for r in rows[:8]:
    print("   %-18s opaque=%.3f opaque-corners=%d" % r)
print()
print("least opaque:")
for r in rows[-5:]:
    print("   %-18s opaque=%.3f opaque-corners=%d" % r)

full = [r[0] for r in rows if r[1] > 0.97]
print("\nfull-bleed count:", len(full), full[:10])
print("median opaque: %.3f" % sorted(r[1] for r in rows)[len(rows) // 2])
