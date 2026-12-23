"""Dumps every sprite and texture name found in the Magicraft Unity data, for hunting item art."""
import io
import os
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
TARGETS = []
for root, dirs, files in os.walk(GAME):
    for f in files:
        p = os.path.join(root, f)
        if f.endswith(".assets") or "ContentArchives" in root or f.endswith(".bundle") or f.endswith(".unity3d"):
            TARGETS.append(p)

pat = sys.argv[1] if len(sys.argv) > 1 else "wand"
out = []
for path in TARGETS:
    try:
        env = UnityPy.load(path)
    except Exception as e:
        print("skip", path, e)
        continue
    for obj in env.objects:
        if obj.type.name not in ("Sprite", "Texture2D"):
            continue
        try:
            d = obj.read()
            name = getattr(d, "m_Name", "") or ""
        except Exception:
            continue
        if pat.lower() in name.lower():
            out.append((os.path.basename(path), obj.type.name, name, getattr(d, "m_Width", 0),
                        getattr(d, "m_Height", 0)))

print("files scanned:", len(TARGETS))
print("matches:", len(out))
for row in out:
    print(" | ".join(str(x) for x in row))
