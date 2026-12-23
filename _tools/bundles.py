"""Lists AssetBundle container paths so icon sprites can be addressed by their real path."""
import io
import os
import sys

import UnityPy

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")

GAME = r"D:\steam\steamapps\common\Magicraft\Magicraft_Data"
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"

for arch in sorted(os.listdir(os.path.join(GAME, "StreamingAssets", "ContentArchives"))):
    p = os.path.join(GAME, "StreamingAssets", "ContentArchives", arch)
    try:
        env = UnityPy.load(p)
    except Exception as e:
        print("skip", arch, e)
        continue
    try:
        cont = list(env.container)
    except Exception as e:
        print("no container", arch, e)
        continue
    hit = [c for c in cont if "WandIcons" in c or "RelicIcons" in c]
    print("%s: %d entries, %d icon paths" % (arch, len(cont), len(hit)))
    for c in hit[:5]:
        print("   ", c)
    if hit:
        others = sorted(set(c.rsplit("/", 2)[0] for c in cont))
        print("    top dirs:", others[:12])
