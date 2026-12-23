"""Walks a vanilla summon prefab's transform tree and prints each renderer with its sprite.

Runs top-down from the prefab root instead of hunting for renderers: the root GameObject's
Transform gives the children array, and every renderer found along the way is reported with the
sprite or material it samples. That is the ground truth for what shape the source game drew,
the numbers the rigs in SummonParts must match.
"""
import io
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

TARGETS = ["700101", "700201", "700301", "700401", "700501", "700601", "700701"]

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
        paths.setdefault(p.rsplit("/", 1)[1], []).append(v.m_PathID)


def read(pid):
    o = by_path.get(pid)
    if o is None:
        return None
    try:
        return o.read()
    except Exception:
        return None


def walk(go_pid, depth, out):
    go = read(go_pid)
    if go is None or depth > 10:
        return
    gname = go.m_Name
    tf = read(go.m_Transform.m_PathID) if go.m_Transform else None
    if tf is not None:
        for comp in tf.m_Children:
            ctf = read(comp.m_PathID)
            if ctf is not None and ctf.m_GameObject is not None:
                walk(ctf.m_GameObject.m_PathID, depth + 1, out + [gname])
    for comp in go.m_Components:
        obj = read(comp.m_PathID)
        if obj is None:
            continue
        tname = type(obj).__name__
        if tname in ("SpriteRenderer", "MeshRenderer", "SkinnedMeshRenderer"):
            sprite = "-"
            sp = getattr(obj, "m_Sprite", None)
            if sp is not None:
                d = read(sp.m_PathID)
                sprite = "sprite:" + str(getattr(d, "m_Name", "?"))
            mats = getattr(obj, "m_Materials", None)
            if mats:
                d = read(mats[0].m_PathID)
                sprite += " mat:" + str(getattr(d, "m_Name", "?")) if d is not None else ""
            out.append("%s/%s [%s] %s" % ("/".join(out), gname, tname, sprite))
            out.pop()
    for comp in go.m_Components:
        obj = read(comp.m_PathID)
        if obj is None:
            continue
        if type(obj).__name__ in ("Animation", "Animator", "SpriteAnimator"):
            print("      anim comp:", type(obj).__name__)


for t in TARGETS:
    print("=" * 72)
    pids = paths.get(t)
    if not pids:
        print(t, "-> no prefab in container")
        continue
    rows = []
    walk(pids[0], 0, rows)
    print(t, "->", len(rows), "renderers,", len(rows), "parts")
    for r in rows:
        print("   ", r)
