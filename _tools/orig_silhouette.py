"""Turns an original summon sprite into the two numbers a rig has to match.

For each exported sprite this prints (a) a coarse ASCII silhouette from the alpha channel, on a
fixed 32-column grid so families can be compared side by side, (b) the bounding box of the solid
pixels and the width:height ratio, and (c) the palette: the eight most common opaque colours with
their share. Colours and proportions are what make a rig read as "the same creature"; the ASCII
grid is how I read a shape without being able to look at the PNG.
"""
import io
import os
import sys
from collections import Counter

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

OUT = r"D:\minecraft-magicraft-1.21.2\_origunit"

WANT = [
    "pop_Teammates1_1.png",
    "pop_bobo_3head_0.png",
    "skull_Teammate2_Head.png",
    "light_Teammate4_1.png",
    "light_Teammate4Wall.png",
    "grimoire_Idle1.png",
    "genie_Idle1.png",
    "hive_Teammates7.png",
]

COLS = 28
RAMP = "#%+=-:. "


def analyze(path, cols=COLS):
    img = Image.open(path).convert("RGBA")
    w, h = img.size
    px = img.load()
    # bounding box of anything meaningfully opaque
    minx, miny, maxx, maxy = w, h, -1, -1
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 40:
                if x < minx:
                    minx = x
                if y < miny:
                    miny = y
                if x > maxx:
                    maxx = x
                if y > maxy:
                    maxy = y
    if maxx < 0:
        print("  (fully transparent)")
        return
    bw, bh = maxx - minx + 1, maxy - miny + 1
    print("  size %dx%d  solid bbox %dx%d at (%d,%d)  aspect %.2f (w/h)"
          % (w, h, bw, bh, minx, miny, bw / float(bh)))

    rows = max(1, int(round(cols * bh / float(bw) * 0.55)))
    print("  silhouette (%dx%d cell grid):" % (cols, rows))
    for r in range(rows):
        line = []
        for c in range(cols):
            x0 = minx + int(c * bw / float(cols))
            x1 = minx + max(x0 + 1, int((c + 1) * bw / float(cols)))
            y0 = miny + int(r * bh / float(rows))
            y1 = miny + max(y0 + 1, int((r + 1) * bh / float(rows)))
            tot = 0
            cover = 0
            for y in range(y0, min(y1, h)):
                for x in range(x0, min(x1, w)):
                    a = px[x, y][3]
                    tot += 1
                    if a > 40:
                        cover += 1
            frac = cover / float(max(1, tot))
            idx = min(len(RAMP) - 1, int((1.0 - frac) * (len(RAMP) - 1) + 0.5))
            line.append(RAMP[idx])
        print("    |" + "".join(line) + "|")

    colors = Counter()
    for y in range(miny, maxy + 1):
        for x in range(minx, maxx + 1):
            r, g, b, a = px[x, y]
            if a > 160:
                colors[(r // 24 * 24, g // 24 * 24, b // 24 * 24)] += 1
    total = sum(colors.values()) or 1
    print("  palette:")
    for (r, g, b), n in colors.most_common(8):
        print("    #%02X%02X%02X  %5.1f%%" % (r, g, b, 100.0 * n / total))


if len(sys.argv) > 1:
    WANT = sys.argv[1:]

for name in WANT:
    path = os.path.join(OUT, name)
    print("=" * 76)
    print(name)
    if not os.path.exists(path):
        print("  missing")
        continue
    analyze(path)
