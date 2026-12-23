"""Measure the seven rigs in a dev screenshot without seeing the picture.

The gallery is placed head-on by the summon command, so in the third-person shots the rigs are
separated blobs standing on one plane. Segmentation is "differs from the background model", where
the background is sampled from the frame's own empty top band and its ground band: sky and grass
are flat enough that anything textured is a rig.
"""
import sys
from collections import Counter

from PIL import Image, ImageChops, ImageFilter

PALETTES = {
    1: ("pop", [(0x2A, 0x4C, 0x9C), (0x40, 0x70, 0xD0), (0x9C, 0xC4, 0xF4)]),
    2: ("skull", [(0x2E, 0x3A, 0x46), (0x6E, 0x84, 0x94), (0xC2, 0xD2, 0xDE)]),
    3: ("hand", [(0x2A, 0x24, 0x38), (0x5C, 0x5A, 0x78), (0xA8, 0xA4, 0xC0)]),
    4: ("light", [(0x3A, 0x5A, 0x80), (0x78, 0xA8, 0xD8), (0xD8, 0xEC, 0xF8)]),
    5: ("grimoire", [(0x6A, 0x62, 0x52), (0xF0, 0xF0, 0xD8), (0xFF, 0xFD, 0xF0)]),
    6: ("genie", [(0x3A, 0x0A, 0x1E), (0xA8, 0x30, 0x48), (0xE0, 0x78, 0x60)]),
    7: ("hive", [(0x5A, 0x0A, 0x10), (0xC0, 0x30, 0x30), (0xD8, 0x60, 0x30)]),
}


def nearest(rgb):
    """(kind, family, distance) for the closest palette colour, or (None, None, d)."""
    best = (None, None, 10 ** 9)
    for kind, (fam, cols) in PALETTES.items():
        for c in cols:
            d = sum((rgb[i] - c[i]) ** 2 for i in range(3))
            if d < best[2]:
                best = (kind, fam, d)
    return best


def blob_stats(im, tol=42):
    w, h = im.size
    px = im.load()
    cols = [[None] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            kind, fam, d = nearest(px[x, y])
            if d <= 3 * tol * tol:
                cols[y][x] = (kind, fam)
    seen = [[False] * w for _ in range(h)]
    blobs = []
    for y0 in range(h):
        for x0 in range(w):
            if cols[y0][x0] is None or seen[y0][x0]:
                continue
            stack = [(x0, y0)]
            seen[y0][x0] = True
            pts = []
            while stack:
                x, y = stack.pop()
                pts.append((x, y))
                for nx in (x - 1, x, x + 1):
                    for ny in (y - 1, y, y + 1):
                        if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and cols[ny][nx] is not None:
                            seen[ny][nx] = True
                            stack.append((nx, ny))
            if len(pts) >= 150:
                xs = [p[0] for p in pts]
                ys = [p[1] for p in pts]
                votes = Counter(cols[p[1]][p[0]][0] for p in pts)
                blobs.append({
                    "n": len(pts), "x0": min(xs), "x1": max(xs), "y0": min(ys), "y1": max(ys),
                    "kind": votes.most_common(1)[0][0],
                    "fam": PALETTES[votes.most_common(1)[0][0]][0],
                    "votes": dict(votes.most_common()),
                })
    return blobs


def ascii_rig(im, box, cols=40):
    crop = im.crop(box).convert("L")
    rows = max(1, int(cols * crop.size[1] / max(1, crop.size[0]) * 0.5))
    crop = crop.resize((cols, rows))
    px = crop.load()
    chars = " .:-=+*#%@"
    return ["".join(chars[min(9, px[x, y] * 10 // 256)] for x in range(cols)) for y in range(rows)]


def main(path, ascii_for=None):
    im = Image.open(path).convert("RGB")
    print("==", path, im.size)
    blobs = blob_stats(im)
    blobs.sort(key=lambda b: (b["y0"], b["x0"]))
    print("blobs over 150 px:", len(blobs))
    for b in blobs:
        w = b["x1"] - b["x0"] + 1
        h = b["y1"] - b["y0"] + 1
        print("  kind %d %-8s px=%-6d x %3d..%3d y %3d..%3d w=%3d h=%3d ratio=%.2f"
              % (b["kind"], b["fam"], b["n"], b["x0"], b["x1"], b["y0"], b["y1"], w, h, w / h))
    if ascii_for is not None:
        for b in blobs:
            if b["kind"] == ascii_for:
                print("  --- ascii for kind", ascii_for)
                for line in ascii_rig(im, (b["x0"], b["y0"], b["x1"] + 1, b["y1"] + 1)):
                    print("   |" + line)


if __name__ == "__main__":
    main(sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else None)
