"""Looks for the missing icon keys in the ContentArchives bundles (newer content lives there)."""
import io
import os
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

missing = """10001 10003 10006 10007 10008 10014 10015 10016 10024 10028 10029 10036 10038
10047 10052 10064 10066 10067 10077 10079 10080 10081 10082 10901 10902 10903""".split()

arch = os.path.join(GAME, "StreamingAssets", "ContentArchives")
targets = [os.path.join(arch, f) for f in os.listdir(arch) if not f.endswith((".txt", ".bin"))]
targets.append(os.path.join(GAME, "sharedassets0.assets"))

for path in sorted(targets, key=os.path.getsize, reverse=True):
    try:
        env = UnityPy.load(path)
    except Exception as e:
        print("skip", os.path.basename(path), e)
        continue
    rms = [o for o in env.objects if o.type.name == "ResourceManager"]
    names = {}
    numeric = 0
    for o in env.objects:
        if o.type.name not in ("Sprite", "Texture2D"):
            continue
        try:
            n = o.read().m_Name
        except Exception:
            continue
        if n.isdigit():
            numeric += 1
            if n in missing:
                names[n] = o.type.name
    print("%-34s objects=%-6d rm=%d numeric=%-5d missing-hits=%d %s" % (
        os.path.basename(path)[:34], len(list(env.objects)), len(rms), numeric, len(names),
        sorted(names.items())[:6]))
    for o in rms:
        d = o.read()
        cont = list(d.m_Container)
        hits = [p for p, v in cont if "relicicons" in p.lower() or "wandicons" in p.lower()]
        print("     rm container=%d icon-paths=%d %s" % (len(cont), len(hits), hits[:5]))
