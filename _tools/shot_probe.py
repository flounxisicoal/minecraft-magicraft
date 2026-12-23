"""Measures what a summon rig actually occupies in a real client screenshot.

The offline preview only says what the model looks like; it cannot say how it lands on screen. This
reads a screenshot, masks pixels that differ from the scene's dominant colour, keeps the largest
connected blob, and prints its box, its size relative to the frame and its palette. That is the one
number the rigs are tuned against — "the creature covers 6% of the frame" — plus the colours the
texture actually produces under the game's lighting.
"""
import io
import sys
from collections import Counter

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

RAMP = "#%+=-:. "


def probe(path, cols=44, tol=26):
    img = Image.open(path).convert("RGB")
    w, h = img.size
    px = img.load()
    # background = the most common colour in the frame (sky or floor fills most of it)
    base = Counter()
    for y in range(0, h, 7):
        for x in range(0, w, 7):
            base[px[x, y]] += 1
    bg = base.most_common(1)[0][0]
    # ignore the HUD strips: top 12% and bottom 18% of the frame
    y0lim, y1lim = int(h * 0.12), int(h * 0.82)
    mask = [[False] * w for _ in range(h)]
    for y in range(y0lim, y1lim):
        for x in range(w):
            r, g, b = px[x, y]
            if abs(r - bg[0]) + abs(g - bg[1]) + abs(b - bg[2]) > tol * 3:
                mask[y][x] = True

    # largest connected blob (4-neighbour flood fill)
    best = None
    seen = [[False] * w for _ in range(h)]
    for y in range(y0lim, y1lim):
        for x in range(w):
            if not mask[y][x] or seen[y][x]:
                continue
            stack = [(x, y)]
            seen[y][x] = True
            pts = []
            while stack:
                cx, cy = stack.pop()
                pts.append((cx, cy))
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if y0lim <= ny < y1lim and 0 <= nx < w and mask[ny][nx] and not seen[ny][nx]:
                        seen[ny][nx] = True
                        stack.append((nx, ny))
            if best is None or len(pts) > len(best):
                best = pts
    if not best:
        print("  no foreground found")
        return
    xs = [p[0] for p in best]
    ys = [p[1] for p in best]
    minx, maxx, miny, maxy = min(xs), max(xs), min(ys), max(ys)
    bw, bh = maxx - minx + 1, maxy - miny + 1
    print("  frame %dx%d  background #%02X%02X%02X" % (w, h, bg[0], bg[1], bg[2]))
    print("  blob %d px at box x%d..%d y%d..%d (%dx%d = %.1f%% of frame, aspect %.2f)"
          % (len(best), minx, maxx, miny, maxy, bw, bh,
             100.0 * bw * bh / (w * h), bw / float(bh)))

    rows = max(1, int(round(cols * bh / float(bw) * 0.5)))
    print("  shape:")
    for r in range(rows):
        line = []
        for c in range(cols):
            xa = minx + int(c * bw / float(cols))
            xb = minx + max(xa + 1, int((c + 1) * bw / float(cols)))
            ya = miny + int(r * bh / float(rows))
            yb = miny + max(ya + 1, int((r + 1) * bh / float(rows)))
            hit = 0
            tot = 0
            for yy in range(ya, yb):
                for xx in range(xa, xb):
                    tot += 1
                    if mask[yy][xx]:
                        hit += 1
            frac = hit / float(max(1, tot))
            line.append(RAMP[min(len(RAMP) - 1, int((1.0 - frac) * (len(RAMP) - 1) + 0.5))])
        print("    |" + "".join(line) + "|")

    pal = Counter()
    for x, y in best:
        r, g, b = px[x, y]
        pal[(r // 20 * 20, g // 20 * 20, b // 20 * 20)] += 1
    total = sum(pal.values())
    print("  palette of blob:")
    for (r, g, b), n in pal.most_common(6):
        print("    #%02X%02X%02X %5.1f%%" % (r, g, b, 100.0 * n / total))


for p in sys.argv[1:]:
    print("=" * 78)
    print(p)
    probe(p)
