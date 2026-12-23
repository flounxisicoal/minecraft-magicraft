import json, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", errors="replace")
base=r"D:\minecraft-magicraft-1.21.2\_gamedata"
def load(n):
    b=open(base+"\\"+n+".json","rb").read()
    for enc in ("utf-8","utf-8-sig","gbk"):
        try: return json.loads(b.decode(enc))
        except Exception: pass
sc=load("SpellConfig"); ts=load("TextConfig_Spell")
name={int(t["id"])-7000000: t.get("chineseS","") for t in ts if str(t["id"]).startswith("7010000") or True}
en={int(t["id"])-7000000: t.get("english","") for t in ts}
rows=[]
for s in sc:
    i=s["id"]
    if i>=100000: continue
    rows.append((i, s.get("useType"), s.get("abilityType"), s.get("level"), s.get("damage"), s.get("mpCost"), s.get("slotCost"), s.get("speed"), s.get("duration"), name.get(i,""), en.get(i,"")))
rows.sort()
with open(base+r"\\_spelllist.txt","w",encoding="utf-8") as f:
    for r in rows:
        f.write("\t".join(str(x) for x in r)+"\n")
print("rows", len(rows))
for r in rows[:40]: print(r)
