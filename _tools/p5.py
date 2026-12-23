import json, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
wc=load("WandConfig"); print("wand count", len(wc)); print(json.dumps(wc[0], ensure_ascii=False)[:1200])
tw=load("TextConfig_Wand"); print("wand text", len(tw)); print(json.dumps(tw[:3], ensure_ascii=False)[:600])
