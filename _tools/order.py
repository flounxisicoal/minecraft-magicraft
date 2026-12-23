"""Dumps every numeric-named sprite in resources.assets, ordered by path id, to learn the
folder layout that Resources.Load("Textures/<Family>/<n>") implies."""
import io
import json
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

RES = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets"
BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

spells = json.loads(open(BASE + r"\SpellConfig.json", "rb").read().decode("utf-8"))
wand_icons = set(str(w["icon"]) for w in json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8")))
relic_icons = set(str(r["nameID"] - 4000000) for r in json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8")))
spell_icons = set(str(s["icon"]) for s in spells if s.get("icon"))

env = UnityPy.load(RES)
rows = []
for o in env.objects:
    if o.type.name != "Sprite":
        continue
    try:
        d = o.read()
    except Exception:
        continue
    n = getattr(d, "m_Name", "")
    if not n.isdigit():
        continue
    rd = getattr(d, "m_RD", None)
    tr = getattr(rd, "textureRect", None) if rd else None
    rect = (int(tr.width), int(tr.height)) if tr else None
    fam = []
    if n in wand_icons:
        fam.append("W")
    if n in relic_icons:
        fam.append("R")
    if n in spell_icons:
        fam.append("S")
    rows.append((o.path_id, n, rect, "".join(fam) or "-"))

rows.sort()
with open(r"D:\minecraft-magicraft-1.21.2\_tools\sprite_order.txt", "w", encoding="utf-8") as f:
    for pid, n, rect, fam in rows:
        f.write("%d\t%s\t%s\t%s\n" % (pid, n, rect, fam))
print("sprites", len(rows))
import collections
print(collections.Counter(r[3] for r in rows).most_common(10))
print("first 30:")
for r in rows[:30]:
    print("  ", r)
