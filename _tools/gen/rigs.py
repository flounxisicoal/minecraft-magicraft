"""Locate summoned rigs in a client screenshot and describe each one numerically.

The agent driving this project cannot view images, so every judgement has to come from
numbers: how many rigs are on screen, how wide/tall each reads, which palette family it
matches. Sky and grass dominate the full frame, so the mask starts from "coloured enough to
be an entity" and separates components inside the middle band where the rigs stand.
"""
import sys
from collections import Counter

from PIL import Image

FAMILIES = {
    "pop": [(0x2A, 0x4C, 0x9C), (0x40, 0x70, 0xD0), (0x9C, 0xC4, 0xF4)],
    "skull": [(0x2E, 0x3A, 0x46), (0x6E, 0x84, 0x94), (0xC2, 0xD2, 0xDE)],
    "hand": [(0x2A, 0x24, 0x38), (0x5C, 0x5A, 0x78), (0xA8, 0xA4, 0xC0)],
    "light": [(0x3A, 0x5A, 0x80), (0x78, 0xA8, 0xD8), (0xD8, 0xEC, 0xF8)],
    "grimoire": [(0x6A, 0x62, 0x52), (0xF0, 0xF0, 0xD8), (0xFF, 0xFD, 0xF0)],
    "genie": [(0x3A, 0x0A, 0x1E), (0xA8, 0x30, 0x48), (0xE0, 0x78, 0x60)],
    "hive": [(0x5A, 0x0A, 0x10), (0xC0, 0x30, 0x30), (0xD8, 0x60, 0x30)],
}


def family(rgb):
    best, bestd = None, 10 ** 9
    for name, cols in FAMILIES.items():
        for c in cols:
            d = sum((rgb[i] - c[i]) ** 2 for i in range(3))
            if d < bestd:
                best, bestd = name, d
    return best if bestd <= 3 * 34 * 34 else None


def label(im):
    """Family label per pixel, or None when the pixel is scenery."""
    w, h = im.size
    px = im.load()
    grid = [[None] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            grid[y][x] = family(px[x, y])
    return grid


def components(grid, min_px=60):
    h, w = len(grid), len(grid[0])
    seen = [[False] * w for _ in range(h)]
    out = []
    for y0 in range(h):
        for x0 in range(w):
            if grid[y0][x0] is None or seen[y0][x0]:
                continue
            stack = [(x0, y0)]
            seen[y0][x0] = True
            pts = []
            while stack:
                x, y = stack.pop()
                pts.append((x, y))
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and grid[ny][nx] is not None:
                            seen[ny][nx] = True
                            stack.append((nx, ny))
            if len(pts) >= min_px:
                xs = [p[0] for p in pts]
                ys = [p[1] for p in pts]
                out.append({"n": len(pts), "x0": min(xs), "x1": max(xs), "y0": min(ys), "y1": max(ys)})
    return out


def ascii_view(im, box, cols=46):
    crop = im.crop(box).convert("L")
    rows = max(1, int(cols * crop.size[1] / crop.size[0] * 0.5))
    crop = crop.resize((cols, rows))
    px = crop.load()
    chars = " .:-=+*#%@"
    lines = ["".join(chars[min(9, px[x, y] * 10 // 256)] for x in range(cols)) for y in range(rows)]
    return lines


def main(path):
    im = Image.open(path).convert("RGB")
    grid = label(im)
    comps = sorted(components(grid), key=lambda c: c["x0"])
    print("image", im.size, "components", len(comps))
    for i, c in enumerate(comps):
        w = c["x1"] - c["x0"] + 1
        h = c["y1"] - c["y0"] + 1
        fams = Counter()
        px = im.load()
        for y in range(c["y0"], c["y1"] + 1):
            for x in range(c["x0"], c["x1"] + 1):
                f = grid[y][x]
                if f:
                    fams[f] += 1
        print(
            "  #%d %-8s px=%-6d x %3d..%3d y %3d..%3d  w=%3d h=%3d  ratio=%.2f"
            % (i, fams.most_common(1)[0][0], c["n"], c["x0"], c["x1"], c["y0"], c["y1"], w, h, w / h)
        )
        print("      families:", dict(fams.most_common()))


if __name__ == "__main__":
    main(sys.argv[1])
