"""Paints the Magicraft wand and relic item icons.

The old sprites were eight identical blobs the item picked between with a modulo, which is why
they read as one dark smear in the inventory. This generator draws one 16x16 icon per wand id and
per relic id, from a small set of object archetypes chosen by the item's own name and skin group,
so a scythe looks like a scythe and every boot looks like a boot.

Drawing goes through a supersampled coverage mask and a fixed-top-left light, so every icon gets
the same rim light and outline the vanilla items have instead of a flat silhouette.

    python _tools/gen_itemart.py            # write the sprites and the item models
    python _tools/gen_itemart.py --dump 21 1002   # print icons as text to check a shape
"""
import json
import math
import os
import random
import sys

from PIL import Image

S = 16
SS = 4
W = S * SS
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GAMEDATA = os.path.join(ROOT, "_gamedata")
ASSETS = os.path.join(ROOT, "src", "main", "resources", "assets", "magicraft")
ITEM_TEX = os.path.join(ASSETS, "textures", "item")
ITEM_MODEL = os.path.join(ASSETS, "models", "item")


# ---------------------------------------------------------------- geometry


class Mask:
    """Coverage accumulator in final (16x16) coordinates, rasterised at 4x."""

    def __init__(self):
        self.b = [[0.0] * W for _ in range(W)]

    def _paint(self, test, box):
        x0, y0, x1, y1 = box
        for j in range(max(0, int(y0 * SS) - 1), min(W, int(y1 * SS) + 2)):
            fy = (j + 0.5) / SS
            if not (y0 - 0.1 <= fy <= y1 + 0.1):
                continue
            for i in range(max(0, int(x0 * SS) - 1), min(W, int(x1 * SS) + 2)):
                fx = (i + 0.5) / SS
                if x0 - 0.1 <= fx <= x1 + 0.1 and test(fx, fy):
                    if self.b[j][i] < 1.0:
                        self.b[j][i] = 1.0

    def seg(self, x0, y0, x1, y1, w):
        """A round-capped line, the workhorse for shafts and blades."""
        h = w / 2.0

        def test(px, py):
            dx, dy = x1 - x0, y1 - y0
            ln = dx * dx + dy * dy
            t = 0.0 if ln == 0 else ((px - x0) * dx + (py - y0) * dy) / ln
            t = max(0.0, min(1.0, t))
            qx, qy = x0 + t * dx, y0 + t * dy
            return (px - qx) ** 2 + (py - qy) ** 2 <= h * h

        self._paint(test, (min(x0, x1) - h, min(y0, y1) - h, max(x0, x1) + h, max(y0, y1) + h))

    def disc(self, cx, cy, r):
        self._paint(lambda px, py: (px - cx) ** 2 + (py - cy) ** 2 <= r * r, (cx - r, cy - r, cx + r, cy + r))

    def ring(self, cx, cy, r, w):
        lo, hi = (max(0.0, r - w / 2)) ** 2, (r + w / 2) ** 2

        def test(px, py):
            d = (px - cx) ** 2 + (py - cy) ** 2
            return lo <= d <= hi

        self._paint(test, (cx - r - w, cy - r - w, cx + r + w, cy + r + w))

    def rect(self, x0, y0, x1, y1):
        self._paint(lambda px, py: x0 <= px <= x1 and y0 <= py <= y1, (x0, y0, x1, y1))

    def poly(self, pts):
        xs = [p[0] for p in pts]
        ys = [p[1] for p in pts]

        def test(px, py):
            inside = False
            for k in range(len(pts)):
                ax, ay = pts[k]
                bx, by = pts[(k + 1) % len(pts)]
                if (ay > py) != (by > py):
                    t = (py - ay) / (by - ay)
                    if px < ax + t * (bx - ax):
                        inside = not inside
            return inside

        self._paint(test, (min(xs), min(ys), max(xs), max(ys)))

    def arc(self, cx, cy, r, w, a0, a1):
        """Flat-ended arc from radians a0 to a1, for bows and horns."""
        h = w / 2.0

        def test(px, py):
            dx, dy = px - cx, py - cy
            d = math.hypot(dx, dy)
            if abs(d - r) > h:
                return False
            a = math.atan2(dy, dx) % (2 * math.pi)
            a0n, a1n = a0 % (2 * math.pi), a1 % (2 * math.pi)
            if a0n <= a1n:
                return a0n <= a <= a1n
            return a >= a0n or a <= a1n

        self._paint(test, (cx - r - w, cy - r - w, cx + r + w, cy + r + w))

    def taper(self, x0, y0, x1, y1, w0, w1):
        """A line whose width runs from w0 to w1; horns, tails and blade tapers."""
        dx, dy = x1 - x0, y1 - y0
        ln = math.hypot(dx, dy) or 1.0

        def test(px, py):
            t = ((px - x0) * dx + (py - y0) * dy) / (ln * ln)
            if not (-0.02 <= t <= 1.02):
                return False
            t = max(0.0, min(1.0, t))
            qx, qy = x0 + t * dx, y0 + t * dy
            r = (w0 + (w1 - w0) * t) / 2.0
            return (px - qx) ** 2 + (py - qy) ** 2 <= r * r

        m = max(w0, w1)
        self._paint(test, (min(x0, x1) - m, min(y0, y1) - m, max(x0, x1) + m, max(y0, y1) + m))

    def coverage(self):
        out = [[0.0] * S for _ in range(S)]
        for y in range(S):
            for x in range(S):
                total = 0.0
                for j in range(SS):
                    row = self.b[y * SS + j]
                    for i in range(SS):
                        total += row[x * SS + i]
                out[y][x] = total / (SS * SS)
        return out


