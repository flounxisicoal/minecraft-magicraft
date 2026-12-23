import json,sys,io,glob,os
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
d=r"D:\minecraft-magicraft-1.21.2\_gamedata"
for f in sorted(glob.glob(d+r"\*.json"))[:17]:
    raw=open(f,"rb").read(4)
    print(os.path.basename(f), len(open(f,"rb").read()), raw[:4])
print(open(d+r"\SpellConfig.json","rb").read(300))
