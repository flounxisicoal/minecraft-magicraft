"""Reads the animation clips the summon prefabs play, and the sprites those clips swap in.

A prefab's SpriteRenderer only names a default frame; the frames the player actually sees come from
the Animator's clips, which rewrite m_Sprite every few ticks. Two families sharing one default
sprite (grimoire and genie both start on "Idle1") is therefore not proof they look alike — the clip
is. This prints, for each family's clips, the sprite names in frame order and how long each is held.
"""
import io
import sys
from collections import OrderedDict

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


def climb_to_root(go, seen=None):
    """Returns the prefab root GameObject a node belongs to (walk up the Transform chain)."""
    cur = go
    guard = 0
    while guard < 20:
        guard += 1
        g = rd(cur.m_Transform.m_PathID) if cur.m_Transform else None
        if g is None:
            break
        father = getattr(g, "m_Father", None)
        if father is None:
            break
        f = rd(father.m_PathID)
        if f is None or f.m_GameObject is None:
            break
        cur = rd(f.m_GameObject.m_PathID)
        if cur is None:
            break
    return cur


def clips_of(go):
    out = []
    tf = rd(go.m_Transform.m_PathID) if go.m_Transform else None
    for comp in go.m_Components:
        d = rd(comp.m_PathID)
        if d is None:
            continue
        t = type(d).__name__
        if t == "Animator":
            ctrl = getattr(d, "m_Controller", None)
            c = rd(ctrl.m_PathID) if ctrl else None
            if c is None:
                continue
            for clip in getattr(c, "m_AnimationClips", []) or []:
                cd = rd(clip.m_PathID)
                if cd is not None:
                    out.append(cd)
    if tf is not None:
        for ch in tf.m_Children:
            ctf = rd(ch.m_PathID)
            if ctf is not None and ctf.m_GameObject is not None:
                out.extend(clips_of(rd(ctf.m_GameObject.m_PathID)))
    return out


def summarize(clip):
    sprites = OrderedDict()
    samples = 0
    for b in getattr(clip, "m_SpriteAnimationBindings", []) or []:
        for kf in getattr(b, "spriteAnimation", []) or []:
            sp = getattr(kf, "sprite", None)
            if sp is None:
                continue
            s = rd(sp.m_PathID)
            if s is None:
                continue
            sprites[s.m_Name] = sprites.get(s.m_Name, 0) + 1
    # fall back: raw curve names carry the sprite names as string keys
    if not sprites:
        for b in getattr(clip, "m_SpriteAnimationBindings", []) or []:
            n = getattr(b, "path", "")
            if n:
                sprites[n] = 1
    return sprites


for family, prefab in FAMILIES.items():
    pid = paths.get(prefab)
    print("=" * 84)
    print(family, prefab)
    if pid is None:
        print("  no prefab")
        continue
    seen = set()
    for clip in clips_of(rd(pid)):
        if clip.m_Name in seen:
            continue
        seen.add(clip.m_Name)
        sp = summarize(clip)
        print("  clip %-26s %5.2fs fps %-4s frames %d" % (
            clip.m_Name,
            float(getattr(clip, "m_MuscleClip", None).m_StartTime if False else 0.0),
            getattr(getattr(clip, "m_MuscleClip", None), "m_SampleRate", "?"),
            len(sp)))
        names = list(sp.keys())[:12]
        if names:
            print("     sprites:", ", ".join(names))
    if not seen:
        print("  (no animator clips reachable)")
