"""Generate every asset the mod needs from the extracted Magicraft icon set.

Spell icons come from _icons/spell_<icon>.png (128x128 RGBA exported from the source game).
Wand and relic sprites are drawn here so each item variant has a distinct look without
shipping hundreds of files.
"""
import json
import os
import sys
import io

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

from PIL import Image, ImageDraw

ROOT = r"D:\minecraft-magicraft-1.21.2"
GAMEDATA = os.path.join(ROOT, "_gamedata")
ICONS = os.path.join(ROOT, "_icons")
RES = os.path.join(ROOT, "src", "main", "resources")
ASSETS = os.path.join(RES, "assets", "magicraft")
JAVA = os.path.join(ROOT, "src", "main", "java", "com", "magicraft")

# Icon atlas budget: the source game ships 128x128 icons, but a spell icon is never drawn larger
# than a 16x16 item slot, and 130 icons at 128x128 overflow the block atlas (2.1M texels into
# ~524K), so Minecraft drops the excess and the icons render as missing textures.
ICON_SIZE = 32


def load(name):
    raw = open(os.path.join(GAMEDATA, name + ".json"), "rb").read()
    return json.loads(raw.decode("utf-8-sig"))


def ensure(path):
    os.makedirs(path, exist_ok=True)
    return path


def write_json(path, data):
    ensure(os.path.dirname(path))
    with open(path, "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
        f.write("\n")


# ---------------------------------------------------------------- spell icons
def spell_icons():
    spells = load("SpellConfig")
    icons = []
    for row in sorted(spells, key=lambda r: int(r["id"])):
        icon = str(row.get("icon") or "").strip()
        if icon and icon not in icons:
            icons.append(icon)
    icons.sort()

    # Icons live under textures/item/ because that is the only place the block atlas looks.
    # Vanilla's assets/minecraft/atlases/blocks.json stitches the directories "block/" and
    # "item/" plus a few named singles, so a texture in any other folder is never loaded at all
    # and turns into a missing-texture warning. Earlier this generator wrote textures/spell/,
    # which no atlas source covers, so all 130 icons were absent from the atlas even though the
    # PNGs were on disk and valid.
    tex_dir = ensure(os.path.join(ASSETS, "textures", "item"))
    fallback = os.path.join(ICONS, "spell_1001.png")
    copied = 0
    for icon in icons:
        src = os.path.join(ICONS, "spell_%s.png" % icon)
        if not os.path.exists(src):
            src = fallback
        else:
            copied += 1
        dst = os.path.join(tex_dir, "spell_icon_%s.png" % icon)
        # The source exports are 128x128 while an icon is only ever drawn into a 16x16 slot, so
        # 32x32 keeps it crisp at GUI scale 2 and keeps the atlas budget comfortable.
        img = Image.open(src).convert("RGBA")
        if img.size != (ICON_SIZE, ICON_SIZE):
            img = img.resize((ICON_SIZE, ICON_SIZE), Image.LANCZOS)
        img.save(dst)

    # One model per icon, plus the base spell model that selects between them.
    item_models = ensure(os.path.join(ASSETS, "models", "item"))
    overrides = []
    for index, icon in enumerate(icons, start=1):
        write_json(os.path.join(item_models, "spell_%s.json" % icon), {
            "parent": "minecraft:item/generated",
            "textures": {"layer0": "magicraft:item/spell_icon_%s" % icon},
        })
        overrides.append({
            "predicate": {"custom_model_data": index},
            "model": "magicraft:item/spell_%s" % icon,
        })
    write_json(os.path.join(item_models, "spell.json"), {
        "parent": "minecraft:item/generated",
        "textures": {"layer0": "magicraft:item/spell_icon_1001"},
        "overrides": overrides,
    })
    # Drop icons left in the old textures/spell/ folder: no atlas source covers that directory,
    # so anything still there is shipped weight that can never be sampled.
    stale = os.path.join(ASSETS, "textures", "spell")
    if os.path.isdir(stale):
        for name in os.listdir(stale):
            if name.endswith(".png"):
                os.remove(os.path.join(stale, name))
        try:
            os.rmdir(stale)
        except OSError:
            pass
    print("spell icons: %d distinct (%d from source, %d fallback)" % (len(icons), copied, len(icons) - copied))

    # Java table so SpellItem can turn an icon name into its custom_model_data value.
    lines = []
    lines.append("package com.magicraft.data;")
    lines.append("")
    lines.append("import java.util.LinkedHashMap;")
    lines.append("import java.util.Map;")
    lines.append("")
    lines.append("/**")
    lines.append(" * Maps each Magicraft spell icon to the {@code custom_model_data} value that selects its")
    lines.append(" * model, generated together with the models in {@code assets/magicraft/models/item}.")
    lines.append(" */")
    lines.append("public final class SpellIcons {")
    lines.append("    private static final Map<String, Integer> INDEX = new LinkedHashMap<>();")
    lines.append("")
    lines.append("    static {")
    for index, icon in enumerate(icons, start=1):
        lines.append('        INDEX.put("%s", %d);' % (icon, index))
    lines.append("    }")
    lines.append("")
    lines.append("    private SpellIcons() {}")
    lines.append("")
    lines.append("    /** Model selector for one icon, defaulting to the first icon when unknown. */")
    lines.append("    public static int index(String icon) {")
    lines.append("        if (icon == null) {")
    lines.append("            return 1;")
    lines.append("        }")
    lines.append("        Integer value = INDEX.get(icon);")
    lines.append("        return value == null ? 1 : value;")
    lines.append("    }")
    lines.append("")
    lines.append("    public static int count() {")
    lines.append("        return INDEX.size();")
    lines.append("    }")
    lines.append("}")
    with open(os.path.join(JAVA, "data", "SpellIcons.java"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    return len(icons)


# ------------------------------------------------------- wand / relic sprites
def gradient_sprite(path, hue_stops, shape):
    """Draws a 16x16 item sprite by filling a stencil with a vertical colour ramp."""
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    pixels = img.load()
    height = max(1, len(hue_stops) - 1)
    for (x, y) in shape:
        if 0 <= x < 16 and 0 <= y < 16:
            t = y / 15.0
            pos = t * height
            i = min(height - 1, int(pos))
            frac = pos - i
            a = hue_stops[i]
            b = hue_stops[i + 1]
            color = tuple(int(a[k] + (b[k] - a[k]) * frac) for k in range(3)) + (255,)
            pixels[x, y] = color
    # Outline keeps the silhouette readable against any inventory background.
    outline = set()
    for (x, y) in shape:
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                nx, ny = x + dx, y + dy
                if 0 <= nx < 16 and 0 <= ny < 16 and (nx, ny) not in shape:
                    outline.add((nx, ny))
    for (x, y) in outline:
        r, g, b, _ = pixels[x, y]
        if _ == 0:
            pixels[x, y] = (22, 18, 34, 210)
    img.save(path)


WAND_SHAPE = []
for y in range(9, 16):
    WAND_SHAPE.append((4 + (15 - y), y))          # shaft, leaning up-right
for y in range(8, 16):
    WAND_SHAPE.append((5 + (15 - y), y))
for (x, y) in [(11, 3), (12, 3), (10, 4), (11, 4), (12, 4), (13, 4), (11, 5), (12, 5),
               (10, 5), (13, 5), (11, 2), (12, 2)]:
    WAND_SHAPE.append((x, y))                      # crystal head

WAND_PALETTES = [
    [(120, 90, 66), (150, 115, 82), (40, 220, 255), (150, 245, 255)],
    [(96, 74, 58), (128, 100, 72), (255, 120, 60), (255, 210, 120)],
    [(88, 70, 60), (120, 96, 78), (150, 90, 255), (220, 180, 255)],
    [(104, 86, 64), (140, 116, 86), (90, 230, 140), (200, 255, 200)],
    [(80, 64, 52), (110, 88, 66), (255, 80, 120), (255, 190, 210)],
    [(112, 92, 70), (152, 124, 92), (255, 226, 90), (255, 250, 200)],
    [(72, 60, 50), (100, 82, 64), (110, 170, 255), (200, 225, 255)],
    [(92, 76, 60), (130, 106, 82), (230, 240, 250), (255, 255, 255)],
]

RELIC_SHAPE = []
for y in range(4, 13):
    for x in range(4, 12):
        if (x - 7.5) ** 2 + (y - 8) ** 2 <= 15:
            RELIC_SHAPE.append((x, y))
for (x, y) in [(7, 2), (8, 2), (7, 3), (8, 3), (7, 13), (8, 13)]:
    RELIC_SHAPE.append((x, y))

RELIC_PALETTES = [
    [(190, 160, 60), (245, 220, 120), (255, 250, 210), (255, 255, 255)],
    [(60, 150, 190), (110, 210, 240), (200, 245, 255), (255, 255, 255)],
    [(170, 70, 160), (225, 130, 215), (250, 210, 245), (255, 255, 255)],
    [(70, 160, 80), (130, 210, 130), (215, 250, 210), (255, 255, 255)],
    [(180, 80, 60), (230, 130, 100), (255, 215, 195), (255, 255, 255)],
    [(110, 110, 130), (170, 170, 195), (230, 230, 245), (255, 255, 255)],
    [(60, 70, 150), (110, 125, 220), (200, 210, 255), (255, 255, 255)],
    [(150, 120, 90), (200, 170, 130), (245, 230, 205), (255, 255, 255)],
]


def item_sprites():
    item_dir = ensure(os.path.join(ASSETS, "textures", "item"))
    model_dir = ensure(os.path.join(ASSETS, "models", "item"))

    for kind, shape, palettes in (("wand", WAND_SHAPE, WAND_PALETTES),
                                  ("relic", RELIC_SHAPE, RELIC_PALETTES)):
        overrides = []
        for index, palette in enumerate(palettes, start=1):
            name = "%s_%d" % (kind, index)
            gradient_sprite(os.path.join(item_dir, name + ".png"), palette, shape)
            write_json(os.path.join(model_dir, name + ".json"), {
                "parent": "minecraft:item/generated",
                "textures": {"layer0": "magicraft:item/%s" % name},
            })
            overrides.append({
                "predicate": {"custom_model_data": index},
                "model": "magicraft:item/%s" % name,
            })
        write_json(os.path.join(model_dir, kind + ".json"), {
            "parent": "minecraft:item/generated",
            "textures": {"layer0": "magicraft:item/%s_1" % kind},
            "overrides": overrides,
        })
    print("wand/relic sprites: %d variants each" % len(WAND_PALETTES))


# ---------------------------------------------------------------------- misc
def lang_files():
    lang_dir = ensure(os.path.join(ASSETS, "lang"))
    write_json(os.path.join(lang_dir, "zh_cn.json"), {
        "itemGroup.magicraft": "魔法工艺",
        "gui.magicraft.wand": "法杖装配",
        "message.magicraft.no_mana": "魔力不足",
        "message.magicraft.cooldown": "法杖尚未冷却",
    })
    write_json(os.path.join(lang_dir, "en_us.json"), {
        "itemGroup.magicraft": "Magicraft",
        "gui.magicraft.wand": "Wand Assembly",
        "message.magicraft.no_mana": "Not enough mana",
        "message.magicraft.cooldown": "The wand has not cooled down yet",
    })


def pack_meta():
    write_json(os.path.join(RES, "pack.mcmeta"), {
        "pack": {
            "description": "Magicraft resources",
            "pack_format": 46,
        }
    })


def glow_and_gui():
    """A soft additive glow for projectiles and the wand screen's panel background."""
    entity_dir = ensure(os.path.join(ASSETS, "textures", "entity"))
    size = 32
    glow = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    pixels = glow.load()
    center = (size - 1) / 2.0
    for y in range(size):
        for x in range(size):
            dist = ((x - center) ** 2 + (y - center) ** 2) ** 0.5 / center
            if dist > 1.0:
                continue
            alpha = int(255 * (1.0 - dist) ** 2.2)
            pixels[x, y] = (255, 255, 255, max(0, min(255, alpha)))
    glow.save(os.path.join(entity_dir, "glow.png"))

    gui_dir = ensure(os.path.join(ASSETS, "textures", "gui"))
    width, height = 176, 166
    panel = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    draw = ImageDraw.Draw(panel)
    draw.rectangle([0, 0, width - 1, height - 1], fill=(28, 22, 44, 240), outline=(96, 78, 148, 255))
    draw.rectangle([1, 1, width - 2, height - 2], outline=(58, 46, 92, 255))
    # Recessed wells behind the wand and the three spell sockets.
    draw.rectangle([70, 10, 108, 46], fill=(18, 14, 30, 255), outline=(120, 100, 180, 255))
    for i in range(3):
        x = 52 + i * 20
        draw.rectangle([x, 46, x + 18, 66], fill=(18, 14, 30, 255), outline=(120, 100, 180, 255))
    for row in range(3):
        for col in range(9):
            x, y = 7 + col * 18, 83 + row * 18
            draw.rectangle([x, y, x + 17, y + 17], fill=(20, 16, 34, 255), outline=(52, 42, 82, 255))
    for col in range(9):
        x, y = 7 + col * 18, 141
        draw.rectangle([x, y, x + 17, y + 17], fill=(20, 16, 34, 255), outline=(52, 42, 82, 255))
    panel.save(os.path.join(gui_dir, "wand.png"))


spell_icons()
item_sprites()
lang_files()
pack_meta()
glow_and_gui()
print("done")
