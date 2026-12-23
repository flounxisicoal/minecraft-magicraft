import json,sys,io
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
tw=load("TextConfig_Wand"); wc=load("WandConfig")
ids=sorted(int(t["id"]) for t in tw)
print("TextConfig_Wand id range:", ids[0], ids[-1], "count", len(ids))
for t in tw[:3]+[x for x in tw if int(x["id"]) in (3000001,3000002,10000001)]:
    print(t["id"], t.get("chineseS"), "|", t.get("english"))
print("WandConfig count", len(wc), "first ids", [w["id"] for w in wc[:6]])
w=wc[0]
print(json.dumps({k:w[k] for k in w if k in ("id","specialAbility","shootInterval","coolDown","angle","maxMP","mpRecovery","shootCount","costCorrection","criticalChance","damageCorrection","normalSlots","postSlots","int1","int2","int3","float1","float2","float3","dropStage")}, ensure_ascii=False)[:600])
