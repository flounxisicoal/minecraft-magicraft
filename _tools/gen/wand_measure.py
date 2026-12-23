"""Measure the held wand as a connected blob, not as a loose colour mask.

The tint mask alone is not enough: pale sky and HUD pixels can pass a chroma test and then drag the
reported bounding box to the screen edge, which is what made earlier iterations read a rod lying flat
when it was standing up. This keeps only the largest connected tinted component, so the numbers
describe the wand itself, and reports which of its two ends is brighter — the orb is drawn twice and
brighter, so that end is the tip.
"""

import argparse
import math
import sys
from collections import deque

from PIL import Image


def tinted(c):
    r, g, b = c
    return max(c) > 40 and (r - g) >= 45 and (b - g) >= 45


def largest_blob(px, w, h):
    seen = bytearray(w * h)
    best = []
    for y in range(h):
        for x in range(w):
            if seen[y * w + x] or not tinted(px[x, y]):
                continue
            q = deque([(x, y)])
            seen[y * w + x] = 1
            blob = []
            while q:
                cx, cy = q.popleft()
                blob.append((cx, cy))
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = cx + dx, cy + dy
                    if 0 <= nx < w and 0 <= ny < h and not seen[ny * w + nx] and tinted(px[nx, ny]):
                        seen[ny * w + nx] = 1
                        q.append((nx, ny))
            if len(blob) > len(best):
                best = blob
    return best


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('png')
    ap.add_argument('--ascii', action='store_true')
    args = ap.parse_args()

    im = Image.open(args.png).convert('RGB')
    w, h = im.size
    px = im.load()

    blob = largest_blob(px, w, h)
    if not blob:
        print('no tinted blob')
        return 1
    n = len(blob)
    mx = sum(p[0] for p in blob) / n
    my = sum(p[1] for p in blob) / n
    sxx = sum((p[0] - mx) ** 2 for p in blob) / n
    syy = sum((p[1] - my) ** 2 for p in blob) / n
    sxy = sum((p[0] - mx) * (p[1] - my) for p in blob) / n
    ang = 0.5 * math.atan2(2 * sxy, sxx - syy)
    ux, uy = math.cos(ang), math.sin(ang)
    t = [(p[0] - mx) * ux + (p[1] - my) * uy for p in blob]
    vx, vy = -uy, ux
    s = [(p[0] - mx) * vx + (p[1] - my) * vy for p in blob]
    lum = lambda c: 0.3 * c[0] + 0.6 * c[1] + 0.1 * c[2]

    def end(lo):
        cut = min(t) + 10 if lo else max(t) - 10
        sel = [p for p, tt in zip(blob, t) if (tt <= cut if lo else tt >= cut)]
        if not sel:
            sel = blob
        ex = sum(p[0] for p in sel) / len(sel)
        ey = sum(p[1] for p in sel) / len(sel)
        el = sum(lum(px[p[0], p[1]]) for p in sel) / len(sel)
        return ex, ey, el

    a = end(True)
    b = end(False)
    deg = math.degrees(math.atan2(-(b[1] - a[1]), b[0] - a[0]))
    print('pixels %d  (largest component)' % n)
    print('bbox   x %.3f-%.3f  y %.3f-%.3f'
          % (min(p[0] for p in blob) / w, max(p[0] for p in blob) / w,
             min(p[1] for p in blob) / h, max(p[1] for p in blob) / h))
    print('centre %.3f %.3f' % (mx / w, my / h))
    print('length %.0f px  width %.0f px  ratio %.2f'
          % (max(t) - min(t), max(s) - min(s), (max(t) - min(t)) / max(1e-6, max(s) - min(s))))
    print('end A  (%.3f %.3f)  lum %3.0f' % (a[0] / w, a[1] / h, a[2]))
    print('end B  (%.3f %.3f)  lum %3.0f' % (b[0] / w, b[1] / h, b[2]))
    print('A->B   angle %+.1f deg (0=right, +90=up, -90=down)' % deg)
    tip = 'B' if b[2] > a[2] else 'A'
    print('brighter end (the orb / tip): %s' % tip)
    if tip == 'B':
        print('SO ROD: pommel (%.3f %.3f) -> tip (%.3f %.3f)  screen angle %+.1f'
              % (a[0] / w, a[1] / h, b[0] / w, b[1] / h, deg))
    else:
        print('SO ROD: pommel (%.3f %.3f) -> tip (%.3f %.3f)  screen angle %+.1f'
              % (b[0] / w, b[1] / h, a[0] / w, a[1] / h, -deg if deg < 0 else deg - 180))

    if args.ascii:
        print()
        cols, rows = 80, 34
        keep = set(blob)
        for j in range(rows):
            line = ''
            for i in range(cols):
                x = int(w * i / cols)
                y = int(h * j / rows)
                hit = any((x + dx, y + dy) in keep for dx in range(0, max(1, w // cols))
                          for dy in range(0, max(1, h // rows)))
                line += '#' if hit else '.'
            print('%2d %s' % (j, line))
    return 0


if __name__ == '__main__':
    sys.exit(main())
