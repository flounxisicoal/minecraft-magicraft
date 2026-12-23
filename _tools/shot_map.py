"""Reads an in-game screenshot as a colour map instead of a blob hunt.

The first probe failed because the floor differs from the sky, so "not background" selected half the
frame. What is actually needed is orientation: where the horizon sits, where terrain is, and which
cluster near the centre of the frame is the summoned figure. This prints a coarse grid of colour
buckets with a legend, then reports the most saturated cluster inside the middle third.
"""
import io
import sys
from collections import Counter

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

LEGEND = {
    "y": (200, 160, 60),
    "w": (230, 230, 230),
    "g": (110, 160, 90),
    "G": (60, 110, 60),
    "b": (110, 150, 230),
    "B": (60, 90, 170),
    "r": (200, 80, 80),
    "R": (120, 40, 40),
    "m": (190, 110, 180),
    "c": (100, 200, 200),
    "k": (40, 40, 46),
    "s": (170, 170, 170),
    "S": (110, 110, 110),
    "t": (150, 130, 100),
}


def bucket(r, g, b):
    best, bestd = "?", 1e9
    for key, (lr, lg, lb) in LEGEND.items():
        d = (r - lr) ** 2 + (g - lg) ** 2 + (b - lb) ** 2
        if d < bestd:
            best, bestd = key, d
    return best


def show(path, cols=64):
    im = Image.open(path).convert("RGB")
    w, h = im.size
    small = im.resize((cols, max(1, int(cols * h / w * 0.5))), Image.BOX)
    px = small.load()
    print("  %dx%d -> %dx%d grid" % (w, h, small.size[0], small.size[1]))
    for y in range(small.size[1]):
        print("   |" + "".join(bucket(*px[x, y]) for x in range(small.size[0])) + "|")

    # the figure is the most saturated cluster in the middle third of the frame
    mid = im.crop((w // 3, h // 4, 2 * w // 3, 3 * h // 4)).convert("RGB")
    mp = mid.load()
    sat = Counter()
    pts = []
    for y in range(mid.size[1]):
        for x in range(mid.size[0]):
            r, g, b = mp[x, y]
            mx, mn = max(r, g, b), min(r, g, b)
            if mx - mn > 45 and mx > 70:
                sat[(r // 32 * 32, g // 32 * 32, b // 32 * 32)] += 1
                pts.append((x, y))
    if pts:
        xs = [p[0] for p in pts]
        ys = [p[1] for p in pts]
        print("  saturated cluster: %d px in middle crop, box x%d..%d y%d..%d"
              % (len(pts), min(xs), max(xs), min(ys), max(ys)))
        for (r, g, b), n in sat.most_common(6):
            print("    #%02X%02X%02X %5.1f%%" % (r, g, b, 100.0 * n / len(pts)))
    else:
        print("  no saturated cluster in the middle of the frame")


for p in sys.argv[1:]:
    print("=" * 80)
    print(p)
    show(p)
