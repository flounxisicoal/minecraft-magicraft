import json, sys, io, re
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
import UnityPy
UnityPy.config.FALLBACK_UNITY_VERSION = "2022.3.62f1"
env = UnityPy.load(r"D:\steam\steamapps\common\Magicraft\Magicraft_Data\resources.assets")
spr={}
for o in env.objects:
    if o.type.name=="Sprite":
        try:
            d=o.read(); spr.setdefault(d.m_Name, o)
        except Exception: pass
print("unique sprite names:", len(spr))
# icon fields from SpellConfig
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
b=open(base+r"\SpellConfig.json","rb").read().decode("utf-8")
sc=json.loads(b)
icons=set(s.get("icon","") for s in sc if s.get("icon"))
print("distinct icons:", len(icons), list(sorted(icons))[:12])
hit=[i for i in icons if i in spr]
print("icons found as sprites:", len(hit))
for i in sorted(hit)[:10]: print("  ", i)
# try prefixes
for pre in ("spell_","Spell_","icon_","Icon_"):
    c=sum(1 for n in spr if n.startswith(pre))
    print("prefix",pre,c)
print("sample sprite names:", list(spr)[:15])
