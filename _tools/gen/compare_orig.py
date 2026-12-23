"""Compares each rig's silhouette against the source sprite it has to read as.

The source art is 2D, so the only comparison that means anything is proportion: how wide the shape
is for its height, and where its mass sits. This prints, per family, the rig's own box and aspect
next to the number measured off the original sprite, so the two can be read in one place instead of
flipping between two tools.
"""
import io
import sys

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

BG = (0x1B, 0x1E, 0x24)
# the preview draws a full-width ground line; counting it would report every rig as 260 wide
GROUND = (0x3A, 0x40, 0x4A)

# measured from the source sprites by _tools/orig_silhouette.py
ORIG = {
    1: ("啵啵", 73, 74, "pop_Teammates1_1_20348.png"),
    2: ("克总之颅", 214, 204, "skull_Teammate2_Head_24239.png"),
    3: ("克总之手", 0, 0, "hand: no sprite renderer (pure mesh)"),
    4: ("光之柱", 64, 212, "light_Teammate4_1_24506.png"),
    5: ("自行魔导书", 155, 169, "grimoire_Idle1_20008.png"),
    6: ("巨灵", 155, 169, "genie_Idle1_20008.png"),
    7: ("自爆虫巢", 227, 246, "hive_Teammates7_25028.png"),
}


def box(path):
    im = Image.open(path).convert("RGB")
    w, h = im.size
    px = im.load()
    minx, miny, maxx, maxy = w, h, -1, -1
    for y in range(h):
        for x in range(w):
            if px[x, y] != BG and px[x, y] != GROUND:
                if x < minx:
                    minx = x
                if y < miny:
                    miny = y
                if x > maxx:
                    maxx = x
                if y > maxy:
                    maxy = y
    if maxx < 0:
        return None
    return minx, miny, maxx - minx + 1, maxy - miny + 1


print("%-3s %-10s %-16s %-16s %s" % ("kind", "family", "rig w x h (ratio)", "source ratio", "verdict"))
for kind in range(1, 8):
    path = "_tools/preview/rig_%d.png" % kind
    b = box(path)
    name, ow, oh, src = ORIG[kind]
    if b is None:
        print(kind, name, "empty preview")
        continue
    ratio = b[2] / float(b[3])
    if oh:
        sr = ow / float(oh)
        # a rig is drawn per-face, so its box grows with depth; allow a quarter of slack
        ok = abs(ratio - sr) / sr < 0.30
        print("%-3d %-10s %4d x %-4d %.2f   %4d x %-4d %.2f   %s"
              % (kind, name, b[2], b[3], ratio, ow, oh, sr,
                 "ok" if ok else "OFF by %+.0f%%" % (100.0 * (ratio - sr) / sr)))
    else:
        print("%-3d %-10s %4d x %-4d %.2f   %s" % (kind, name, b[2], b[3], ratio, src))
