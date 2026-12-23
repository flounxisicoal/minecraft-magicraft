"""Walks the item-icon pipeline end to end and reports any link that would render as a
missing-texture checkerboard: item model overrides -> model json -> layer texture file."""
import io
import json
import os
import sys

from PIL import Image

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

ROOT = r"D:\minecraft-magicraft-1.21.2"
ASSETS = os.path.join(ROOT, r"src\main\resources\assets\magicraft")


def load(p):
    with open(p, encoding="utf-8") as f:
        return json.load(f)


problems = []
summary = {}
for kind, ns in (("wand", "wand"), ("relic", "relic")):
    item_model = load(os.path.join(ASSETS, "models", "item", kind + ".json"))
    overrides = item_model.get("overrides", [])
    values = set()
    seen_models = set()
    for o in overrides:
        cmd = o.get("predicate", {}).get("custom_model_data")
        model = o.get("model", "")
        values.add(cmd)
        if not model.startswith("magicraft:item/"):
            problems.append("%s: odd model path %s" % (kind, model))
            continue
        name = model.split("/", 1)[1]
        seen_models.add(name)
        mp = os.path.join(ASSETS, "models", "item", name + ".json")
        if not os.path.exists(mp):
            problems.append("%s: missing model json %s" % (kind, name))
            continue
        m = load(mp)
        if m.get("parent") != "minecraft:item/generated":
            problems.append("%s: unexpected parent in %s" % (kind, name))
        tex = m.get("textures", {}).get("layer0", "")
        if not tex.startswith("magicraft:item/"):
            problems.append("%s: odd layer0 %s in %s" % (kind, tex, name))
            continue
        tp = os.path.join(ASSETS, "textures", "item", tex.split("/", 1)[1] + ".png")
        if not os.path.exists(tp):
            problems.append("%s: missing texture %s" % (kind, tp))
            continue
        im = Image.open(tp)
        if im.mode != "RGBA":
            problems.append("%s: %s not RGBA (%s)" % (kind, tp, im.mode))
        if min(im.size) < 32:
            problems.append("%s: tiny texture %s %s" % (kind, tp, im.size))
    dupes = len(overrides) - len(values)
    summary[kind] = (len(overrides), dupes, len(seen_models))

    # every id the mod ships must have an override
    ids = sorted(int(f.split("_")[1].split(".")[0])
                 for f in os.listdir(os.path.join(ASSETS, "textures", "item"))
                 if f.startswith(kind + "_") and f.endswith(".png"))
    covered = set()
    for o in overrides:
        m = o.get("model", "").split("/")[-1]
        if m.startswith(kind + "_"):
            covered.add(int(m.split("_")[1]))
    uncovered = [i for i in ids if i not in covered]
    if uncovered:
        problems.append("%s: ids without override %s" % (kind, uncovered[:10]))
    summary[kind] = summary[kind] + (len(ids), len(uncovered))

print("kind   overrides  dup-values  models  shipped-ids  uncovered")
for k, v in summary.items():
    print("%-6s %-10d %-11d %-7d %-12d %d" % (k, v[0], v[1], v[2], v[3], v[4]))
print()
if problems:
    print("PROBLEMS", len(problems))
    for p in problems[:25]:
        print("  ", p)
else:
    print("PASS: every shipped icon resolves override -> model -> texture")
