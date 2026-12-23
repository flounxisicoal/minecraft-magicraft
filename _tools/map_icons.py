import io
import json
import sys

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"

names = {}
for line in open(r"D:\minecraft-magicraft-1.21.2\_tools\unity_names.txt", encoding="utf-8"):
    p = line.rstrip("\n").split("\t")
    if len(p) < 3:
        continue
    names.setdefault(p[0], set()).add(p[1])

sprite_names = names.get("Sprite", set())
tex_names = names.get("Texture2D", set())

wands = json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8"))
relics = json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))

miss = 0
for w in wands:
    ic = str(w["icon"])
    if ic not in sprite_names and ic not in tex_names:
        miss += 1
        if miss <= 12:
            print("wand missing icon sprite:", w["id"], ic, "iconH=", w.get("iconH"))
print("wand total", len(wands), "missing", miss)

hits = 0
rmiss = []
for r in relics:
    sk = (r.get("skinName") or "").split("/")[0]
    cands = [sk, sk + "_Icon", sk.capitalize(), "Relic_" + sk]
    found = [c for c in cands if c in sprite_names or c in tex_names]
    if found:
        hits += 1
    else:
        rmiss.append((r["id"], r.get("skinName")))
print("relic skinName hits", hits, "of", len(relics))
for x in rmiss[:25]:
    print("  miss", x)
