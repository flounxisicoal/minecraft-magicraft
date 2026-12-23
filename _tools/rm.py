"""Reads Unity's ResourceManager table, which maps "Assets/Resources/<path>" to file + path id.

This is exactly what Resources.Load("Textures/WandIcons/<n>") resolves through, so it gives
the authoritative icon asset for every wand and relic instead of guessing among look-alikes.
"""
import io
import json
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

env = UnityPy.load(GAME)
found = []
for o in env.objects:
    if o.type.name != "ResourceManager":
        continue
    d = o.read()
    found.append(d)

print("ResourceManager objects:", len(found))
d = found[0]
entries = d.m_Container
print("container entries:", len(entries))
icon_entries = [(p, e) for p, e in entries if "Icons" in p]
print("icon entries:", len(icon_entries))
for p, e in icon_entries[:8]:
    print("  ", p, e.fileName, e.path, getattr(e, "asset", None))

rows = []
for p, e in entries:
    asset = e.asset
    pid = None
    if asset is not None:
        try:
            pid = asset.m_PathID
        except Exception:
            pid = None
    rows.append((p, e.fileName, pid))

with open(r"D:\minecraft-magicraft-1.21.2\_tools\resource_manager.json", "w", encoding="utf-8") as f:
    json.dump(rows, f, ensure_ascii=False)
print("wrote", len(rows), "rows")
