"""Per-key candidate report: every sprite variant with alpha coverage and colour spread."""
import io
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

RES = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

keys = set(sys.argv[1:]) or {"1"}
env = UnityPy.load(RES)


def stats(img):
    img = img.convert("RGBA")
    w, h = img.size
    px = list(img.getdata())
    solid = [p for p in px if p[3] > 16]
    frac = len(solid) / float(w * h)
    if solid:
        mr = sum(p[0] for p in solid) // len(solid)
        mg = sum(p[1] for p in solid) // len(solid)
        mb = sum(p[2] for p in solid) // len(solid)
    else:
        mr = mg = mb = 0
    return (w, h), round(frac, 3), (mr, mg, mb)


for o in env.objects:
    if o.type.name != "Sprite":
        continue
    try:
        d = o.read()
    except Exception:
        continue
    n = getattr(d, "m_Name", "")
    if n not in keys:
        continue
    rd = getattr(d, "m_RD", None)
    tr = getattr(rd, "textureRect", None) if rd else None
    try:
        img = d.image
        s = stats(img)
    except Exception as e:
        s = ("ERR", str(e), None)
    print("%-8s pid=%-7s px=%-6s rect=%-24s size=%-12s cov=%-6s rgb=%s" % (
        n, o.path_id, getattr(d, "m_PixelsToUnits", "?"),
        ((int(tr.x), int(tr.y), int(tr.width), int(tr.height)) if tr else None),
        s[0], s[1], s[2]))
