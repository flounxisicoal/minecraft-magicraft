import sys,io,json,os,glob,collections
sys.stdout=io.TextIOWrapper(sys.stdout.buffer,encoding="utf-8",errors="replace")
from PIL import Image
d=r"D:\minecraft-magicraft-1.21.2\_icons"
files=sorted(os.listdir(d))
print("count",len(files)); print(files[:5], files[-3:])
im=Image.open(os.path.join(d,files[0])); print(im.size, im.mode)
sc=json.loads(open(r"D:\minecraft-magicraft-1.21.2\_gamedata\SpellConfig.json","rb").read().decode("utf-8-sig"))
icons=sorted({str(r.get("icon") or "") for r in sc})
print("distinct spell icons:",len(icons))
print([i for i in icons if i][:10])
missing=[i for i in icons if i and not os.path.exists(os.path.join(d,"spell_%s.png"%i))]
print("missing pngs:",missing)
