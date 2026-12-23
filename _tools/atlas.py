"""Groups the icon sprites by the atlas/texture they come from, to find the real icon sheet."""
import collections
import io
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

RES = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

env = UnityPy.load(RES)
atlas = collections.Counter()
rows = []
for o in env.objects:
    if o.type.name != "Sprite":
        continue
    try:
        d = o.read()
    except Exception:
        continue
    n = getattr(d, "m_Name", "")
    if not n.isdigit():
        continue
    rd = getattr(d, "m_RD", None)
    tr = getattr(rd, "textureRect", None) if rd else None
    tex = getattr(rd, "texture", None) if rd else None
    tn = None
    if tex is not None:
        try:
            tn = tex.read().m_Name
        except Exception:
            tn = "unreadable"
    sa = getattr(d, "m_SpriteAtlas", None)
    san = None
    if sa is not None:
        try:
            san = sa.read().m_Name
        except Exception:
            san = "unreadable"
    key = tn or ("ATLAS:" + str(san))
    atlas[key] += 1
    rows.append((n, key, (int(tr.x), int(tr.y), int(tr.width), int(tr.height)) if tr else None,
                 getattr(d, "m_PixelsToUnits", None), o.path_id))

print("numeric-named sprites:", len(rows))
for k, c in atlas.most_common(12):
    print("  %-40s %d" % (k, c))
print()
for r in rows[:6]:
    print(r)
