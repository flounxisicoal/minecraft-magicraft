"""Measure the summoned rig in a client screenshot by subtracting the baseline of the same camera.

Palette matching does not survive in game: the lightmap shades each face, so the painted colour of a
texel can differ from the palette entry by far more than a sane tolerance. The baseline subtraction
does survive - the run photographs the empty view and the summoned view from the same camera - but
the result arrives as several blobs (body, glow, contact shadow), so blobs whose bounding boxes are
near each other are merged back into one creature before anything is measured.

Usage: python shot_diff.py <baseline.png> <summon.png> [--ascii]
"""
import sys

from PIL import Image, ImageChops

THRESH = 60      # the terrain differs by a few levels between runs; a creature differs by >100
MIN_PX = 150
MERGE_GAP_X = 24
MERGE_GAP_Y = 26


def blobs_of(mask, w, h):
    seen = [[False] * w for _ in range(h)]
    out = []
    for ys in range(h):
        for xs in range(w):
            if not mask[ys][xs] or seen[ys][xs]:
                continue
            stack = [(xs, ys)]
            seen[ys][xs] = True
            cluster = []
            while stack:
                x, y = stack.pop()
                cluster.append((x, y))
                for nx in (x - 1, x, x + 1):
                    for ny in (y - 1, y, y + 1):
                        if 0 <= nx < w and 0 <= ny < h and mask[ny][nx] and not seen[ny][nx]:
                            seen[ny][nx] = True
                            stack.append((nx, ny))
            if len(cluster) >= MIN_PX:
                xs_ = [p[0] for p in cluster]
                ys_ = [p[1] for p in cluster]
                out.append({"pts": cluster, "x0": min(xs_), "x1": max(xs_), "y0": min(ys_), "y1": max(ys_)})
    return out


def merge(groups):
    changed = True
    while changed:
        changed = False
        for i in range(len(groups)):
            for j in range(i + 1, len(groups)):
                a, b = groups[i], groups[j]
                if (a["x0"] - MERGE_GAP_X <= b["x1"] and b["x0"] - MERGE_GAP_X <= a["x1"]
                        and a["y0"] - MERGE_GAP_Y <= b["y1"] and b["y0"] - MERGE_GAP_Y <= a["y1"]):
                    groups[i] = {"pts": a["pts"] + b["pts"],
                                 "x0": min(a["x0"], b["x0"]), "x1": max(a["x1"], b["x1"]),
                                 "y0": min(a["y0"], b["y0"]), "y1": max(a["y1"], b["y1"])}
                    del groups[j]
                    changed = True
                    break
            if changed:
                break
    return groups


def main(base_path, summon_path, ascii_dump=False):
    base = Image.open(base_path).convert("RGB")
    summ = Image.open(summon_path).convert("RGB")
    diff = ImageChops.difference(base, summ).convert("L")
    w, h = diff.size
    dpx = diff.load()
    mask = [[dpx[x, y] > THRESH for x in range(w)] for y in range(h)]
    groups = blobs_of(mask, w, h)

    # The ground edge sits one or two pixels apart between runs, which differences into a wide flat
    # band the width of the frame. It is scenery, not the creature, so it is dropped by shape before
    # the merge below — otherwise a rig that touches the ground gets glued to the band and the whole
    # frame becomes its bounding box.
    def scenery(b):
        bw = b["x1"] - b["x0"] + 1
        bh = b["y1"] - b["y0"] + 1
        return bh <= 60 and bw > 150

    groups = merge([b for b in groups if not scenery(b)])
    if not groups:
        print("%s: nothing stands out from the baseline" % summon_path)
        return
    groups.sort(key=lambda g: -len(g["pts"]))
    for b in groups[:4]:
        print("  cand %4dx%-4d @%d,%d px=%d" % (b["x1"] - b["x0"] + 1, b["y1"] - b["y0"] + 1,
                                                b["x0"], b["y0"], len(b["pts"])))
    g = groups[0]
    pts = g["pts"]
    bw, bh = g["x1"] - g["x0"] + 1, g["y1"] - g["y0"] + 1
    print("%s" % summon_path)
    print("  px=%-6d x %3d..%3d y %3d..%3d  w=%3d h=%3d  ratio=%.2f  fill=%.0f%%"
          % (len(pts), g["x0"], g["x1"], g["y0"], g["y1"], bw, bh, bw / bh, 100 * len(pts) / (bw * bh)))
    if len(groups) > 1:
        print("  other blobs: " + ", ".join("%dx%d@%d,%d" % (o["x1"] - o["x0"] + 1, o["y1"] - o["y0"] + 1,
                                                            o["x0"], o["y0"]) for o in groups[1:4]))
    bands = 12
    prof = []
    for b in range(bands):
        ya = g["y0"] + (bh * b) // bands
        yb = max(ya + 1, g["y0"] + (bh * (b + 1)) // bands)
        xs_b = [x for (x, y) in pts if ya <= y < yb]
        prof.append(0 if not xs_b else round(100 * (max(xs_b) - min(xs_b) + 1) / bw))
    print("  profile  " + " ".join(str(v) for v in prof))

    if ascii_dump:
        cols_n = 48
        rows = max(1, int(cols_n * bh / bw * 0.5))
        chars = " .:-=+*#%@"
        print("  mask (top to bottom):")
        for r in range(rows):
            ya = g["y0"] + (bh * r) // rows
            yb = max(ya + 1, g["y0"] + (bh * (r + 1)) // rows)
            line = []
            for c in range(cols_n):
                xa = g["x0"] + (bw * c) // cols_n
                xb = max(xa + 1, g["x0"] + (bw * (c + 1)) // cols_n)
                cell = [1 for (x, y) in pts if xa <= x < xb and ya <= y < yb]
                line.append(chars[min(9, len(cell) * 9 // max(1, (xb - xa) * (yb - ya)))])
            print("   |" + "".join(line))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], "--ascii" in sys.argv)
