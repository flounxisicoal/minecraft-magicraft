"""Dumps the vanilla summon prefabs as a part table and exports the sprites they draw.

Family prefabs are the "111" variants (7001111, 7002111, ... 7006111, 700701). Each one is a
transform tree of SpriteRenderers, so printing name + localPosition + localScale + sprite makes
the original silhouette readable as numbers, and exporting each sprite gives the palette.

Output: _origunit/<family>_<sprite>.png plus a printed table.
"""
import io
import json
import os
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
OUT = r"D:\minecraft-magicraft-1.21.2\_origunit"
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


os.makedirs(OUT, exist_ok=True)
written = set()


def export_sprite(sprite, family):
    """Writes one sprite's pixels, in original resolution, under the family prefix."""
    name = getattr(sprite, "m_Name", "?")
    key = "%s_%s" % (family, name)
    if key in written:
        return key
    try:
        img = sprite.image.convert("RGBA")
    except Exception as e:
        print("      (cannot decode sprite %s: %s)" % (name, e))
        return None
    img.save(os.path.join(OUT, key + ".png"))
    written.add(key)
    return key


def walk(go, family, depth, chain):
    gname = go.m_Name
    tf = rd(go.m_Transform.m_PathID) if go.m_Transform else None
    pos = scale = ""
    if tf is not None:
        lp = tf.m_LocalPosition
        ls = tf.m_LocalScale
        pos = "(%.3f, %.3f, %.3f)" % (lp.x, lp.y, lp.z)
        scale = "x%.2f" % ls.x
    rows = []
    for comp in go.m_Components:
        d = rd(comp.m_PathID)
        t = type(d).__name__ if d else "?"
        if t == "SpriteRenderer":
            sp = rd(d.m_Sprite.m_PathID) if getattr(d, "m_Sprite", None) else None
            if sp is None:
                rows.append(("SpriteRenderer", gname, pos, scale, "(none)"))
                continue
            rect = getattr(sp.m_RD, "textureRect", None) if getattr(sp, "m_RD", None) else None
            size = ""
            if rect is not None:
                size = "%dx%d" % (int(rect.width), int(rect.height))
            rows.append(("SpriteRenderer", gname, pos, scale, sp.m_Name + " " + size))
            export_sprite(sp, family)
    for r in rows:
        print("      %s%-26s %-22s %-8s %s" % ("  " * depth, r[1], r[2], r[3], r[4]))
    if tf is not None:
        for ch in tf.m_Children:
            ctf = rd(ch.m_PathID)
            if ctf is not None and ctf.m_GameObject is not None:
                walk(rd(ctf.m_GameObject.m_PathID), family, depth + 1, chain + [gname])


for family, pid_name in FAMILIES.items():
    pid = paths.get(pid_name)
    print("=" * 78)
    if pid is None:
        print(family, pid_name, "-> not in container")
        continue
    root = rd(pid)
    print("%-9s %s" % (family, pid_name))
    walk(root, family, 0, [])

print()
print("exported sprites:", len(written))
for w in sorted(written):
    print("  ", w)
