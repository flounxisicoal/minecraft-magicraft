import json,sys,io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
tr=load("TextConfig_Relic"); rc=load("RelicConfig")
d={int(t["id"]):t for t in tr}
out=[]
for r in sorted(rc,key=lambda x:x["id"]):
    i=r["id"]; nm=d.get(4000000+i,{})
    de=None
    for a,b in r.items():
        if a.lower().startswith("descid") and b: de=d.get(4000000+int(b)) or d.get(4100000+int(b))
    print(f'{i}\t{r["abilityType"]}\t{nm.get("chineseS","")}\t{(de or {}).get("chineseS","")[:110]}')
