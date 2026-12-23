"""Every object named like one of the icon keys, so we can pick the real icon over look-alikes."""
import io
import json
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

RES = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets"
BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

wands = json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8"))
relics = json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))
keys = set(str(w["icon"]) for w in wands) | set(str(r["nameID"] - 4000000) for r in relics)

env = UnityPy.load(RES)
by_name = {}
for o in env.objects:
    if o.type.name not in ("Sprite", "Texture2D"):
        continue
    try:
        d = o.read()
    except Exception:
        continue
    n = getattr(d, "m_Name", "")
    if n not in keys:
        continue
    by_name.setdefault(n, []).append(o.type.name)

both = {k: v for k, v in by_name.items() if len(v) > 1}
print("keys", len(keys), "found", len(by_name), "with both sprite+texture", len(both))
print(list(both.items())[:20])
print()
import collections
print(collections.Counter(t for v in by_name.values() for t in v))
