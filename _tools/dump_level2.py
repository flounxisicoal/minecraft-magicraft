"""Dumps the remaining level tables (RoomConfig is split across RoomConfig-0..3) and
summarises the enemy roster by category so the port knows what has to become a mob."""
import io
import json
import os
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

OUT = r"D:\minecraft-magicraft-1.21.2\_gamedata"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

wanted = {"RoomConfig-0", "RoomConfig-1", "RoomConfig-2", "RoomConfig-3",
          "EndlessUnitConfig", "MultiDifficultyConfig", "TextConfig_Unit",
          "SpecialObjConfig", "ResourceConfig"}

env = UnityPy.load(r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets")
for o in env.objects:
    if o.type.name != "TextAsset":
        continue
    d = o.read()
    n = d.m_Name
    if n not in wanted:
        continue
    raw = d.m_Script
    if isinstance(raw, str):
        raw = raw.encode("utf-8", "surrogatepass")
    with open(os.path.join(OUT, n + ".json"), "wb") as f:
        f.write(raw)
    print("wrote %-24s %d bytes" % (n, len(raw)))

units = json.loads(open(os.path.join(OUT, "UnitConfig.json"), "rb").read().decode("utf-8"))
print("\nUnitConfig entries:", len(units))
print("keys:", sorted(units[0].keys()))
import collections
print("unitType:", collections.Counter(u.get("unitType") for u in units).most_common())
print()
for u in units:
    if u.get("unitType") in ("Monster", "Boss") and u.get("id") in (1, 2, 3, 100, 200, 999, 1001, 2001):
        print("  ", {k: u[k] for k in ("id", "unitType", "maxHP", "moveSpeed", "appearDiffi") if k in u})
