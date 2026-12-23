"""Prints one ASCII silhouette per archetype so shapes can be checked without an image viewer."""
import importlib
import sys

sys.path.insert(0, r"D:\minecraft-magicraft-1.21.2\_tools")

gen = importlib.import_module("gen_itemart")

WAND_FORMS = ["staff", "rod", "scythe", "bow", "sword", "trident", "spear", "banner",
              "book", "bag", "orb", "horn", "lute", "can", "umbrella", "net", "hammer"]
RELIC_FORMS = ["pauldron", "boot", "hat", "glasses", "shirt", "cape", "mask", "earring",
               "amulet", "glove", "held", "hairpin", "tail", "jewel", "charm"]


def block(form, draw):
    body, accent = draw(form, 7)
    cov, acc = body.coverage(), accent.coverage()
    lines = []
    for y in range(gen.S):
        row = ""
        for x in range(gen.S):
            b = cov[y][x] >= 0.45
            a = acc[y][x] >= 0.45
            row += "@" if (a and b) else ("A" if a else ("#" if b else "."))
        lines.append(row)
    return ["-- " + form] + lines


cols = 4
for title, forms, draw in (("WAND", WAND_FORMS, gen.draw_wand), ("RELIC", RELIC_FORMS, gen.draw_relic)):
    print("==== " + title)
    blocks = [block(f, draw) for f in forms]
    for i in range(0, len(blocks), cols):
        group = blocks[i:i + cols]
        height = max(len(g) for g in group)
        for r in range(height):
            print("  ".join((g[r] if r < len(g) else " " * 20) for g in group))
        print()
