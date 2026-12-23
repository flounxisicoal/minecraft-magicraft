import json, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
rc=load("RelicConfig"); tr={int(t["id"]):t for t in load("TextConfig_Relic")}
out=open(base+r"\_relics.txt","w",encoding="utf-8")
for r in sorted(rc,key=lambda x:x["id"]):
    rid=r["id"]; t=tr.get(4000000+rid,{})
    out.write(f'{rid}\t{t.get("chineseS","")}\t{t.get("english","")}\tmax{r.get("maxCount")}\tint {r["int1"]["value"]},{r["int2"]["value"]},{r["int3"]["value"]} float {r["float1"]["value"]},{r["float2"]["value"]},{r["float3"]["value"]}\n')
out.close()
print(open(base+r"\_relics.txt",encoding="utf-8").read()[:3000])
