"""Exports the exact sprite instance each summon prefab draws, keyed by path id.

Sprite names repeat in this game (two different "Idle1" textures, three "Teammates1_1"), so a
name-keyed export silently hands the grimoire the genie's art. Walking each prefab and exporting
the sprite object its renderer actually points at keeps the two apart.
"""
import io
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


def walk(go, family, found):
    tf = rd(go.m_Transform.m_PathID) if go.m_Transform else None
    for comp in go.m_Components:
        d = rd(comp.m_PathID)
        if d is not None and type(d).__name__ == "SpriteRenderer":
            sp = getattr(d, "m_Sprite", None)
            if sp is not None:
                found.append((go.m_Name, sp.m_PathID))
    if tf is not None:
        for ch in tf.m_Children:
            ctf = rd(ch.m_PathID)
            if ctf is not None and ctf.m_GameObject is not None:
                walk(rd(ctf.m_GameObject.m_PathID), family, found)


os.makedirs(OUT, exist_ok=True)
for family, prefab in FAMILIES.items():
    pid = paths.get(prefab)
    rows = []
    if pid is None:
        print(family, "-> no prefab")
        continue
    walk(rd(pid), family, rows)
    seen = set()
    print("%-9s %s" % (family, prefab))
    for gname, spid in rows:
        if spid in seen:
            continue
        seen.add(spid)
        sp = rd(spid)
        if sp is None:
            continue
        name = getattr(sp, "m_Name", "?")
        tex = rd(sp.m_RD.texture.m_PathID) if getattr(sp, "m_RD", None) and sp.m_RD.texture else None
        rect = sp.m_RD.textureRect if getattr(sp, "m_RD", None) else None
        out = "%s_%s_%s.png" % (family, name.replace(" ", ""), spid)
        try:
            img = sp.image.convert("RGBA")
            img.save(os.path.join(OUT, out))
            print("   %-22s pid=%-7s tex=%-7s rect=%.0f,%.0f %.0fx%.0f -> %s (%dx%d)"
                  % (name, spid, getattr(tex, "m_Name", "?"),
                     rect.x, rect.y, rect.width, rect.height, out, img.size[0], img.size[1]))
        except Exception as e:
            print("   %-22s pid=%-7s decode fail: %s" % (name, spid, e))
