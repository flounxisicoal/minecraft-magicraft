"""Measure a held wand against sky, without a debug tint.

The tinted mask needs a colour the world never uses, but with the debug hook removed the mesh is
painted from its own sprite. Against open sky the rod is simply the darkest large blob in the upper
part of the frame, so this restricts the search to that region: the hotbar and hand HUD sit low and
would otherwise chain onto the wand through shadowed terrain and report a bbox along the bottom edge,
which is exactly how the very first probe got a rod lying flat when it was standing up.

The ends are labelled by brightness. The orb is drawn a second time, brighter, so the bright end is
the tip and the dark end is the pommel in the fist.
"""

import argparse
import math
import sys
from collections import deque

from PIL import Image


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('png')
    ap.add_argument('--ascii', action='store_true')
    ap.add_argument('--below', type=float, default=0.88,
                    help='ignore pixels below this fraction of the height (HUD, hotbar, fist)')
    ap.add_argument('--luma', type=float, default=115.0, help='darker than this counts as wand')
    args = ap.parse_args()

    im = Image.open(args.png).convert('RGB')
    w, h = im.size
    px = im.load()
    ymax = int(h * args.below)

    lum = lambda c: 0.3 * c[0] + 0.6 * c[1] + 0.1 * c[2]
    seen = bytearray(w * h)
    best = []
    for y in range(ymax):
        for x in range(w):
            if seen[y * w + x] or lum(px[x, y]) >= args.luma:
                continue
            q = deque([(x, y)])
            seen[y * w + x] = 1
            blob = []
            while q:
                cx, cy = q.popleft()
                blob.append((cx, cy))
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = cx + dx, cy + dy
                    if 0 <= nx < w and 0 <= ny < ymax and not seen[ny * w + nx] \
                            and lum(px[nx, ny]) < args.luma:
                        seen[ny * w + nx] = 1
                        q.append((nx, ny))
            if len(blob) > len(best):
                best = blob

    n = len(best)
    if n < 200:
        print('no rod found (largest blob %d px)' % n)
        return 1

    mx = sum(p[0] for p in best) / n
    my = sum(p[1] for p in best) / n
    sxx = sum((p[0] - mx) ** 2 for p in best) / n
    syy = sum((p[1] - my) ** 2 for p in best) / n
    sxy = sum((p[0] - mx) * (p[1] - my) for p in best) / n
    ang = 0.5 * math.atan2(2 * sxy, sxx - syy)
    ux, uy = math.cos(ang), math.sin(ang)
    t = [(p[0] - mx) * ux + (p[1] - my) * uy for p in best]
    vx, vy = -uy, ux
    s = [(p[0] - mx) * vx + (p[1] - my) * vy for p in best]

    def end(lo):
        cut = min(t) + 10 if lo else max(t) - 10
        sel = [p for p, tt in zip(best, t) if (tt <= cut if lo else tt >= cut)]
        return (sum(p[0] for p in sel) / len(sel) / w,
                sum(p[1] for p in sel) / len(sel) / h,
                sum(lum(px[p[0], p[1]]) for p in sel) / len(sel))

    a, b = end(True), end(False)
    # Pixel-space angle: the frame is not square, so normalised fractions would tilt the answer.
    deg = math.degrees(math.atan2(-(b[1] - a[1]) * h, (b[0] - a[0]) * w))
    print('pixels %d' % n)
    print('bbox   x %.3f-%.3f  y %.3f-%.3f'
          % (min(p[0] for p in best) / w, max(p[0] for p in best) / w,
             min(p[1] for p in best) / h, max(p[1] for p in best) / h))
    print('length %.0f px  width %.0f px  ratio %.2f'
          % (max(t) - min(t), max(s) - min(s), (max(t) - min(t)) / max(1e-6, max(s) - min(s))))
    print('end A (%.3f %.3f) lum %3.0f' % a)
    print('end B (%.3f %.3f) lum %3.0f' % b)
    tip, pom = (a, b) if a[2] > b[2] else (b, a)
    print('pommel (%.3f %.3f) -> tip (%.3f %.3f)  angle %+.1f deg above horizontal'
          % (pom[0], pom[1], tip[0], tip[1], deg if tip is a else -deg))

    if args.ascii:
        cols, rows = 80, 34
        keep = set(best)
        for j in range(rows):
            line = ''
            for i in range(cols):
                x = int(w * i / cols)
                y = int(h * j / rows)
                hit = any((x + dx, y + dy) in keep
                          for dx in range(max(1, w // cols)) for dy in range(max(1, h // rows)))
                line += '#' if hit else '.'
            print('%2d %s' % (j, line))
    return 0


if __name__ == '__main__':
    sys.exit(main())
