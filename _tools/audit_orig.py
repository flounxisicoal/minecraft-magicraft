"""Quality report on the exported original icons: opaque ratio, bbox, mean colour."""
import io
import os
import sys

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

SRC = r"D:\minecraft-magicraft-1.21.2\_origicon"

rows = []
for f in sorted(os.listdir(SRC)):
    im = Image.open(os.path.join(SRC, f)).convert("RGBA")
    w, h = im.size
    alpha = im.split()[3]
    hist = alpha.histogram()
    solid = sum(hist[17:])
    op = solid / float(w * h)
    bbox = im.getbbox()
    px = list(im.getdata())
    tot = [0, 0, 0]
    n = 0
    for r, g, b, a in px:
        if a > 16:
            tot[0] += r
            tot[1] += g
            tot[2] += b
            n += 1
    mean = tuple(v // n for v in tot) if n else (0, 0, 0)
    rows.append((f, im.size, op, bbox, mean))

suspicious = [r for r in rows if r[2] > 0.985 or r[2] < 0.05]
print("total", len(rows), "suspicious", len(suspicious))
for r in suspicious:
    print("  %-22s %-12s opaque=%.3f bbox=%s mean=%s" % (r[0], r[1], r[2], r[3], r[4]))

ops = [r[2] for r in rows]
print("opaque ratio: min %.3f median %.3f max %.3f" % (min(ops), sorted(ops)[len(ops) // 2], max(ops)))
