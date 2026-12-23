"""Prints the colour and scale each summon part is drawn with.

The prefabs' sprites are white masks (the genie's sphere measures exactly #F0F0F0 everywhere), so
the palette the player sees is the SpriteRenderer's own m_Color, multiplied over that mask. Reading
the colour, the local scale and the sprite rectangle together is what actually pins a family's look:
"a 74x216 white column tinted #FFE8B0" is a fact a rig palette can be built from, where the mask
alone is not.
"""
import io
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

FAMILIES = {
    "pop": "7001111",
    "skull": "7002111",
    "hand": "7003111",
    "light": "7004111",
    "grimoire": "7005111",
    "genie": "7006111",
    "hive": "700701",
}

env = UnityPy.load(GAME)
by_path = {o.path_id: o for o in env.objects}
rm = None
for o in env.objects:
    if o.type.name == "ResourceManager":
        rm = o.read()
        break
paths = {}
for p, v in rm.m_Container:
    if p.lower().startswith("prefabs/units/"):
        paths.setdefault(p.rsplit("/", 1)[1], v.m_PathID)


def rd(pid):
    o = by_path.get(pid)
    if o is None:
        return None
    try:
        return o.read()
    except Exception:
        return None


def walk(go, family, depth, chain):
    tf = rd(go.m_Transform.m_PathID) if go.m_Transform else None
    pos = szc = ""
    if tf is not None:
        lp, ls = tf.m_LocalPosition, tf.m_LocalScale
        pos = "(%.2f,%.2f,%.2f)" % (lp.x, lp.y, lp.z)
        szc = "s(%.2f,%.2f,%.2f)" % (ls.x, ls.y, ls.z)
    for comp in go.m_Components:
        d = rd(comp.m_PathID)
        if d is None:
            continue
        t = type(d).__name__
        if t not in ("SpriteRenderer", "MeshRenderer", "SkinnedMeshRenderer"):
            continue
        sp = getattr(d, "m_Sprite", None)
        sdat = rd(sp.m_PathID) if sp is not None else None
        name = getattr(sdat, "m_Name", "-") if sdat is not None else "-"
        col = getattr(d, "m_Color", None)
        c = "-"
        if col is not None:
            c = "#%02X%02X%02X a%.2f" % (
                min(255, max(0, int(round(col.r * 255)))),
                min(255, max(0, int(round(col.g * 255)))),
                min(255, max(0, int(round(col.b * 255)))),
                col.a)
        flip = ""
        if getattr(d, "m_FlipX", False):
            flip += " flipX"
        if getattr(d, "m_FlipY", False):
            flip += " flipY"
        order = getattr(d, "m_SortingOrder", None)
        print("   %-46s %-9s %-12s %-26s %s%s%s"
              % ("/".join(chain + [go.m_Name]), t.replace("Renderer", ""), pos, szc, c, flip,
                 "" if order is None else " order=%d" % order))
    if tf is not None:
        for ch in tf.m_Children:
            ctf = rd(ch.m_PathID)
            if ctf is not None and ctf.m_GameObject is not None:
                walk(rd(ctf.m_GameObject.m_PathID), family, depth + 1, chain + [go.m_Name])


for family, prefab in FAMILIES.items():
    pid = paths.get(prefab)
    print("=" * 88)
    print(family, prefab)
    if pid is None:
        print("   no prefab")
        continue
    walk(rd(pid), family, 0, [])
