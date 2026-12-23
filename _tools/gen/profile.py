"""Width profile of a silhouette, as numbers, so an original sprite and a rig preview can be
compared band by band instead of by eye.

A single aspect ratio hides where a shape differs: the light pillar and the book are both "too wide",
but one is wide because of a ring at mid height and the other because of its pages. This prints the
silhouette's width at ten evenly spaced heights, normalised to the tallest width, on the same scale
for both images. Original sprites are read through their alpha channel; rig previews are read by
treating the background and the ground line as empty.
"""
import io
import sys

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

BG = {(0x1B, 0x1E, 0x24), (0x3A, 0x40, 0x4A)}
BANDS = 12


def solid(px, x, y, mode):
    if mode == "alpha":
        return px[x, y][3] > 40
    # RGB compare: the preview is opened as RGBA, so the background tuple must lose its alpha byte
    return px[x, y][:3] not in BG


def profile(path, mode="alpha", cols=24):
    img = Image.open(path).convert("RGBA")
    w, h = img.size
    px = img.load()
    rows = []
    for y in range(h):
        xs = [x for x in range(w) if solid(px, x, y, mode)]
        rows.append((min(xs), max(xs)) if xs else None)
    used = [i for i, r in enumerate(rows) if r]
    if not used:
        print("  empty image")
        return
    top, bot = used[0], used[-1]
    height = bot - top + 1
    widths = []
    for b in range(BANDS):
        y0 = top + height * b // BANDS
        y1 = top + height * (b + 1) // BANDS
        band = [rows[y] for y in range(y0, max(y0 + 1, y1)) if rows[y]]
        widths.append(max((r[1] - r[0] + 1) for r in band) if band else 0)
    widest = max(widths) or 1
    print("  solid box %dx%d  aspect %.2f" % (widest, height, widest / height))
    print("  width by height band (top -> bottom, % of widest):")
    for b, wd in enumerate(widths):
        bar = "#" * max(1, round(cols * wd / widest)) if wd else ""
        print("   y%-3d %3d%% |%-24s|" % (int(100 * b / BANDS), round(100.0 * wd / widest), bar))


for path in sys.argv[1:]:
    print("=" * 78)
    print(path)
    profile(path, "rig" if "_preview" in path or "rig_" in path else "alpha")
