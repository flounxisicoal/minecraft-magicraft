import json, io
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    p=base+"\\"+n+".json"
    b=open(p,"rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
    return None
sc=load("SpellConfig")
print("spellcount", len(sc))
print(json.dumps(sc[0], ensure_ascii=False)[:900])
