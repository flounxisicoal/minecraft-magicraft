"""Checks the exported icon set for collisions and builds a contact sheet for human review."""
import io
import json
import os
import sys

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

ROOT = r"D:\minecraft-magicraft-1.21.2"
BASE = os.path.join(ROOT, "_gamedata")
ITEM = os.path.join(ROOT, r"src\main\resources\assets\magicraft\textures\item")
RAW = os.path.join(ROOT, "_origicon")


def load(p):
    with open(os.path.join(BASE, p), "rb") as f:
        return json.loads(f.read().decode("utf-8"))


wands = {w["id"]: w for w in load("WandConfig.json")}
relics = {r["id"]: r for r in load("RelicConfig.json")}

# byte-identical icons mean two ids drew the same picture
sig = {}
for f in sorted(os.listdir(ITEM)):
    if not (f.startswith("wand_") or f.startswith("relic_")):
        continue
    with open(os.path.join(ITEM, f), "rb") as fh:
        sig.setdefault(fh.read(), []).append(f)
dupes = [v for v in sig.values() if len(v) > 1]
print("distinct images:", len(sig), "of", sum(len(v) for v in sig.values()))
print("duplicate groups:", len(dupes))
for d in dupes[:10]:
    print("   ", d)

# contact sheet, 16 per row
names = sorted(sig_key for group in sig.values() for sig_key in group)
CELL = 64
COLS = 16
rows = (len(names) + COLS - 1) // COLS
sheet = Image.new("RGBA", (COLS * CELL, rows * (CELL + 14)), (28, 28, 32, 255))
from PIL import ImageDraw
draw = ImageDraw.Draw(sheet)
for i, n in enumerate(names):
    im = Image.open(os.path.join(ITEM, n)).convert("RGBA").resize((CELL, CELL), 1)
    x = (i % COLS) * CELL
    y = (i // COLS) * (CELL + 14)
    sheet.alpha_composite(im, (x, y))
    draw.text((x + 2, y + CELL), n.replace("wand_", "W").replace("relic_", "R"), fill=(200, 200, 200))
out = os.path.join(ROOT, "_preview", "icon_sheet.png")
os.makedirs(os.path.dirname(out), exist_ok=True)
sheet.save(out)
print("sheet:", out, sheet.size)
