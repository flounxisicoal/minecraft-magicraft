import json
import os
import sys
import io

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

import UnityPy

UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
OUT = r"D:\minecraft-magicraft-1.21.2\_icons"
os.makedirs(OUT, exist_ok=True)

base = r"D:\minecraft-magicraft-1.21.2\_gamedata"
sc = json.loads(open(base + r"\SpellConfig.json", "rb").read().decode("utf-8"))
icons = sorted(set(s.get("icon", "") for s in sc if s.get("icon")))

env = UnityPy.load(r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets")
want = set(icons)
saved = 0
for o in env.objects:
    if o.type.name != "Sprite":
        continue
    try:
        d = o.read()
    except Exception:
        continue
    n = d.m_Name
    if n not in want:
        continue
    p = os.path.join(OUT, f"spell_{n}.png")
    if os.path.exists(p):
        continue
    try:
        img = d.image
        img.save(p)
        saved += 1
        print("saved", n, img.size, img.mode)
    except Exception as e:
        print("ERR", n, e)
    if saved >= 140:
        break
print("total saved", saved)
