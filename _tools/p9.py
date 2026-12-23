import json, sys, io, re
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
import UnityPy
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
wc=json.loads(open(base+r"\WandConfig.json","rb").read().decode("utf-8"))
rc=json.loads(open(base+r"\RelicConfig.json","rb").read().decode("utf-8"))
print("wand icon sample:", [(w["id"], w["icon"]) for w in wc[:12]])
print("relic keys:", list(rc[0].keys()))
print("relic icon sample:", [(r["id"], r.get("icon",""), r.get("abilityType")) for r in rc[:12]])
env = UnityPy.load(r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets")
names=set()
for o in env.objects:
    if o.type.name=="Sprite":
        try: names.add(o.read().m_Name)
        except Exception: pass
for pat in ("Wand","wand","Relic","relic"):
    c=[n for n in names if pat in n]
    print(pat, len(c), c[:12])
