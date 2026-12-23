import json, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
rc=load("RelicConfig"); print("relic count", len(rc)); print(json.dumps(rc[0], ensure_ascii=False)[:700])
tr=load("TextConfig_Relic"); print("relic text", len(tr))
for t in tr[:6]: print(t["id"], t.get("chineseS"), "|", t.get("english"))