# ---------------------------------------------------------------- palette


def hsv(h, s, v):
    h = (h % 360) / 60.0
    c = v * s
    x = c * (1 - abs(h % 2 - 1))
    m = v - c
    seg = [(c, x, 0), (x, c, 0), (0, c, x), (0, x, c), (x, 0, c), (c, 0, x)][int(h) % 6]
    return tuple(int(round((q + m) * 255)) for q in seg)


def palette(base_hue, accent_hue, tier):
    """Four body tones plus an accent ramp, all pulled toward the same light.

    Values are deliberately high: a 16 pixel item is read at a glance against a bright inventory
    slot, so a mid-dark ramp disappears. Only the outline itself stays near black."""
    body_v = 0.62 + 0.07 * tier
    body_s = 0.30
    return {
        "o": hsv(base_hue, 0.62, 0.16),
        "-": hsv(base_hue, body_s + 0.12, body_v * 0.66),
        "#": hsv(base_hue, body_s, body_v),
        "+": hsv(base_hue, body_s - 0.12, min(0.99, body_v + 0.30)),
        "%": hsv(accent_hue, 0.55, 0.86),
        "*": hsv(accent_hue, 0.16, 1.0),
    }


def paint(body, accent, pal):
    """Turns two coverage masks into an RGBA picture with an outline and rim light.

    The outline is a one pixel ring around the union of both masks, so it can never eat the body:
    a two pixel shaft still keeps its own two pixels of wood and gains a dark rim outside them."""
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    px = img.load()

    def solid(mask, x, y):
        return 0 <= x < S and 0 <= y < S and mask[y][x] >= 0.45

    shape = [[max(body[y][x], accent[y][x]) for x in range(S)] for y in range(S)]

    def near(x, y, mask):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if solid(mask, x + dx, y + dy):
                return True
        return False

    # Rim: a transparent pixel touching the silhouette.
    rim = [[not solid(shape, x, y) and near(x, y, shape) for x in range(S)] for y in range(S)]

    for y in range(S):
        for x in range(S):
            if rim[y][x]:
                px[x, y] = pal["o"] + (255,)
                continue
            if not solid(shape, x, y):
                continue
            if solid(accent, x, y):
                # Accent keeps a bright core and falls off toward its own lower right.
                px[x, y] = pal["*"] + (255,) if solid(accent, x - 1, y - 1) else pal["%"] + (255,)
                continue
            # Light from the top left: the up-left flank catches it, the down-right flank shades.
            lit = not solid(shape, x - 1, y - 1)
            dark = not solid(shape, x + 1, y + 1)
            if lit:
                px[x, y] = pal["+"] + (255,)
            elif dark:
                px[x, y] = pal["-"] + (255,)
            else:
                px[x, y] = pal["#"] + (255,)
    return img


# ---------------------------------------------------------------- wand forms

# Most specific first: a name is matched against each row in turn, so 音叉 becomes a tuning fork
# and never a trident, and 死神镰刀 never a sword.
WAND_KEYWORDS = (
    (("音叉", "鲁特", "琴", "风笛", "喷笛", "海螺"), "lute"),
    (("镰", "斧"), "scythe"),
    (("三叉", "叉"), "trident"),
    (("弓",), "bow"),
    (("剑", "刃", "匕"), "sword"),
    (("枪", "矛", "炮", "刺", "辰星"), "spear"),
    (("旗",), "banner"),
    (("书", "秘籍", "誓言", "寓言", "法典", "古籍", "图书馆"), "book"),
    (("袋", "行囊", "包", "圣器"), "bag"),
    (("水晶", "奇点", "宇宙", "星髓", "恒星", "法球", "回响", "流光", "漏斗"), "orb"),
    (("角", "号"), "horn"),
    (("罐", "瓶", "壶"), "can"),
    (("伞",), "umbrella"),
    (("网",), "net"),
    (("锤", "砧", "冲击"), "hammer"),
    (("扫帚",), "broom"),
    (("花",), "flower"),
    (("守护", "王权"), "shield"),
    (("木棍", "老枝", "嫩枝", "手杖", "短杖", "针", "尺", "晶体管", "符"), "rod"),
)


def wand_form(name_zh, wand_id):
    """Picks an object archetype from the wand's own name.

    Order matters: the specific names are tested before the generic ones, so 三叉戟 never falls
    into the spear branch and 死神镰刀 never into the sword one. Anything unrecognised becomes a
    plain staff, which is what most Magicraft wands are."""
    n = name_zh
    for keys, form in WAND_KEYWORDS:
        if any(k in n for k in keys):
            return form
    # Everything else is a magic staff, the plain shape most of the table is: the head and grip
    # vary with the id so a hundred staves are not one picture.
    return ("staff", "scepter", "twig", "short")[wand_id % 4]


