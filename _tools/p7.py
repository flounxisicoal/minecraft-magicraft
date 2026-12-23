import json, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
ts=load("TextConfig_Spell")
d={int(t["id"]):t for t in ts}
# name id = spell*1 ... 7000000+id ; desc = 7100000+id ; assist = 7200000+id
for sid in (10011, 10041, 10131, 30011, 31021):
    for off,label in ((7000000,"NAME"),(7100000,"DESC"),(7200000,"ASSIST")):
        t=d.get(off+sid)
        if t: print(sid, label, "|", t.get("chineseS","")[:120])
    print("-")
