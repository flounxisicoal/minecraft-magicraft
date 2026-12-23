"""For each icon key lists every Sprite (with its atlas texture and rect) and every Texture2D.

Sprites packed into an atlas need cropping with the sprite's own rect.
"""
import hashlib
import io
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

RES = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

keys = set(sys.argv[1:]) or {"11", "1001"}
env = UnityPy.load(RES)


def tex_name(ptr):
    if ptr is None:
        return None
    try:
        t = ptr.read()
        return "%s%s" % (t.m_Name, t.image.size)
    except Exception:
        return "?"


for o in env.objects:
    if o.type.name not in ("Sprite", "Texture2D"):
        continue
    try:
        d = o.read()
    except Exception:
        continue
    n = getattr(d, "m_Name", "")
    if n not in keys:
        continue
    parts = [n, o.type.name, "pid=%s" % o.path_id]
    try:
        img = d.image
        parts.append("img=%s" % (img.size,))
        parts.append("sha=%s" % hashlib.sha1(img.tobytes()).hexdigest()[:8])
    except Exception as e:
        parts.append("ERR %s" % e)
    if o.type.name == "Sprite":
        rd = getattr(d, "m_RD", None)
        tr = getattr(rd, "textureRect", None) if rd else None
        tex = getattr(rd, "texture", None) if rd else None
        parts.append("rect=%s" % (
            ((int(tr.x), int(tr.y), int(tr.width), int(tr.height)) if tr else None),))
        parts.append("tex=%s" % tex_name(tex))
        parts.append("px=%s" % getattr(d, "m_PixelsToUnits", "?"))
    print(" | ".join(parts))
