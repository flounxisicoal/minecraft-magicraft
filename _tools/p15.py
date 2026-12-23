import json,sys,io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
rc=load("RelicConfig")
print("RelicConfig keys:", list(rc[0].keys()))
tr=load("TextConfig_Relic"); d={int(t["id"]):t for t in tr}
ids=sorted(d)[:4], sorted(d)[-4:]
print("text id samples:", ids)
for k in (4000001,4100001,4000011,4100011,4000002,4100002):
    if k in d: print(k, "->", d[k].get("chineseS","")[:120])
