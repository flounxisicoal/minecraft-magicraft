"""Report each summoned rig: size, aspect, family and grounding, using a baseline subtraction.

The dev run takes one set of screenshots of the empty view and one of the same view with the
seven summons, from an identical camera. The difference is the rigs alone, which is the only way
to judge shape and colour on flat grey terrain that matches several rig palettes.
"""
import sys
from collections import Counter

from PIL import Image, ImageChops

# The colours GenTextures.SUMMON_PALETTES actually paints each family with, so a blob can be named
# from its pixels instead of from its position in the gallery.
PALETTES = {
    1: ("pop", [(0x20, 0x5C, 0x9C), (0x30, 0x78, 0xC0), (0x30, 0x90, 0xD8), (0x10, 0x20, 0x40), (0xC0, 0xD8, 0xD8)]),
    2: ("skull", [(0x58, 0x48, 0x48), (0xD8, 0xD8, 0xD8), (0xF0, 0xE8, 0xE0), (0x18, 0x10, 0x10), (0xB8, 0xE8, 0xF0)]),
    3: ("hand", [(0x70, 0x60, 0x70), (0xD8, 0xC8, 0xC8), (0xF0, 0xE8, 0xE8), (0x28, 0x10, 0x18), (0xFF, 0x8C, 0xA8)]),
    4: ("light", [(0x50, 0x78, 0xA8), (0x9C, 0xC8, 0xE8), (0xE8, 0xF4, 0xFF), (0x20, 0x38, 0x48), (0xFF, 0xFF, 0xFF)]),
    5: ("grimoire", [(0x48, 0x18, 0x28), (0x78, 0x30, 0x48), (0xC0, 0x60, 0x48), (0x30, 0x10, 0x08), (0xF0, 0xD8, 0xA0)]),
    6: ("genie", [(0x38, 0x10, 0x2C), (0xFF, 0xB0, 0x70), (0x14, 0x00, 0x08)]),
    7: ("hive", [(0x58, 0x18, 0x2C), (0xA8, 0x48, 0x60), (0xC0, 0x60, 0x78), (0x20, 0x00, 0x08), (0xFF, 0xC8, 0x9C)]),
}


def family(rgb, tol=34):
    best, bestd = None, 10 ** 9
    for kind, (fam, cols) in PALETTES.items():
        for c in cols:
            d = sum((rgb[i] - c[i]) ** 2 for i in range(3))
            if d < bestd:
                best, bestd = kind, d
    return best if bestd <= 3 * tol * tol else None


def main(base_path, summon_path, ascii_kinds=()):
    base = Image.open(base_path).convert("RGB")
    summ = Image.open(summon_path).convert("RGB")
    diff = ImageChops.difference(base, summ).convert("L")
    w, h = diff.size
    dpx = diff.load()
    spx = summ.load()
    mask = [[dpx[x, y] > 45 for x in range(w)] for y in range(h)]

    seen = [[False] * w for _ in range(h)]
    blobs = []
    for y0 in range(h):
        for x0 in range(w):
            if not mask[y0][x0] or seen[y0][x0]:
                continue
            stack = [(x0, y0)]
            seen[y0][x0] = True
            pts = []
            while stack:
                x, y = stack.pop()
                pts.append((x, y))
                for nx in (x - 1, x, x + 1):
                    for ny in (y - 1, y, y + 1):
                        if 0 <= nx < w and 0 <= ny < h and mask[ny][nx] and not seen[ny][nx]:
                            seen[ny][nx] = True
                            stack.append((nx, ny))
            if len(pts) >= 200:
                xs = [p[0] for p in pts]
                ys = [p[1] for p in pts]
                blobs.append({"n": len(pts), "x0": min(xs), "x1": max(xs), "y0": min(ys), "y1": max(ys),
                              "pts": pts})

    blobs.sort(key=lambda b: (b["y0"] // 40, b["x0"]))
    print("==", summon_path)
    print("rigs found:", len(blobs))
    chars = " .:-=+*#%@"
    for i, b in enumerate(blobs):
        votes = Counter()
        for (x, y) in b["pts"]:
            k = family(spx[x, y])
            if k:
                votes[k] += 1
        bw = b["x1"] - b["x0"] + 1
        bh = b["y1"] - b["y0"] + 1
        fam = PALETTES[votes.most_common(1)[0][0]][0] if votes else "scenery?"
        kind = votes.most_common(1)[0][0] if votes else 0
        print("  #%d kind=%d %-9s px=%-5d x %3d..%3d y %3d..%3d  w=%3d h=%3d  ratio=%.2f  pure=%d%%"
              % (i, kind, fam, b["n"], b["x0"], b["x1"], b["y0"], b["y1"], bw, bh, bw / bh,
                 100 * sum(votes.values()) // len(b["pts"])))
        if votes and len(votes) > 1:
            print("       also:", {PALETTES[k][0]: v for k, v in votes.most_common()[1:3]})
        if kind in ascii_kinds:
            crop = diff.crop((b["x0"], b["y0"], b["x1"] + 1, b["y1"] + 1))
            cols = 32
            rows = max(1, int(cols * crop.size[1] / max(1, crop.size[0]) * 0.5))
            crop = crop.resize((cols, rows))
            cp = crop.load()
            print("     ascii (diff mask):")
            for y in range(rows):
                print("      |" + "".join(chars[min(9, cp[x, y] * 10 // 256)] for x in range(cols)))


if __name__ == "__main__":
    kinds = tuple(int(a) for a in sys.argv[3:]) if len(sys.argv) > 3 else ()
    main(sys.argv[1], sys.argv[2], kinds)
