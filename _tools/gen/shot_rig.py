"""Measure the summoned rig in a real client screenshot against its own paint palette.

A difference against the baseline is not usable here: consecutive dev runs re-copy the world and
re-position the camera, so the terrain line and the HUD differ by more pixels than the creature
does. Naming the creature by its palette instead is stable, because GenTextures paints each family
with colours nothing else in the scene uses.

Usage: python shot_rig.py <screenshot.png> <kind> [--ascii]
"""
import sys

from PIL import Image

PALETTES = {
    1: ("pop", [(0x20, 0x5C, 0x9C), (0x30, 0x78, 0xC0), (0x30, 0x90, 0xD8), (0x10, 0x20, 0x40), (0xC0, 0xD8, 0xD8)]),
    2: ("skull", [(0x58, 0x48, 0x48), (0xD8, 0xD8, 0xD8), (0xF0, 0xE8, 0xE0), (0x18, 0x10, 0x10), (0xB8, 0xE8, 0xF0)]),
    3: ("hand", [(0x70, 0x60, 0x70), (0xD8, 0xC8, 0xC8), (0xF0, 0xE8, 0xE8), (0x28, 0x10, 0x18), (0xFF, 0x8C, 0xA8)]),
    4: ("light", [(0x50, 0x78, 0xA8), (0x9C, 0xC8, 0xE8), (0xE8, 0xF4, 0xFF), (0x20, 0x38, 0x48), (0xFF, 0xFF, 0xFF)]),
    5: ("grimoire", [(0x48, 0x18, 0x28), (0x78, 0x30, 0x48), (0xC0, 0x60, 0x48), (0x30, 0x10, 0x08), (0xF0, 0xD8, 0xA0)]),
    6: ("genie", [(0x38, 0x10, 0x2C), (0x78, 0x30, 0x48), (0xFF, 0xB0, 0x70), (0x14, 0x00, 0x08)]),
    7: ("hive", [(0x58, 0x18, 0x2C), (0xA8, 0x48, 0x60), (0xC0, 0x60, 0x78), (0x20, 0x00, 0x08), (0xFF, 0xC8, 0x9C)]),
}

TOL = 30  # per-channel; a face shaded by the lightmap still lands inside this


def near(rgb, cols):
    return any(all(abs(rgb[i] - c[i]) <= TOL for i in range(3)) for c in cols)


def main(path, kind, ascii_dump=False):
    fam, cols = PALETTES[kind]
    img = Image.open(path).convert("RGB")
    w, h = img.size
    px = img.load()
    hit = [[near(px[x, y], cols) for x in range(w)] for y in range(h)]

    # A palette match scattered over sky, stone and HUD would bound the whole frame, so only the
    # largest 4-connected cluster is measured: that is the creature, whatever else shares a colour.
    seen = [[False] * w for _ in range(h)]
    best = []
    for y0s in range(h):
        for x0s in range(w):
            if not hit[y0s][x0s] or seen[y0s][x0s]:
                continue
            stack = [(x0s, y0s)]
            seen[y0s][x0s] = True
            cluster = []
            while stack:
                x, y = stack.pop()
                cluster.append((x, y))
                for nx in (x - 1, x, x + 1):
                    for ny in (y - 1, y, y + 1):
                        if 0 <= nx < w and 0 <= ny < h and hit[ny][nx] and not seen[ny][nx]:
                            seen[ny][nx] = True
                            stack.append((nx, ny))
            if len(cluster) > len(best):
                best = cluster
    pts = best
    if len(pts) < 120:
        print("%s: no %s creature (largest cluster %d px)" % (path, fam, len(pts)))
        return
    xs = [p[0] for p in pts]
    ys = [p[1] for p in pts]
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    bw, bh = x1 - x0 + 1, y1 - y0 + 1
    print("%s" % path)
    print("  %-9s px=%-6d x %3d..%3d y %3d..%3d  w=%3d h=%3d  ratio=%.2f  fill=%.0f%%"
          % (fam, len(pts), x0, x1, y0, y1, bw, bh, bw / bh, 100 * len(pts) / (bw * bh)))

    # Width profile in twelve bands, the same reading profile.py gives for the original prefab.
    bands = 12
    prof = []
    for b in range(bands):
        ya = y0 + (bh * b) // bands
        yb = max(ya + 1, y0 + (bh * (b + 1)) // bands)
        xs_b = [x for (x, y) in pts if ya <= y < yb]
        prof.append(0 if not xs_b else round(100 * (max(xs_b) - min(xs_b) + 1) / bw))
    print("  profile  " + " ".join(str(v) for v in prof))

    if ascii_dump:
        cols_n = 48
        rows = max(1, int(cols_n * bh / bw * 0.5))
        chars = " .:-=+*#%@"
        print("  mask:")
        for r in range(rows):
            ya = y0 + (bh * r) // rows
            yb = max(ya + 1, y0 + (bh * (r + 1)) // rows)
            line = []
            for c in range(cols_n):
                xa = x0 + (bw * c) // cols_n
                xb = max(xa + 1, x0 + (bw * (c + 1)) // cols_n)
                cell = [1 for (x, y) in pts if xa <= x < xb and ya <= y < yb]
                k = min(9, len(cell) * 9 // max(1, (xb - xa) * (yb - ya)))
                line.append(chars[k])
            print("   |" + "".join(line))


if __name__ == "__main__":
    main(sys.argv[1], int(sys.argv[2]), "--ascii" in sys.argv)
