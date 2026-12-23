"""Writes every sprite/texture name in the Magicraft data to a text file with size and source."""
import io
import os
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
OUT = r"D:\minecraft-magicraft-1.21.2\_tools\unity_names.txt"

targets = []
for root, dirs, files in os.walk(GAME):
    for f in files:
        if f.endswith((".assets", ".bundle", ".unity3d")) or "ContentArchives" in root:
            targets.append(os.path.join(root, f))

rows = []
for path in targets:
    try:
        env = UnityPy.load(path)
    except Exception as e:
        rows.append("SKIP %s %s" % (path, e))
        continue
    try:
        objs = list(env.objects)
    except Exception as e:
        rows.append("SKIPOBJ %s %s" % (path, e))
        continue
    for obj in objs:
        if obj.type.name not in ("Sprite", "Texture2D"):
            continue
        try:
            d = obj.read()
            name = getattr(d, "m_Name", "") or ""
        except Exception:
            name = "<unreadable>"
        rows.append("%s\t%s\t%s\t%s\t%s" % (obj.type.name, name,
                                            getattr(d, "m_Width", 0) if obj.type.name == "Texture2D" else "",
                                            getattr(d, "m_Height", 0) if obj.type.name == "Texture2D" else "",
                                            os.path.basename(path)))

with open(OUT, "w", encoding="utf-8") as f:
    f.write("\n".join(rows))
print("wrote", OUT, len(rows), "rows from", len(targets), "files")
