"""Reads Unity's ResourceManager table and resolves icon asset path ids."""
import io
import json
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

env = UnityPy.load(GAME)
d = None
for o in env.objects:
    if o.type.name == "ResourceManager":
        d = o.read()
        break

entries = list(d.m_Container)
print("entries:", len(entries))
for kw in ("wandicon", "relicicon", "spellicon", "textures/"):
    hit = [p for p, v in entries if kw in p.lower()]
    print("%-12s %d   e.g. %s" % (kw, len(hit), hit[:3]))

hit = [(p, v) for p, v in entries if "relicicon" in p.lower() or "wandicon" in p.lower()]
print()
for p, v in hit[:10]:
    print("  %-45s file=%s pid=%s" % (p, v.m_FileID, v.m_PathID))

rows = [[p, v.m_FileID, v.m_PathID] for p, v in entries]
with open(r"D:\minecraft-magicraft-1.21.2\_tools\resource_manager.json", "w", encoding="utf-8") as f:
    json.dump(rows, f, ensure_ascii=False)
print("wrote", len(rows))
