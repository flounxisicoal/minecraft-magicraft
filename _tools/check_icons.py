"""Sanity checks over the generated item sprites: size, coverage, brightness, uniqueness."""
import io
import os
import sys
from collections import Counter

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

TEX = r"D:\minecraft-magicraft-1.21.2\src\main\resources\assets\magicraft\textures\item"

bad = []
cov = Counter()
hashes = {}
lums = []
for name in sorted(os.listdir(TEX)):
    if not name.startswith(("wand_", "relic_")):
        continue
    img = Image.open(os.path.join(TEX, name)).convert("RGBA")
    if img.size != (16, 16):
        bad.append((name, "size", img.size))
        continue
    px = img.load()
    solid = 0
    total = 0
    for y in range(16):
        for x in range(16):
            r, g, b, a = px[x, y]
            if a:
                solid += 1
                total += (r + g + b) / 3.0
    cov[solid] += 1
    if solid:
        lums.append(total / solid)
    if solid < 30:
        bad.append((name, "sparse", solid))
    if solid > 190:
        bad.append((name, "blob", solid))
    key = img.tobytes()
    if key in hashes:
        bad.append((name, "duplicate of " + hashes[key]))
    hashes[key] = name

print("sprites:", len(hashes))
print("coverage: min %d max %d mean %.1f" % (min(cov), max(cov), sum(k * v for k, v in cov.items()) / sum(cov.values())))
print("mean body luminance: %.1f" % (sum(lums) / len(lums)))
print("problems:", len(bad))
for b in bad[:20]:
    print("  ", b)
