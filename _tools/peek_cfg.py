import io
import json
import sys

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

for f in ["WandConfig.json", "RelicConfig.json", "RelicGroupConfig.json"]:
    d = json.loads(open(r"D:\minecraft-magicraft-1.21.2\_gamedata" + "\\" + f, "rb").read().decode("utf-8"))
    print("==", f, len(d))
    print(json.dumps(d[0], ensure_ascii=False)[:1200])
    keys = set()
    for r in d:
        keys.update(r.keys())
    print("all keys:", sorted(keys))
    print()
