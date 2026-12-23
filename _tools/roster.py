"""Groups the enemy roster by chapter and category so the dimension port can be planned in
waves instead of one lump of 378 mobs."""
import collections
import io
import json
import os
import sys

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

OUT = r"D:\minecraft-magicraft-1.21.2\_gamedata"
units = json.loads(open(os.path.join(OUT, "UnitConfig.json"), "rb").read().decode("utf-8"))
text = json.loads(open(os.path.join(OUT, "TextConfig_Unit.json"), "rb").read().decode("utf-8"))

names = {}
if isinstance(text, list):
    for e in text:
        for k in ("id", "nameID", "Name"):
            if k in e:
                names[e[k]] = e
                break

TYPES = {3: "Monster", 4: "Elite", 5: "Boss", 6: "WillAttack", 7: "NotAttack", 8: "Brittleness"}
hostile = [u for u in units if u.get("unitType") in (3, 4, 5)]
print("hostile units:", len(hostile))
print("appearChapter values:", collections.Counter(str(u.get("appearChapter")) for u in hostile).most_common(12))
print("appearDiffi:", collections.Counter(str(u.get("appearDiffi")) for u in hostile).most_common())
print()

by_chapter = collections.defaultdict(lambda: collections.Counter())
for u in hostile:
    by_chapter[str(u.get("appearChapter"))][TYPES[u["unitType"]]] += 1
for ch in sorted(by_chapter):
    print("chapter %-10s %s" % (ch, dict(by_chapter[ch])))

print()
print("sample monsters (first 12):")
for u in hostile[:12]:
    print("  id=%-5s %-6s hp=%-10s speed=%-5s chapter=%s diffi=%s" % (
        u["id"], TYPES[u["unitType"]], u.get("maxHP"), u.get("moveSpeed"),
        u.get("appearChapter"), u.get("appearDiffi")))
print()
print("text sample:", json.dumps(names.get(hostile[0]["id"]), ensure_ascii=False)[:200] if names else "no mapping")
