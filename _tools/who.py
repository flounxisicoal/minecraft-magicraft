import io
import json
import sys

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")

BASE = r"D:\minecraft-magicraft-1.21.2\_gamedata"
relics = json.loads(open(BASE + r"\RelicConfig.json", "rb").read().decode("utf-8"))
wands = json.loads(open(BASE + r"\WandConfig.json", "rb").read().decode("utf-8"))
rt = {int(t["id"]): t for t in json.loads(open(BASE + r"\TextConfig_Relic.json", "rb").read().decode("utf-8"))}
wt = {int(t["id"]) - 5000000: t for t in json.loads(open(BASE + r"\TextConfig_Wand.json", "rb").read().decode("utf-8"))}

for rid in (10001, 10003, 10082, 10901, 22, 31, 32, 4):
    r = next((x for x in relics if x["id"] == rid), None)
    if not r:
        print(rid, "not in config")
        continue
    t = rt.get(r["nameID"], {})
    print(rid, "nameID", r["nameID"], "sprite", r["nameID"] - 4000000,
          "skin", r.get("skinName"), "name", t.get("chineseS") or t)

for wid in (10002, 10012):
    w = next((x for x in wands if x["id"] == wid), None)
    t = wt.get(wid, {})
    print(wid, "icon", w["icon"], "iconH", w["iconH"], "name", t.get("chineseS") or t)
