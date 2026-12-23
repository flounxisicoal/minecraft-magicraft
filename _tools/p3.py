import json, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
sc=load("SpellConfig")
print("ALL KEYS:", list(sc[0].keys()))
from collections import Counter
print("useType counts:", Counter(s.get("useType") for s in sc))
print("abilityType counts:", Counter(s.get("abilityType") for s in sc).most_common(25))
# sample a missile spell
for s in sc:
    if s["id"]==10111:
        print("SAMPLE 10111:", json.dumps(s, ensure_ascii=False))
        break
