"""Dumps the level-generation config tables the dungeon port needs.

RoomConfig drives chapter room layout, UnitConfig lists every enemy with its HP and category,
and the endless tables describe the later waves. They sit next to the spell tables in
resources.assets, so the same TextAsset dump works.
"""
import io
import os
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

OUT = r"D:\minecraft-magicraft-1.21.2\_gamedata"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

wanted = {
    "RoomConfig", "UnitConfig", "LevelConfig", "ChapterConfig", "WaveConfig",
    "EndlessWaveConfig", "EndlessWave", "MonsterConfig", "DropConfig",
    "RoomThemeConfig", "BossConfig", "SpellGrowthConfig",
}

env = UnityPy.load(r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets")
found = {}
names = []
for o in env.objects:
    if o.type.name != "TextAsset":
        continue
    d = o.read()
    n = d.m_Name
    names.append(n)
    if n not in wanted or n in found:
        continue
    raw = d.m_Script
    if isinstance(raw, str):
        raw = raw.encode("utf-8", "surrogatepass")
    with open(os.path.join(OUT, n + ".json"), "wb") as f:
        f.write(raw)
    found[n] = len(raw)
    print("wrote %-22s %d bytes" % (n, len(raw)))

print("missing:", sorted(wanted - set(found)))
print("all text assets:", len(names))
cfg = sorted(n for n in names if "Config" in n or "Wave" in n or "Level" in n)
print("config-like names:", cfg)
