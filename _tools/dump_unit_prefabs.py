"""Dumps the vanilla prefab hierarchy of the seven summon units and the sprites they draw with.

The unit config carries no model or texture field, so the only place the original art is named
is the prefab: Resources.Load("Prefabs/Units/<id>") -> GameObject tree -> SpriteRenderers and
MeshRenderers, each of which names the atlas it samples. Printing that tree tells us what the
source game actually drew for a family, which is the reference the rigs must match.
"""
import io
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

TARGETS = ["700101", "700201", "700301", "700401", "700501", "700601", "700701"]

env = UnityPy.load(GAME)

rm = None
for o in env.objects:
    if o.type.name == "ResourceManager":
        rm = o.read()
        break

paths = {}
for p, v in rm.m_Container:
    if p.lower().startswith("prefabs/units/"):
        paths.setdefault(p.rsplit("/", 1)[1], []).append(v.m_PathID)

by_path = {}
for o in env.objects:
    by_path.setdefault(o.path_id, o)


def name_of(obj):
    try:
        return obj.read().m_Name
    except Exception:
        return "?"


for t in TARGETS:
    pids = paths.get(t)
    print("=" * 70)
    if not pids:
        print(t, "-> no prefab")
        continue
    root = by_path.get(pids[0])
    go = root.read() if root is not None else None
    print(t, "->", getattr(go, "m_Name", "?"), "pid", pids[0])
    # the prefab root's transform lets us walk children
    tf = getattr(go, "m_Transform", None)
    seen = []
    for o in env.objects:
        if o.type.name not in ("SpriteRenderer", "MeshRenderer", "SkinnedMeshRenderer"):
            continue
        try:
            d = o.read()
        except Exception:
            continue
        gob = getattr(d, "m_GameObject", None)
        if gob is None:
            continue
        try:
            g = gob.read()
            gname = g.m_Name
            gtf = g.m_Transform
            depth = 0
            cur = gtf
            chain = []
            while cur is not None:
                chain.append(name_of(cur.read().m_GameObject) if getattr(cur.read(), "m_GameObject", None) else "?")
                cur = getattr(cur.read(), "m_Father", None)
                depth += 1
                if depth > 12:
                    break
            chain.reverse()
        except Exception:
            continue
        if not chain or chain[0] != t:
            continue
        sprite = "-"
        s = getattr(d, "m_Sprite", None)
        if s is not None:
            try:
                sprite = s.read().m_Name
            except Exception:
                sprite = "?"
        else:
            mat = getattr(d, "m_Materials", None)
            if mat:
                try:
                    m = mat[0].read()
                    sprite = "mat:" + str(m.m_Name)
                except Exception:
                    sprite = "mat:?"
        seen.append("%s | %s" % ("/".join(chain), sprite))
    for s in seen:
        print("   ", s)
    if not seen:
        print("    (no renderers found)")
