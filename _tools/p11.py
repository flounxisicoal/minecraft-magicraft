import json, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
sc=load("SpellConfig"); ts={int(t["id"]):t for t in load("TextConfig_Spell")}
def nm(i,f="chineseS"):
    t=ts.get(7000000+i); return t.get(f,"") if t else ""
def ds(i):
    t=ts.get(7100000+i); return t.get("chineseS","") if t else ""
out=open(base+r"\_enhance.txt","w",encoding="utf-8")
for s in sorted(sc,key=lambda x:x["id"]):
    i=s["id"]
    if s.get("useType") not in (2,3): continue
    out.write(f'{i}\t{s["useType"]}\t{s["abilityType"]}\tL{s["level"]}\t{nm(i)}\t|int {s.get("int1")},{s.get("int2")},{s.get("int3")} float {s.get("float1")},{s.get("float2")},{s.get("float3")}\tmp{s.get("mpCost")} slot{s.get("slotCost")}\t{ds(i)[:90]}\n')
out.close()
print("done")
