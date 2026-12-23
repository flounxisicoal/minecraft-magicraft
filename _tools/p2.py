import json, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
ts=load("TextConfig_Spell")
print("textspell", len(ts)); print(json.dumps(ts[:2], ensure_ascii=False)[:900])
tc=load("TextConfig")
print("textconfig", len(tc)); print(json.dumps(tc[:2], ensure_ascii=False)[:600])