def draw_wand(form, seed):
    """Draws one wand. Every dimension wobbles a little with the id, so two wands that share an
    archetype still read as two different wands instead of a recolour of one."""
    body, accent = Mask(), Mask()
    r = random.Random(seed * 7919)

    def j(v, d=0.3):
        return v + r.uniform(-d, d)

    if form == "staff":
        body.seg(j(2.8, 0.4), 13.4, j(10.4, 0.3), j(5.4, 0.3), j(2.4, 0.3, ))
        body.ring(j(10.6, 0.3), j(5.2, 0.3), j(1.5, 0.2), 0.9)
        accent.disc(j(11.6, 0.4), j(3.4, 0.4), j(2.1, 0.35))
    elif form == "scepter":
        # A straight shaft with a claw holding the stone: the ceremonial end of the staff family.
        body.seg(3.4, 14.4, 10.0, 3.4, 2.2)
        body.seg(10.0, 3.4, 12.2, 5.4, 1.2)
        body.seg(10.0, 3.4, 8.4, 1.8, 1.2)
        accent.disc(10.4, 2.4, j(2.0, 0.3))
    elif form == "twig":
        # A crooked branch: two kinks instead of one straight shaft.
        body.taper(2.6, 14.4, 6.2, 9.6, 2.4, 1.9)
        body.taper(6.2, 9.6, 7.4, 6.2, 1.9, 1.6)
        body.taper(7.4, 6.2, 11.2, 3.2, 1.6, 1.1)
        body.seg(7.4, 6.6, 10.0, 8.4, 1.0)
        accent.disc(11.8, 2.6, j(1.7, 0.3))
    elif form == "short":
        # A stubby wand: short shaft, oversized head, held like a hammer.
        body.seg(4.0, 13.8, 9.6, 6.4, 2.6)
        accent.disc(10.6, 4.4, j(2.6, 0.4))
        body.ring(10.6, 4.4, 2.9, 0.8)
    elif form == "broom":
        body.seg(2.6, 14.4, 10.4, 6.0, 1.6)
        body.poly([(10.0, 6.4), (13.8, 2.4), (14.6, 4.6), (11.6, 8.2)])
        body.seg(11.0, 5.4, 13.6, 7.2, 0.9)
        accent.disc(13.0, 3.4, 1.2)
    elif form == "flower":
        body.seg(2.6, 14.2, 9.0, 7.4, 1.8)
        for k in range(5):
            a = math.radians(90 + k * 72)
            body.disc(9.6 + 2.2 * math.cos(a), 5.4 - 2.2 * math.sin(a), 1.5)
        accent.disc(9.6, 5.4, j(1.5, 0.25))
    elif form == "shield":
        body.seg(2.8, 14.2, 8.6, 8.2, 1.8)
        body.poly([(8.0, 2.0), (13.6, 4.2), (13.0, 9.4), (8.0, 12.4), (3.0, 9.4), (2.4, 4.2)])
        accent.disc(8.0, 7.0, j(2.0, 0.3))
    elif form == "rod":
        body.taper(j(2.8, 0.3), 13.8, j(11.4, 0.3), j(4.2, 0.3), j(2.5, 0.25), 1.6)
        body.ring(j(11.2, 0.3), j(4.4, 0.3), j(1.6, 0.2), 1.0)
        accent.disc(j(11.2, 0.3), j(4.4, 0.3), j(1.1, 0.25))
    elif form == "scythe":
        body.seg(j(2.4, 0.3), 14.2, j(10.6, 0.3), j(4.4, 0.3), j(2.2, 0.25))
        body.arc(j(10.2, 0.3), j(5.2, 0.3), j(4.8, 0.4), 1.7, math.radians(148), math.radians(305))
        accent.taper(j(5.6, 0.3), 3.6, j(8.0, 0.3), j(2.4, 0.3), 1.3, 0.6)
    elif form == "bow":
        # A recurve bow read at 16 pixels: the limbs bulge left of a straight vertical string.
        body.arc(j(12.4, 0.4), 8.0, j(6.4, 0.3), 1.9, math.radians(150), math.radians(210))
        body.seg(6.0, 1.8, 6.0, 14.2, 0.9)
        accent.seg(6.0, 6.6, 6.0, 9.4, 1.5)
        accent.disc(9.2, 8.0, 0.9)
    elif form == "sword":
        body.taper(j(3.6, 0.3), 13.0, j(11.6, 0.3), j(3.4, 0.3), j(2.8, 0.25), 1.4)
        body.seg(2.0, j(10.6, 0.3), j(6.6, 0.3), 14.6, 1.7)
        accent.disc(j(12.6, 0.3), j(2.8, 0.3), j(1.4, 0.25))
    elif form == "trident":
        body.seg(j(3.0, 0.3), 14.4, 9.6, j(5.0, 0.3), j(2.2, 0.25))
        body.seg(9.6, 5.0, 7.4, 2.6, 1.5)
        body.seg(9.6, 5.0, 11.8, 2.6, 1.5)
        body.seg(6.6, 2.4, 7.6, 1.4, 1.3)
        body.seg(11.0, 2.4, 12.2, 1.4, 1.3)
        accent.disc(9.6, 5.0, j(1.3, 0.2))
    elif form == "spear":
        body.seg(j(2.6, 0.3), 14.2, j(9.8, 0.3), j(4.6, 0.3), j(2.2, 0.25))
        body.poly([(13.2, 1.2), (11.6, 5.6), (9.2, 3.4)])
        accent.poly([(12.2, 2.4), (11.4, 4.8), (10.2, 3.6)])
    elif form == "banner":
        body.seg(j(3.2, 0.3), 14.6, j(3.2, 0.3), 1.8, j(2.0, 0.2))
        body.poly([(4.2, 2.2), (12.8, 3.4), (12.8, 8.4), (4.2, 7.2)])
        accent.disc(j(8.4, 0.4), j(5.2, 0.3), j(1.8, 0.3))
    elif form == "book":
        body.poly([(4.4, 3.2), (12.2, 2.2), (12.8, 12.8), (5.0, 13.6)])
        body.rect(2.4, 2.8, 4.8, 14.0)
        accent.rect(j(7.6, 0.3), j(4.8, 0.3), j(10.8, 0.3), j(7.8, 0.3))
    elif form == "bag":
        body.poly([(3.6, 6.0), (12.4, 6.0), (11.2, 14.0), (4.8, 14.0)])
        body.arc(8.0, 6.0, j(2.7, 0.25), 1.4, math.radians(182), math.radians(358))
        accent.disc(8.0, j(9.8, 0.4), j(1.8, 0.3))
    elif form == "orb":
        body.ring(8.0, j(8.0, 0.3), j(5.8, 0.3), 1.8)
        body.seg(8.0, 13.6, 8.0, 15.2, 1.4)
        accent.disc(8.0, j(8.0, 0.3), j(3.6, 0.3))
    elif form == "horn":
        body.taper(2.8, 14.2, j(11.2, 0.4), j(3.0, 0.4), 3.0, 1.2)
        body.taper(4.2, 13.4, j(12.4, 0.4), j(5.6, 0.4), 1.8, 0.8)
        accent.disc(j(11.8, 0.3), j(2.8, 0.3), 1.2)
    elif form == "lute":
        body.disc(6.0, 11.2, j(4.1, 0.3))
        body.seg(6.4, 10.8, j(11.8, 0.3), j(3.2, 0.3), 1.5)
        body.rect(10.8, 1.6, 13.0, 3.6)
        accent.disc(6.0, 11.2, j(1.6, 0.25))
    elif form == "can":
        body.rect(4.2, j(4.6, 0.3), 11.8, 13.8)
        body.poly([(4.2, 4.6), (8.0, j(2.2, 0.3)), (11.8, 4.6)])
        accent.rect(j(6.0, 0.4), j(7.2, 0.3), j(10.0, 0.4), j(10.8, 0.3))
    elif form == "umbrella":
        # Dome plus ribs: the ribs are what makes an umbrella read as an umbrella at 16 pixels.
        body.arc(8.0, j(9.8, 0.3), j(6.0, 0.3), 1.9, math.radians(182), math.radians(358))
        body.seg(8.0, 9.6, 8.0, 14.8, 1.4)
        body.arc(6.4, 14.8, 1.7, 1.3, math.radians(0), math.radians(180))
        body.seg(5.2, 5.6, 6.4, 9.4, 0.8)
        body.seg(10.8, 5.6, 9.6, 9.4, 0.8)
        accent.disc(8.0, j(4.8, 0.3), 1.2)
    elif form == "net":
        body.ring(8.0, 8.0, j(5.9, 0.3), 1.3)
        body.seg(3.4, 3.4, 12.6, 12.6, 0.8)
        body.seg(12.6, 3.4, 3.4, 12.6, 0.8)
        body.seg(8.0, 2.4, 8.0, 13.6, 0.8)
        accent.disc(8.0, 8.0, j(1.9, 0.25))
    elif form == "hammer":
        body.seg(j(2.8, 0.3), 14.0, j(9.0, 0.3), j(6.6, 0.3), j(2.2, 0.25))
        body.poly([(7.0, 5.2), (12.8, j(2.6, 0.4)), (13.8, 7.6), (8.2, 8.4)])
        accent.rect(j(9.4, 0.3), j(4.4, 0.3), j(12.4, 0.3), j(7.0, 0.3))
    else:
        body.seg(2.8, 13.4, 10.4, 5.4, 2.4)
        accent.disc(11.8, 3.4, 2.2)

    # Grip furniture: one to three studs up the shaft, placed from the id, so two wands of the same
    # archetype differ where a player looks first — at the handle.
    studs = 1 + seed % 3
    for k in range(studs):
        t = 0.18 + 0.24 * ((seed // 3 + k * 5) % 4) / 3.0
        gx = 2.8 + (10.4 - 2.8) * t * (1.0 if form != "banner" else 0.0)
        gy = 13.4 - (13.4 - 5.4) * t
        if form == "banner":
            gx, gy = 3.2, 13.0 - 3.0 * k
        if (seed + k) % 2 == 0:
            accent.disc(gx, gy, 0.85)
        else:
            body.ring(gx, gy, 1.05, 0.75)
    return body, accent


# ---------------------------------------------------------------- relic forms


def relic_form(group, name_zh, relic_id):
    """Picks an archetype from the relic's equipment slot, then from its name.

    A skin group tells us which body slot the relic belongs to, which is the strongest signal, but
    forty-eight relics have no skin at all. For those the name decides: a key is drawn as a key and
    an hourglass as an hourglass, instead of every charm falling back to one pentagon."""
    slot = {
        "jianjia": "pauldron",
        "xie": "boot",
        "maozi": "hat",
        "yanjing": "glasses",
        "yifu": "shirt",
        "pifeng": "cape",
        "mianju": "mask",
        "erduo": "earring",
        "erduo2": "earring",
        "beishi": "amulet",
        "shou": "glove",
        "shouchi": "held",
        "toufa": "hairpin",
        "weiba": "tail",
        "shipin": "jewel",
    }.get(group)
    if slot:
        return slot
    n = name_zh
    for keys, form in RELIC_KEYWORDS:
        if any(k in n for k in keys):
            return form
    return ("charm", "sigil", "rune", "crown")[relic_id % 4]


# Name based fallback for the relics that carry no skin group.
RELIC_KEYWORDS = (
    (("钥匙", "之钥", "金钥", "银钥"), "key"),
    (("沙漏", "水滴", "凝滞"), "hourglass"),
    (("鱼叉",), "harpoon"),
    (("手印", "手套", "之手"), "glove"),
    (("披风", "翅膀", "羽", "尾", "触须"), "cape"),
    (("护符", "玉佩", "吊坠", "祝福", "恩典"), "amulet"),
    (("符文", "咒", "卷轴", "卡", "羊皮纸"), "scroll"),
    (("金杯", "杯", "存钱", "罐", "矿机"), "cup"),
    (("透镜", "观察", "眼睛", "大脑"), "lens"),
    (("甲", "体魄", "大炮", "改造"), "plate"),
    (("收割", "剑", "军", "兽", "狴犴", "精灵"), "blade"),
)


def draw_relic_extra(form, seed, body, accent, j):
    """The archetypes that only the name based relics need."""
    if form == "key":
        body.ring(8.0, 3.6, 2.4, 1.3)
        body.seg(8.0, 6.0, 8.0, 14.2, 1.7)
        body.seg(8.0, 11.4, 11.2, 11.4, 1.2)
        body.seg(8.0, 13.8, 10.4, 13.8, 1.2)
        accent.disc(8.0, 3.6, j(1.1, 0.2))
    elif form == "hourglass":
        body.seg(3.6, 2.6, 12.4, 2.6, 1.4)
        body.seg(3.6, 13.8, 12.4, 13.8, 1.4)
        body.poly([(4.6, 3.2), (11.4, 3.2), (8.0, 8.2)])
        body.poly([(8.0, 8.2), (11.4, 13.2), (4.6, 13.2)])
        accent.disc(8.0, j(10.4, 0.4), j(1.7, 0.25))
    elif form == "harpoon":
        body.seg(2.6, 14.4, 10.6, 4.6, 1.6)
        body.seg(10.6, 4.6, 13.6, 2.2, 1.2)
        body.seg(10.6, 4.6, 12.4, 7.4, 1.1)
        body.seg(10.6, 4.6, 8.0, 2.4, 1.1)
        accent.disc(10.6, 4.6, j(1.2, 0.2))
    elif form == "scroll":
        body.rect(4.0, 3.4, 12.0, 12.6)
        body.rect(2.6, 2.4, 4.6, 13.6)
        body.rect(11.4, 2.4, 13.4, 13.6)
        accent.seg(6.6, 6.0, 9.8, 6.0, 0.9)
        accent.seg(6.6, 8.4, 9.8, 8.4, 0.9)
    elif form == "cup":
        body.arc(8.0, 6.6, 4.4, 1.8, math.radians(180), math.radians(360))
        body.poly([(3.6, 6.4), (12.4, 6.4), (8.0, 11.4)])
        body.seg(8.0, 11.0, 8.0, 13.2, 1.5)
        body.rect(5.0, 13.0, 11.0, 14.4)
        accent.disc(8.0, j(4.4, 0.3), j(1.6, 0.3))
    elif form == "lens":
        body.ring(9.0, 7.0, j(4.6, 0.3), 1.6)
        body.seg(5.6, 10.4, 2.6, 14.0, 2.0)
        accent.disc(9.0, 7.0, j(2.6, 0.3))
    elif form == "plate":
        body.poly([(5.0, 2.4), (11.0, 2.4), (13.0, 8.0), (11.0, 13.8), (5.0, 13.8), (3.0, 8.0)])
        accent.disc(8.0, 8.0, j(2.2, 0.3))
        body.ring(8.0, 8.0, 3.2, 0.8)
    elif form == "blade":
        body.taper(4.6, 13.6, 12.4, 3.0, 2.0, 0.9)
        body.seg(3.0, 11.4, 7.0, 14.6, 1.5)
        accent.disc(j(12.6, 0.3), j(2.6, 0.3), 1.3)
    elif form == "sigil":
        body.ring(8.0, 8.0, 5.6, 1.3)
        body.seg(8.0, 2.8, 8.0, 13.2, 1.0)
        body.seg(3.0, 8.0, 13.0, 8.0, 1.0)
        body.ring(8.0, 8.0, 2.4, 1.1)
        accent.disc(8.0, 8.0, j(1.3, 0.2))
    elif form == "rune":
        body.rect(5.0, 2.6, 11.0, 13.6)
        body.poly([(5.0, 2.6), (8.0, 0.8), (11.0, 2.6)])
        accent.seg(8.0, 5.0, 8.0, 11.2, 1.1)
        accent.seg(6.2, 7.0, 9.8, 9.4, 0.9)
    elif form == "crown":
        body.poly([(3.0, 12.4), (3.0, 5.2), (5.6, 8.2), (8.0, 3.4), (10.4, 8.2), (13.0, 5.2), (13.0, 12.4)])
        body.rect(3.0, 11.4, 13.0, 13.4)
        accent.disc(8.0, j(9.6, 0.3), j(1.4, 0.25))


def draw_relic(form, seed):
    """Draws one relic. Like the wands, the proportions wobble with the id so that nine amulets
    are nine amulets rather than one amulet recoloured nine times."""
    body, accent = Mask(), Mask()
    r = random.Random(seed * 104729)

    def j(v, d=0.25):
        return v + r.uniform(-d, d)

    if form == "pauldron":
        # Three stacked plates, the way a shoulder guard is built up.
        body.poly([(2.6, 8.4), (13.4, 8.4), (12.2, 11.2), (3.8, 11.2)])
        body.poly([(3.4, 10.6), (12.6, 10.6), (11.6, 12.8), (4.4, 12.8)])
        body.arc(8.0, 9.0, 5.4, 1.6, math.radians(196), math.radians(344))
        accent.disc(8.0, j(9.4, 0.2), j(1.5, 0.25))
    elif form == "boot":
        body.poly([(4.2, 2.6), (9.8, 2.6), (9.8, 9.4), (13.4, 11.6), (13.4, 13.8), (4.2, 13.8)])
        accent.rect(4.8, j(7.0, 0.3), 9.2, j(8.8, 0.3))
        body.rect(3.4, 13.0, 13.8, 14.2)
    elif form == "hat":
        body.arc(8.0, j(9.2, 0.2), 5.6, 2.6, math.radians(176), math.radians(364))
        body.rect(1.8, 8.8, 14.2, 11.2)
        accent.rect(j(7.0, 0.3), 8.8, j(9.0, 0.3), 11.2)
    elif form == "glasses":
        body.ring(4.8, 8.6, 2.9, 1.4)
        body.ring(11.2, 8.6, 2.9, 1.4)
        body.seg(7.6, 8.2, 8.4, 8.2, 1.0)
        body.seg(2.0, 8.0, 3.2, 7.4, 0.8)
        body.seg(12.8, 7.4, 14.0, 8.0, 0.8)
        accent.disc(4.8, 8.6, j(1.3, 0.2))
        accent.disc(11.2, 8.6, j(1.3, 0.2))
    elif form == "shirt":
        body.poly([(4.6, 2.4), (11.4, 2.4), (11.4, 5.4), (14.2, 6.6), (13.0, 9.8),
                   (11.4, 9.2), (11.4, 14.2), (4.6, 14.2), (4.6, 9.2), (3.0, 9.8),
                   (1.8, 6.6), (4.6, 5.4)])
        accent.seg(8.0, 2.6, 8.0, j(13.8, 0.2), 1.1)
        accent.disc(8.0, j(4.6, 0.2), 1.1)
    elif form == "cape":
        body.poly([(5.4, 2.2), (10.6, 2.2), (13.6, 14.4), (2.4, 14.4)])
        body.arc(8.0, 3.0, 3.0, 1.4, math.radians(186), math.radians(354))
        accent.rect(j(6.4, 0.3), 4.6, j(9.6, 0.3), 6.0)
        accent.seg(8.0, 6.4, 8.0, 13.6, 0.8)
    elif form == "mask":
        body.poly([(3.2, 3.6), (12.8, 3.6), (12.8, 9.4), (8.0, 13.8), (3.2, 9.4)])
        accent.rect(j(5.0, 0.25), 5.8, j(7.2, 0.25), 7.8)
        accent.rect(j(8.8, 0.25), 5.8, j(11.0, 0.25), 7.8)
    elif form == "earring":
        # A hook over the ear, a length of chain, then a stone: the hook is what identifies it.
        body.arc(8.0, 4.6, 3.2, 1.5, math.radians(6), math.radians(184))
        body.seg(4.8, 4.6, 4.8, 2.2, 1.3)
        body.seg(11.2, 4.6, 11.2, 7.6, 1.1)
        body.seg(11.2, 7.6, 8.0, 8.4, 1.1)
        accent.poly([(8.0, 8.2), (10.6, 10.8), (8.0, 14.0), (5.4, 10.8)])
    elif form == "amulet":
        body.arc(8.0, 5.4, 4.8, 1.2, math.radians(4), math.radians(176))
        body.seg(3.4, 5.6, 8.0, 11.8, 1.1)
        body.seg(12.6, 5.6, 8.0, 11.8, 1.1)
        body.ring(8.0, 12.2, j(2.2, 0.25), 0.9)
        accent.disc(8.0, 12.2, j(1.7, 0.25))
    elif form == "glove":
        body.poly([(4.2, 6.2), (11.4, 6.2), (12.2, 11.4), (3.4, 11.4)])
        body.seg(4.8, 6.2, 4.2, 2.8, 1.4)
        body.seg(7.2, 6.2, 7.0, 2.2, 1.4)
        body.seg(9.6, 6.2, 9.9, 2.6, 1.4)
        body.seg(11.8, 6.6, 13.0, 4.4, 1.3)
        accent.rect(j(6.0, 0.3), 8.0, j(9.4, 0.3), 9.8)
    elif form == "held":
        body.taper(4.0, 13.4, j(11.2, 0.3), j(3.4, 0.3), 1.9, 0.9)
        body.seg(2.6, 12.0, 6.4, 14.6, 1.4)
        body.ring(11.4, 3.2, 1.6, 0.8)
        accent.disc(j(11.6, 0.25), j(3.0, 0.25), j(1.2, 0.25))
    elif form == "hairpin":
        body.seg(2.8, 13.2, 11.6, 4.0, 1.2)
        body.seg(11.6, 4.0, 13.4, 5.8, 1.1)
        body.disc(4.2, 12.0, 1.8)
        accent.disc(j(12.4, 0.3), j(3.2, 0.3), j(1.8, 0.3))
    elif form == "tail":
        body.taper(3.6, 13.8, j(10.8, 0.4), j(4.2, 0.4), 3.0, 0.9)
        body.taper(5.2, 13.0, j(12.6, 0.4), j(6.2, 0.4), 1.6, 0.7)
        accent.disc(j(11.4, 0.3), j(3.4, 0.3), j(1.4, 0.25))
    elif form == "jewel":
        body.poly([(8.0, 2.2), (12.8, 7.4), (8.0, 14.0), (3.2, 7.4)])
        body.seg(3.6, 7.4, 12.4, 7.4, 0.8)
        accent.poly([(8.0, 4.8), (10.6, 7.4), (8.0, 11.6), (5.4, 7.4)])
    elif form in ("key", "hourglass", "harpoon", "scroll", "cup", "lens", "plate", "blade",
                  "sigil", "rune", "crown"):
        draw_relic_extra(form, seed, body, accent, j)
    else:
        body.poly([(8.0, 2.2), (12.8, 6.2), (11.2, 13.8), (4.8, 13.8), (3.2, 6.2)])
        body.ring(8.0, 8.2, j(2.6, 0.3), 0.8)
        accent.disc(8.0, j(8.2, 0.3), j(1.9, 0.3))

    # One charm per relic: a corner stud or a hanging bead, placed from the id.
    if seed % 4 == 0:
        accent.rect(6.2 + (seed % 3), 14.2, 9.4 - (seed % 2), 15.0)
    elif seed % 4 == 1:
        body.disc(2.6 + (seed % 4) * 0.6, 3.4, 1.0)
    elif seed % 4 == 2:
        accent.disc(13.0 - (seed % 5) * 0.5, 12.6, 0.9)
    return body, accent


# ---------------------------------------------------------------- tables


def load(name):
    raw = open(os.path.join(GAMEDATA, name + ".json"), "rb").read()
    for enc in ("utf-8", "utf-8-sig", "gbk"):
        try:
            return json.loads(raw.decode(enc))
        except Exception:
            pass
    raise SystemExit("cannot decode " + name)


# The text tables are keyed by a per-kind id block, not by the item id.
WAND_TEXT_BASE = 5000000
RELIC_TEXT_BASE = 4000000


def zh_name(row):
    """The Chinese display name, or "" when the table has no usable entry.

    One wand (id 1013) stores its name as the number 777, so a plain truthiness test crashes deep
    inside the form chooser; everything that needs a name goes through here instead."""
    if not row:
        return ""
    v = row.get("chineseS")
    return v.strip() if isinstance(v, str) else (str(v) if isinstance(v, int) else "")


def ascii_dump(img):
    rows = []
    px = img.load()
    for y in range(S):
        row = ""
        for x in range(S):
            r, g, b, a = px[x, y]
            if a == 0:
                row += "."
            else:
                v = (r + g + b) / 3.0
                row += ".:-=+*#%@"[min(8, int(v * 9 / 256))]
        rows.append(row)
    return "\n".join(rows)


# ---------------------------------------------------------------- main


def main():
    argv = sys.argv[1:]
    wands = load("WandConfig")
    text_wand = {int(t["id"]) - WAND_TEXT_BASE: t for t in load("TextConfig_Wand")}
    relics = load("RelicConfig")
    text_relic = {int(t["id"]) - RELIC_TEXT_BASE: t for t in load("TextConfig_Relic")}

    wand_rows = []
    for w in sorted(wands, key=lambda r: int(r["id"])):
        wid = int(w["id"])
        zh = zh_name(text_wand.get(wid))
        if not zh:
            continue
        wand_rows.append((wid, zh, int(w.get("specialAbility") or 0)))

    relic_rows = []
    for r in sorted(relics, key=lambda r: int(r["id"])):
        rid = int(r["id"])
        zh = zh_name(text_relic.get(rid))
        if not zh:
            continue
        skin = (r.get("skinName") or "").strip()
        group = skin.split("/")[0] if skin else ""
        relic_rows.append((rid, zh, group, int(r.get("abilityType") or 0)))

    if argv and argv[0] == "--dump":
        want = {int(a) for a in argv[1:]}
        for wid, zh, _ in wand_rows:
            if wid in want:
                pal = palette(TIER_HUE.get(wid, 210), ACCENT_HUE[(wid * 37) % len(ACCENT_HUE)], tier_of(wid))
                b, a = draw_wand(wand_form(zh, wid), wid)
                print("== wand", wid, zh)
                print(ascii_dump(paint(b.coverage(), a.coverage(), pal)))
        for rid, zh, group, _ in relic_rows:
            if rid in want:
                pal = palette(GROUP_HUE.get(group, 40), ACCENT_HUE[(rid * 53) % len(ACCENT_HUE)], 2)
                b, a = draw_relic(relic_form(group, zh, rid), rid)
                print("== relic", rid, zh, group)
                print(ascii_dump(paint(b.coverage(), a.coverage(), pal)))
        return

    os.makedirs(ITEM_TEX, exist_ok=True)
    os.makedirs(ITEM_MODEL, exist_ok=True)

    # The eight old shared blobs would otherwise linger as dead art.
    for f in os.listdir(ITEM_TEX):
        if f.startswith(("wand_", "relic_")):
            os.remove(os.path.join(ITEM_TEX, f))
    for f in os.listdir(ITEM_MODEL):
        if f.startswith(("wand_", "relic_")) and f not in ("wand.json", "relic.json"):
            os.remove(os.path.join(ITEM_MODEL, f))

    seen = {}

    def emit(kind, ident, render, overrides):
        """Writes one icon, nudging its hue until it differs from every icon already written.

        Two relics in the same slot group (both jianjia, say) can quantise to the same 16x16
        picture even with per-id jitter, and then the pair is indistinguishable in the inventory.
        A few degrees of hue costs nothing in readability and guarantees uniqueness."""
        for step in range(0, 40):
            shift = 0 if step == 0 else (5 * (step + 1) // 2) * (1 if step % 2 else -1)
            img = render(shift)
            key = img.tobytes()
            if key not in seen:
                break
        else:
            raise SystemExit("cannot separate icon for %s %d" % (kind, ident))
        seen[key] = "%s %d" % (kind, ident)
        img.save(os.path.join(ITEM_TEX, "%s_%d.png" % (kind, ident)))
        model = {
            "parent": "minecraft:item/generated",
            "textures": {"layer0": "magicraft:item/%s_%d" % (kind, ident)},
        }
        with open(os.path.join(ITEM_MODEL, "%s_%d.json" % (kind, ident)), "w", encoding="utf-8") as f:
            json.dump(model, f, indent=2)
            f.write("\n")
        overrides.append({"predicate": {"custom_model_data": ident}, "model": "magicraft:item/%s_%d" % (kind, ident)})

    wand_over = []
    for wid, zh, _ in wand_rows:
        body, accent = draw_wand(wand_form(zh, wid), wid)
        cov, acc = body.coverage(), accent.coverage()

        def render_shift(shift, cov=cov, acc=acc, wid=wid):
            pal = palette(TIER_HUE.get(wid, 210) + shift, ACCENT_HUE[(wid * 37) % len(ACCENT_HUE)] + shift,
                          tier_of(wid))
            return paint(cov, acc, pal)

        emit("wand", wid, render_shift, wand_over)

    relic_over = []
    for rid, zh, group, _ in relic_rows:
        body, accent = draw_relic(relic_form(group, zh, rid), rid)
        cov, acc = body.coverage(), accent.coverage()

        def render_shift(shift, cov=cov, acc=acc, rid=rid, group=group):
            pal = palette(GROUP_HUE.get(group, 40) + shift, ACCENT_HUE[(rid * 53) % len(ACCENT_HUE)] + shift, 2)
            return paint(cov, acc, pal)

        emit("relic", rid, render_shift, relic_over)

    for kind, rows in (("wand", wand_rows), ("relic", relic_rows)):
        master = {
            "parent": "minecraft:item/generated",
            "textures": {"layer0": "magicraft:item/%s_%d" % (kind, rows[0][0])},
            "overrides": wand_over if kind == "wand" else relic_over,
        }
        with open(os.path.join(ITEM_MODEL, kind + ".json"), "w", encoding="utf-8") as f:
            json.dump(master, f, indent=2)
            f.write("\n")

    print("wrote %d wand icons, %d relic icons, %d distinct images" % (len(wand_rows), len(relic_rows), len(seen)))


TIER_HUE = {}
GROUP_HUE = {
    "jianjia": 205, "xie": 26, "maozi": 42, "yanjing": 190, "yifu": 268,
    "pifeng": 225, "mianju": 348, "erduo": 320, "erduo2": 300, "beishi": 46,
    "shou": 12, "shouchi": 190, "toufa": 340, "weiba": 30, "shipin": 280, "": 38,
}
ACCENT_HUE = [186, 32, 48, 205, 280, 150, 320, 60]


def tier_of(wid):
    """Wand tiers by the id's hundreds, matching how Magicraft orders its drops."""
    if wid < 100:
        return 0
    if wid < 400:
        return 1
    if wid < 1000:
        return 2
    return 3


def init_wand_hues():
    for wid, base in ((100, 30), (200, 275), (400, 18), (600, 45), (800, 300), (1000, 265)):
        for k in range(10):
            TIER_HUE[wid + k] = base
            TIER_HUE[wid * 10 + k] = base


init_wand_hues()
for _wid in range(0, 40):
    TIER_HUE.setdefault(_wid, 28)
for _wid in range(100, 110):
    TIER_HUE.setdefault(_wid, 30)

if __name__ == "__main__":
    main()
