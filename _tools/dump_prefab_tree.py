"""Full node tree of a summon prefab: every Transform with its local position/scale and every
renderer's sprite, colour and sorting order.

The book-family clips carry only four generic bindings, i.e. transform curves, so those summons are
built from several sprite layers that swing open rather than from a flipbook. The layer list is
therefore the real part decomposition, and it is what a 3D rig has to reproduce.
"""
import io
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

FAMILIES = {
    "1 pop": "7001111",
    "2 skull": "7002111",
    "3 hand": "7003111",
    "4 light": "7004111",
    "5 grimoire": "7005111",
    "6 genie": "7006111",
    "7 hive": "700701",
}

env = UnityPy.load(GAME)
by = {o.path_id: o for o in env.objects}
rm = next(o.read() for o in env.objects if o.type.name == "ResourceManager")
paths = {}
for p, v in rm.m_Container:
    if p.lower().startswith("prefabs/units/"):
        paths.setdefault(p.rsplit("/", 1)[1], v.m_PathID)


def rd(pid):
    o = by.get(pid)
    if o is None:
        return None
    try:
        return o.read()
    except Exception:
        return None


def sprite_of(pid):
    s = rd(pid)
    if s is None:
        return "?"
    r = getattr(s, "m_RD", None)
    w = int(r.textureRect.width) if r else 0
    h = int(r.textureRect.height) if r else 0
    return "%s(%dx%d#%d)" % (s.m_Name, w, h, pid)


def upd(d, key, default=0.0):
    v = getattr(d, key, default)
    try:
        return float(v)
    except Exception:
        return default


def walk(go, depth, out):
    tf = rd(go.m_Transform.m_PathID) if go.m_Transform else None
    lp = getattr(tf, "m_LocalPosition", None) if tf else None
    ls = getattr(tf, "m_LocalScale", None) if tf else None
    lr = getattr(tf, "m_LocalRotation", None) if tf else None
    pos = "(%+.2f,%+.2f,%+.2f)" % (upd(lp, "x"), upd(lp, "y"), upd(lp, "z")) if lp else "(?)"
    scl = "%.2f" % upd(ls, "x", 1.0) if ls else "1.00"
    if ls and abs(upd(ls, "x", 1.0) - upd(ls, "y", 1.0)) > 0.001:
        scl = "(%.2f,%.2f)" % (upd(ls, "x", 1.0), upd(ls, "y", 1.0))
    rot = "z%+.0f" % upd(lr, "z") if lr else ""
    bits = []
    for c in go.m_Components:
        d = rd(c.m_PathID)
        if d is None:
            continue
        t = type(d).__name__
        if t == "SpriteRenderer":
            sp = getattr(d, "m_Sprite", None)
            had = "HIDDEN" if getattr(d, "m_Enabled", 1) == 0 else ""
            bits.append("SR %s col#%s order%d %s%s" % (
                sprite_of(sp.m_PathID) if sp else "none",
                "%02X%02X%02X" % (int(upd(d.m_Color, "r", 1) * 255),
                                  int(upd(d.m_Color, "g", 1) * 255),
                                  int(upd(d.m_Color, "b", 1) * 255)),
                getattr(d, "m_SortingOrder", 0), had,
                "flipX" if getattr(d, "m_FlipX", 0) else ""))
        elif t == "MeshRenderer":
            bits.append("MeshRenderer")
        elif t == "Animator":
            bits.append("Animator")
        elif t == "MeshFilter":
            m = rd(d.m_Mesh.m_PathID) if getattr(d, "m_Mesh", None) else None
            bits.append("Mesh %s" % (m.m_Name if m else "?"))
        elif t == "ParticleSystem":
            bits.append("Particles")
    out.append("%s%s %s pos%s scl%s %s | %s" % (
        "  " * depth, go.m_Name, "", pos, scl, rot, "; ".join(bits) if bits else "-"))
    if tf is not None:
        for ch in tf.m_Children:
            c = rd(ch.m_PathID)
            if c is not None and c.m_GameObject is not None:
                walk(rd(c.m_GameObject.m_PathID), depth + 1, out)


for family, prefab in FAMILIES.items():
    print("=" * 90)
    print(family, prefab)
    pid = paths.get(prefab)
    if pid is None:
        print("  missing prefab")
        continue
    lines = []
    walk(rd(pid), 1, lines)
    for line in lines:
        print("  " + line)
