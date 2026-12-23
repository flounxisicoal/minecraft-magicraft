"""Composites a summon prefab's sprite layers at their original transforms, in world units.

One sprite is not the creature: the light pillar is a faint wide glow plus two thin flanking columns,
the skull is a hidden inner copy plus a fire-shader copy, the grimoire is a book plus a bar. Measuring
any single PNG therefore compares the wrong thing. This walks the prefab, accumulates parent
transforms, drops UI/hidden/flipbook-helper layers, and rasterises every remaining sprite into one
canvas in world units — giving the silhouette ratio and palette that a 3D rig has to match.

Usage: python _tools/orig_composite.py            (all seven families)
       python _tools/orig_composite.py 1 4        (selected kinds)
"""
import io
import sys
from collections import Counter

import UnityPy
from PIL import Image, ImageDraw

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

FAMILIES = {
    1: ("pop", "7001111"),
    2: ("skull", "7002111"),
    3: ("hand", "7003111"),
    4: ("light", "7004111"),
    5: ("grimoire", "7005111"),
    6: ("genie", "7006111"),
    7: ("hive", "700701"),
}

# layers that are interfaces, hitboxes or shader masks rather than the creature's own body
SKIP_NAMES = {"ProgressBar", "GameObject", "SR_FireShader", "SR Fire", "FireSG", "WallShadow",
              "SRAttack", "SRAttack_Fire", "SR_Fire", "LoopVF", "ECStickLightning"}
SKIP_SPRITES = {"RuneBarFullColor", "RuneBarShort1", "Square"}
PPM = 40.0  # canvas pixels per world unit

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


def f(v, key, default=0.0):
    try:
        return float(getattr(v, key))
    except Exception:
        return default


def layers(go, tx, ty, sx, sy, out, depth=0):
    """Accumulates local transforms down the tree (2D only: x, y, uniform-ish scale)."""
    tf = rd(go.m_Transform.m_PathID) if go.m_Transform else None
    if tf is not None:
        lp, ls = tf.m_LocalPosition, tf.m_LocalScale
        tx += f(lp, "x") * sx
        ty += f(lp, "y") * sy
        sx *= f(ls, "x", 1.0)
        sy *= f(ls, "y", 1.0)
    for c in go.m_Components:
        d = rd(c.m_PathID)
        if d is None or type(d).__name__ != "SpriteRenderer":
            continue
        if getattr(d, "m_Enabled", 1) == 0:
            continue
        sp = getattr(d, "m_Sprite", None)
        if sp is None:
            continue
        s = rd(sp.m_PathID)
        if s is None or s.m_Name in SKIP_SPRITES:
            continue
        r = s.m_RD
        out.append((go.m_Name, s, tx, ty, sx, sy,
                    int(r.textureRect.width), int(r.textureRect.height)))
    if tf is not None:
        for ch in tf.m_Children:
            ctf = rd(ch.m_PathID)
            if ctf is not None and ctf.m_GameObject is not None:
                layers(rd(ctf.m_GameObject.m_PathID), tx, ty, sx, sy, out, depth + 1)


def composite(kind):
    family, prefab = FAMILIES[kind]
    pid = paths.get(prefab)
    if pid is None:
        print("  missing prefab")
        return
    found = []
    layers(rd(pid), 0.0, 0.0, 1.0, 1.0, found)
    found = [x for x in found if x[0] not in SKIP_NAMES]
    if not found:
        print("  no body sprite layers (mesh-only family)")
        return

    # world extents, sprite pivot assumed centred (Magicraft centres every unit sprite)
    xs, ys = [], []
    for name, s, tx, ty, sx, sy, tw, th in found:
        ppu = float(getattr(s, "m_PixelsToUnits", 100) or 100)
        hw = tw / ppu * abs(sx) / 2.0
        hh = th / ppu * abs(sy) / 2.0
        xs += [tx - hw, tx + hw]
        ys += [ty - hh, ty + hh]
    minx, maxx, miny, maxy = min(xs), max(xs), min(ys), max(ys)
    pad = 0.15
    cw = int((maxx - minx + 2 * pad) * PPM)
    chh = int((maxy - miny + 2 * pad) * PPM)
    canvas = Image.new("L", (cw, chh), 0)
    draw = ImageDraw.Draw(canvas)
    print("  layers %d  world bbox %.2f x %.2f  ratio %.2f" % (
        len(found), maxx - minx, maxy - miny, (maxx - minx) / max(maxy - miny, 1e-6)))
    for name, s, tx, ty, sx, sy, tw, th in found:
        ppu = float(getattr(s, "m_PixelsToUnits", 100) or 100)
        hw = tw / ppu * abs(sx) / 2.0
        hh = th / ppu * abs(sy) / 2.0
        x0 = (tx - hw - minx + pad) * PPM
        x1 = (tx + hw - minx + pad) * PPM
        # world y is up, canvas y is down
        y0 = (maxy - (ty + hh) + pad) * PPM
        y1 = (maxy - (ty - hh) + pad) * PPM
        draw.rectangle([x0, y0, x1, y1], outline=255, fill=90)
        print("    %-14s %-26s x%+6.2f y%+6.2f s%.2f -> %.2f x %.2f u"
              % (name, "%s(%dx%d)" % (s.m_Name, tw, th), tx, ty, sx,
                 maxx - minx, maxy - miny))

    small = canvas.resize((30, max(1, int(30 * chh / max(cw, 1) * 0.5))), Image.BOX)
    px = small.load()
    print("  composite silhouette (world proportions, y up):")
    for y in range(small.size[1]):
        row = "".join("#" if px[x, y] > 150 else ("+" if px[x, y] > 40 else " ")
                      for x in range(small.size[0]))
        print("   |" + row + "|")

    # palette of the real pixels, weighted by area so a big faint glow cannot outvote a small head
    colors = Counter()
    for name, s, tx, ty, sx, sy, tw, th in found:
        try:
            im = s.image.convert("RGBA")
        except Exception:
            continue
        im = im.resize((24, 24), Image.BOX)
        p = im.load()
        for yy in range(24):
            for xx in range(24):
                r, g, b, a = p[xx, yy]
                if a > 120 and not (r > 230 and g > 230 and b > 230):
                    colors[(r // 24 * 24, g // 24 * 24, b // 24 * 24)] += 1
    if colors:
        total = sum(colors.values())
        print("  palette:")
        for (r, g, b), n in colors.most_common(7):
            print("    #%02X%02X%02X %5.1f%%" % (r, g, b, 100.0 * n / total))


wanted = [int(a) for a in sys.argv[1:]] or sorted(FAMILIES)
for k in wanted:
    print("=" * 84)
    print(k, FAMILIES[k][0])
    composite(k)
